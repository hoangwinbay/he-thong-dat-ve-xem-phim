const path = require("path");
const express = require("express");
const cors = require("cors");
const sql = require("mssql");
const grpc = require("@grpc/grpc-js");
const protoLoader = require("@grpc/proto-loader");

const app = express();
app.use(cors());
app.use(express.json());

const PORT = parseInt(process.env.PORT || "5087", 10);
const GRPC_PORT = parseInt(process.env.GRPC_PORT || "6087", 10);
const HOST = process.env.HOST || "0.0.0.0";

const DATVE_GRPC_ADDR = process.env.DATVE_GRPC_ADDR || "127.0.0.1:6086";
const THONGBAO_GRPC_ADDR = process.env.THONGBAO_GRPC_ADDR || "127.0.0.1:6089";

const ALLOWED_METHODS = new Set(["VNPAY", "MoMo", "ZaloPay", "ChuyenKhoan", "TienMatTaiRap"]);
const idempotencyCache = new Map(); // Key -> { expiresAt, statusCode, body }

const dbConfig = {
  user: process.env.SQL_USER || "cinego_app",
  password: process.env.SQL_PASSWORD || "CineGo@2026!",
  server: process.env.SQL_HOST || "127.0.0.1",
  port: parseInt(process.env.SQL_PORT || "1433", 10),
  database: process.env.SQL_DATABASE || "CSDL_DatVeXemPhim",
  options: {
    encrypt: false,
    trustServerCertificate: true,
  },
  pool: {
    max: 10,
    min: 0,
    idleTimeoutMillis: 30000,
  },
};

let poolPromise = null;
function getPool() {
  if (!poolPromise) {
    poolPromise = sql.connect(dbConfig).catch((err) => {
      poolPromise = null;
      throw err;
    });
  }
  return poolPromise;
}

const loaderOpts = {
  keepCase: true,
  longs: String,
  enums: String,
  defaults: true,
  oneofs: true,
};

const gwProtoDef = protoLoader.loadSync(path.join(__dirname, "protos", "cinego_gateway.proto"), loaderOpts);
const dvProtoDef = protoLoader.loadSync(path.join(__dirname, "protos", "datve_service.proto"), loaderOpts);
const tbProtoDef = protoLoader.loadSync(path.join(__dirname, "protos", "thongbao_service.proto"), loaderOpts);

const gwProto = grpc.loadPackageDefinition(gwProtoDef).cinego.gateway;
const dvProto = grpc.loadPackageDefinition(dvProtoDef).cinego.datve;
const tbProto = grpc.loadPackageDefinition(tbProtoDef).cinego.thongbao;

const datVeGrpcClient = new dvProto.DatVeGrpc(DATVE_GRPC_ADDR, grpc.credentials.createInsecure());
const thongBaoGrpcClient = new tbProto.ThongBaoGrpc(THONGBAO_GRPC_ADDR, grpc.credentials.createInsecure());

function callGrpcOnce(client, methodName, payload, deadlineMs) {
  return new Promise((resolve, reject) => {
    const deadline = new Date(Date.now() + deadlineMs);
    client[methodName](payload, { deadline }, (err, response) => {
      if (err) return reject(err);
      resolve(response);
    });
  });
}

/**
 * Bounded Conditional Retry cho gRPC:
 * Chỉ thử lại khi gặp lỗi tạm thời (UNAVAILABLE=14, DEADLINE_EXCEEDED=4),
 * tối đa 2 lần với backoff 200ms -> 500ms. Không bao giờ retry lỗi nghiệp vụ.
 */
async function callGrpcWithRetry(client, methodName, payload, { deadlineMs = 6000, maxRetries = 2, correlationId = "-" } = {}) {
  const backoff = [200, 500];
  for (let attempt = 0; attempt <= maxRetries; attempt++) {
    try {
      return await callGrpcOnce(client, methodName, payload, deadlineMs);
    } catch (err) {
      const code = err && typeof err.code === "number" ? err.code : -1;
      const isTransient = code === grpc.status.UNAVAILABLE || code === grpc.status.DEADLINE_EXCEEDED;
      if (isTransient && attempt < maxRetries) {
        const delay = backoff[attempt] || 500;
        console.warn(
          `[CorrelationId=${correlationId}] [Retry ${attempt + 1}/${maxRetries}] gRPC ${methodName} code=${code}. Waiting ${delay}ms...`
        );
        await new Promise((r) => setTimeout(r, delay));
        continue;
      }
      throw err;
    }
  }
}

function mapGrpcErrorToHttp(err, correlationId, targetName) {
  const code = err && typeof err.code === "number" ? err.code : -1;
  if (code === grpc.status.DEADLINE_EXCEEDED) {
    return {
      status: 504,
      body: {
        errorType: "TimeoutError",
        errorCode: "GRPC_TIMEOUT",
        retryable: true,
        correlationId,
        message: `Hết thời gian chờ phản hồi từ ${targetName} qua gRPC.`,
      },
    };
  }
  if (code === grpc.status.UNAVAILABLE) {
    return {
      status: 503,
      body: {
        errorType: "ConnectionError",
        errorCode: "GRPC_UNAVAILABLE",
        retryable: true,
        correlationId,
        message: `Không thể kết nối tới ${targetName} qua gRPC (${err.message}).`,
      },
    };
  }
  return {
    status: 500,
    body: {
      errorType: "SystemError",
      retryable: false,
      correlationId,
      message: `Lỗi hệ thống gRPC khi gọi ${targetName}: ${err.message}`,
    },
  };
}

function ciGet(obj, key, fallback = undefined) {
  if (!obj || typeof obj !== "object") return fallback;
  const target = key.toLowerCase();
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === target) return obj[k];
  }
  return fallback;
}

function mapThanhToan(r) {
  return {
    maThanhToan: r.MaThanhToan,
    maDatVe: r.MaDatVe,
    phuongThuc: r.PhuongThuc,
    maGiaoDich: r.MaGiaoDich,
    soTien: Number(r.SoTien),
    ngayThanhToan: r.NgayThanhToan,
    trangThai: r.TrangThai,
  };
}

app.get("/", (_req, res) => {
  res.json({
    service: "DichVuThanhToan",
    language: "Node.js (Express + @grpc/grpc-js)",
    port: PORT,
    grpcPort: GRPC_PORT,
    protocol: "gRPC (HTTP/2 + Protobuf)",
    grpcPeers: {
      datVeService: DATVE_GRPC_ADDR,
      thongBaoService: THONGBAO_GRPC_ADDR,
    },
    status: "Running",
    description: "Dịch vụ SOA xử lý Thanh toán (Idempotency + Bounded Retry) & Điều phối gRPC Liên dịch vụ",
    endpoints: ["/api/ThanhToan", "/api/ThanhToan/tao-giao-dich", "/api/ThanhToan/tra-cuu", "/api/ThanhToan/doi-soat/:maDatVe", "/api/ThanhToan/:id/hoan-tien"],
  });
});

app.get("/api/ThanhToan", async (req, res) => {
  try {
    const pool = await getPool();
    const request = pool.request();
    let query = `
      SELECT MaThanhToan, MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai
      FROM ThanhToan
      WHERE 1=1
    `;
    const trangThai = ciGet(req.query, "trangThai");
    const phuongThuc = ciGet(req.query, "phuongThuc");
    if (trangThai) {
      query += " AND TrangThai = @trangThai";
      request.input("trangThai", sql.NVarChar(30), trangThai);
    }
    if (phuongThuc) {
      query += " AND PhuongThuc = @phuongThuc";
      request.input("phuongThuc", sql.NVarChar(50), phuongThuc);
    }
    query += " ORDER BY NgayThanhToan DESC";
    const result = await request.query(query);
    res.json(result.recordset.map(mapThanhToan));
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, message: "Lỗi dịch vụ Thanh toán: " + err.message });
  }
});

// Tra cứu trạng thái giao dịch theo mã giao dịch hoặc mã đơn đặt vé (xử lý trạng thái chưa rõ ChoXuLy)
app.get("/api/ThanhToan/tra-cuu", async (req, res) => {
  const correlationId = String(req.headers["x-correlation-id"] || "-");
  try {
    const maGiaoDich = String(ciGet(req.query, "maGiaoDich", "") || "").trim();
    const maDatVe = parseInt(ciGet(req.query, "maDatVe", 0), 10);
    if (!maGiaoDich && (!maDatVe || maDatVe <= 0)) {
      return res.status(400).json({
        errorType: "BusinessError",
        errorCode: "MISSING_LOOKUP_KEY",
        retryable: false,
        correlationId,
        message: "Vui lòng truyền maGiaoDich hoặc maDatVe để tra cứu kết quả thanh toán.",
      });
    }

    const pool = await getPool();
    const request = pool.request();
    let query = `
      SELECT TOP 1 MaThanhToan, MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai
      FROM ThanhToan
      WHERE 1=1
    `;
    if (maGiaoDich) {
      query += " AND MaGiaoDich = @maGiaoDich";
      request.input("maGiaoDich", sql.VarChar(150), maGiaoDich);
    }
    if (maDatVe > 0) {
      query += " AND MaDatVe = @maDatVe";
      request.input("maDatVe", sql.Int, maDatVe);
    }
    query += " ORDER BY NgayThanhToan DESC, MaThanhToan DESC";

    const result = await request.query(query);
    if (result.recordset.length === 0) {
      return res.status(404).json({
        errorType: "BusinessError",
        errorCode: "PAYMENT_NOT_FOUND",
        retryable: false,
        correlationId,
        message: "Chưa tìm thấy giao dịch thanh toán khớp với điều kiện tra cứu.",
      });
    }

    res.json({
      correlationId,
      giaoDich: mapThanhToan(result.recordset[0]),
    });
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, correlationId, message: "Lỗi tra cứu giao dịch: " + err.message });
  }
});

app.get("/api/ThanhToan/datve/:maDatVe", async (req, res) => {
  try {
    const maDatVe = parseInt(req.params.maDatVe, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("maDatVe", sql.Int, maDatVe)
      .query(`
        SELECT TOP 1 MaThanhToan, MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai
        FROM ThanhToan
        WHERE MaDatVe = @maDatVe
        ORDER BY NgayThanhToan DESC
      `);
    if (result.recordset.length === 0) {
      return res.status(404).json({ errorType: "BusinessError", retryable: false, message: `Đơn đặt vé #${maDatVe} chưa có thông tin thanh toán` });
    }
    res.json(mapThanhToan(result.recordset[0]));
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, message: "Lỗi dịch vụ Thanh toán: " + err.message });
  }
});

app.get("/api/ThanhToan/:id", async (req, res) => {
  try {
    const id = parseInt(req.params.id, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("id", sql.Int, id)
      .query(`
        SELECT MaThanhToan, MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai
        FROM ThanhToan
        WHERE MaThanhToan = @id
      `);
    if (result.recordset.length === 0) {
      return res.status(404).json({ errorType: "BusinessError", retryable: false, message: `Không tìm thấy giao dịch thanh toán #${id}` });
    }
    res.json(mapThanhToan(result.recordset[0]));
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, message: "Lỗi dịch vụ Thanh toán: " + err.message });
  }
});

// Tạo giao dịch thanh toán theo mô hình 2 pha bền vững:
// ChoXuLy -> XacNhanThanhToanVaPhatHanhVe (gRPC C#->Python) -> ThanhCong | ThatBai | Hoặc giữ ChoXuLy nếu chậm phản hồi/lỗi giữa chừng
app.post("/api/ThanhToan/tao-giao-dich", async (req, res) => {
  const correlationId = String(req.headers["x-correlation-id"] || `CID-PAY-${Date.now()}`);
  const idempotencyKey = String(req.headers["x-idempotency-key"] || "").trim();
  const simulateFault = String(req.headers["x-simulate-fault"] || "").trim().toLowerCase();

  try {
    if (idempotencyKey && !simulateFault) {
      const cached = idempotencyCache.get(idempotencyKey);
      if (cached && cached.expiresAt > Date.now()) {
        console.info(`[CorrelationId=${correlationId}] [Idempotency Replay] Key=${idempotencyKey}`);
        res.set("X-Idempotency-Replayed", "true");
        return res.status(cached.statusCode).json(cached.body);
      }
    }

    const maDatVe = parseInt(ciGet(req.body, "maDatVe", 0), 10);
    const phuongThuc = String(ciGet(req.body, "phuongThuc", "VNPAY") || "VNPAY").trim();
    const inputSoTien = ciGet(req.body, "soTien", null);

    if (!maDatVe || maDatVe <= 0) {
      return res.status(400).json({
        errorType: "BusinessError",
        errorCode: "INVALID_ORDER_ID",
        retryable: false,
        correlationId,
        message: "Mã đơn đặt vé không hợp lệ.",
      });
    }

    if (!ALLOWED_METHODS.has(phuongThuc)) {
      return res.status(400).json({
        errorType: "BusinessError",
        errorCode: "UNSUPPORTED_PAYMENT_METHOD",
        retryable: false,
        correlationId,
        message: `Phương thức thanh toán '${phuongThuc}' không được hỗ trợ. Chấp nhận: ${Array.from(ALLOWED_METHODS).join(", ")}.`,
      });
    }

    if (inputSoTien != null && Number(inputSoTien) <= 0) {
      return res.status(400).json({
        errorType: "BusinessError",
        errorCode: "INVALID_PAYMENT_AMOUNT",
        retryable: false,
        correlationId,
        message: "Số tiền thanh toán phải lớn hơn 0.",
      });
    }

    // BƯỚC 1 (gRPC Node.js -> C# có Bounded Retry): Kiểm tra trạng thái đơn đặt vé qua DatVeGrpc (:6086)
    let donInfo;
    try {
      donInfo = await callGrpcWithRetry(
        datVeGrpcClient,
        "LayDonChoThanhToan",
        { ma_dat_ve: maDatVe, correlation_id: correlationId },
        { deadlineMs: 6000, maxRetries: 2, correlationId }
      );
    } catch (rpcErr) {
      const mapped = mapGrpcErrorToHttp(rpcErr, correlationId, "DichVuDatVe");
      return res.status(mapped.status).json(mapped.body);
    }

    if (!donInfo.ton_tai) {
      return res.status(400).json({
        errorType: "BusinessError",
        errorCode: "ORDER_NOT_FOUND",
        retryable: false,
        correlationId,
        message: donInfo.thong_bao || `Không tìm thấy đơn đặt vé #${maDatVe}`,
      });
    }
    if (donInfo.trang_thai === "DaThanhToan") {
      return res.status(409).json({
        errorType: "BusinessError",
        errorCode: "ORDER_ALREADY_PAID",
        retryable: false,
        correlationId,
        message: `Đơn đặt vé #${maDatVe} đã được thanh toán trước đó.`,
      });
    }
    if (donInfo.trang_thai === "DaHuy" || donInfo.trang_thai === "HetHan") {
      return res.status(409).json({
        errorType: "BusinessError",
        errorCode: "ORDER_CANCELLED_OR_EXPIRED",
        retryable: false,
        correlationId,
        message: `Đơn đặt vé #${maDatVe} đang ở trạng thái '${donInfo.trang_thai}', không thể thanh toán.`,
      });
    }

    const soTien = inputSoTien != null ? Number(inputSoTien) : Number(donInfo.tong_tien);
    const stamp = new Date().toISOString().replace(/[-:TZ.]/g, "").slice(0, 14);
    const maGiaoDich = `TXN-${phuongThuc.toUpperCase()}-${stamp}-${maDatVe}`;

    // BƯỚC 2: Khởi tạo bản ghi ThanhToan ở trạng thái 'ChoXuLy' trước khi xác nhận downstream
    const pool = await getPool();
    const ins = await pool
      .request()
      .input("maDatVe", sql.Int, maDatVe)
      .input("phuongThuc", sql.NVarChar(50), phuongThuc)
      .input("maGiaoDich", sql.VarChar(150), maGiaoDich)
      .input("soTien", sql.Decimal(12, 2), soTien)
      .query(`
        INSERT INTO ThanhToan (MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai)
        OUTPUT INSERTED.MaThanhToan, INSERTED.NgayThanhToan
        VALUES (@maDatVe, @phuongThuc, @maGiaoDich, @soTien, GETDATE(), N'ChoXuLy')
      `);
    const row = ins.recordset[0];

    // TÌNH HUỐNG LỖI GIỮA QUY TRÌNH: Sau khi đã ghi giao dịch ChoXuLy thì bước xác nhận vé bị lỗi -> Tự động xử lý bù
    if (simulateFault === "mid-process-fail") {
      await pool.request().input("id", sql.Int, row.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaThanhToan = @id");
      console.warn(`[CorrelationId=${correlationId}] [MidProcessCompensation] Lỗi giữa quy trình sau khi khởi tạo ThanhToan #${row.MaThanhToan} -> Xử lý bù sang ThatBai, đơn #${maDatVe} giữ nguyên ChoThanhToan.`);
      return res.status(422).json({
        errorType: "MidProcessCompensation",
        errorCode: "MID_PROCESS_FAILURE_COMPENSATED",
        compensated: true,
        retryable: true,
        correlationId,
        maThanhToan: row.MaThanhToan,
        maGiaoDich,
        trangThaiThanhToan: "ThatBai",
        trangThaiDonVe: "ChoThanhToan",
        message: "Bước xác nhận vé gặp lỗi giữa quy trình; giao dịch đã được xử lý bù về 'ThatBai' và không sinh vé ma.",
      });
    }

    // BƯỚC 3 (gRPC Node.js -> C# -> Python): Chốt đơn DaThanhToan, chốt ghế DaDat & Phát hành Vé QR
    let confirmReply;
    try {
      confirmReply = await callGrpcWithRetry(
        datVeGrpcClient,
        "XacNhanThanhToanVaPhatHanhVe",
        {
          ma_dat_ve: maDatVe,
          phuong_thuc: phuongThuc,
          ma_giao_dich: maGiaoDich,
          correlation_id: correlationId,
          idempotency_key: idempotencyKey,
        },
        { deadlineMs: 8000, maxRetries: 2, correlationId }
      );
    } catch (rpcErr) {
      const code = rpcErr && typeof rpcErr.code === "number" ? rpcErr.code : -1;
      if (code === grpc.status.DEADLINE_EXCEEDED) {
        // Chậm phản hồi chưa đủ để kết luận thao tác chưa thực hiện -> Giữ trạng thái ChoXuLy để đối soát!
        return res.status(202).json({
          errorType: "UncertainOutcome",
          errorCode: "PAYMENT_PENDING_RECONCILIATION",
          retryable: false,
          correlationId,
          maThanhToan: row.MaThanhToan,
          maGiaoDich,
          maDatVe,
          trangThaiThanhToan: "ChoXuLy",
          reconcileEndpoint: `/api/thanhtoan/doi-soat/${maDatVe}`,
          message: "Phản hồi từ dịch vụ Đặt vé bị chậm (chưa rõ kết quả). Giao dịch đang lưu trạng thái ChoXuLy, vui lòng gọi tra cứu hoặc đối soát trước khi gửi lại.",
        });
      }
      await pool.request().input("id", sql.Int, row.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaThanhToan = @id");
      const mapped = mapGrpcErrorToHttp(rpcErr, correlationId, "DichVuDatVe");
      return res.status(mapped.status).json(mapped.body);
    }

    if (!confirmReply.thanh_cong) {
      await pool.request().input("id", sql.Int, row.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaThanhToan = @id");
      return res.status(409).json({
        errorType: "BusinessError",
        errorCode: "CONFIRM_TICKET_REJECTED",
        retryable: false,
        correlationId,
        message: confirmReply.thong_bao || "Không thể xác nhận vé qua gRPC.",
      });
    }

    // TÌNH HUỐNG CHẬM PHẢN HỒI SAU KHI ĐÃ XÁC NHẬN DOWNSTREAM:
    // Đơn đã chuyển DaThanhToan & đã sinh mã QR bên C#, nhưng phản hồi bị chậm/rớt trước khi Node.js kịp ghi ThanhCong -> Để ChoXuLy!
    if (simulateFault === "slow-timeout-after-commit") {
      console.warn(`[CorrelationId=${correlationId}] [UncertainOutcome] C# đã chốt vé nhưng phản hồi chậm -> giữ ThanhToan #${row.MaThanhToan} ở trạng thái 'ChoXuLy' chờ đối soát!`);
      return res.status(202).json({
        errorType: "UncertainOutcome",
        errorCode: "PAYMENT_PENDING_RECONCILIATION",
        retryable: false,
        correlationId,
        maThanhToan: row.MaThanhToan,
        maGiaoDich,
        maDatVe,
        trangThaiThanhToan: "ChoXuLy",
        reconcileEndpoint: `/api/thanhtoan/doi-soat/${maDatVe}`,
        message: "Giao dịch bị chậm phản hồi sau bước xác nhận; chưa rõ kết quả nên lưu ở trạng thái ChoXuLy. Hãy tra cứu hoặc đối soát (/api/thanhtoan/doi-soat) trước khi gửi lại hoặc hủy.",
      });
    }

    await pool.request().input("id", sql.Int, row.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThanhCong' WHERE MaThanhToan = @id");

    // BƯỚC 4 (gRPC Node.js -> Node.js): Đẩy thông báo vào hộp thư khách hàng qua ThongBaoGrpc (:6089)
    try {
      const formattedMoney = soTien.toLocaleString("vi-VN");
      const tenPhimText = donInfo.ten_phim ? ` cho phim "${donInfo.ten_phim}"` : "";
      await callGrpcWithRetry(
        thongBaoGrpcClient,
        "GuiThongBaoNoiBo",
        {
          ma_nguoi_dung: donInfo.ma_nguoi_dung,
          tieu_de: `Đặt vé thành công đơn #${maDatVe}!`,
          noi_dung: `Giao dịch thanh toán ${formattedMoney} đ qua ${phuongThuc}${tenPhimText} thành công (Mã GD: ${maGiaoDich}). Đã phát hành ${confirmReply.so_ve_phat_hanh} vé điện tử QR trong mục Vé Của Tôi!`,
          correlation_id: correlationId,
        },
        { deadlineMs: 5000, maxRetries: 1, correlationId }
      );
    } catch (notifyErr) {
      console.warn(`[CorrelationId=${correlationId}] [gRPC Warning] Không thể gửi thông báo qua ThongBaoGrpc:`, notifyErr.message);
    }

    const responseBody = {
      thanhCong: true,
      thongBao: "Giao dịch thanh toán và phát hành vé QR qua gRPC thành công!",
      maThanhToan: row.MaThanhToan,
      maGiaoDich,
      maDatVe,
      soTien,
      phuongThuc,
      ngayThanhToan: row.NgayThanhToan,
      soVePhatHanh: confirmReply.so_ve_phat_hanh,
      danhSachMaQR: confirmReply.danh_sach_ma_qr || [],
      correlationId,
    };

    if (idempotencyKey) {
      idempotencyCache.set(idempotencyKey, {
        expiresAt: Date.now() + 15 * 60 * 1000,
        statusCode: 200,
        body: responseBody,
      });
    }

    console.info(`[CorrelationId=${correlationId}] [ThanhToan] Hoàn tất GD #${row.MaThanhToan} cho đơn #${maDatVe}`);
    res.json(responseBody);
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, correlationId, message: "Lỗi xử lý thanh toán gRPC: " + err.message });
  }
});

// ĐỐI SOÁT TRẠNG THÁI CHƯA RÕ (Uncertain-Outcome Reconciliation):
// Kiểm tra trạng thái thực tế của đơn đặt vé tại DichVuDatVe trước khi chốt ThanhCong hay xử lý bù ThatBai!
app.post("/api/ThanhToan/doi-soat/:maDatVe", async (req, res) => {
  const correlationId = String(req.headers["x-correlation-id"] || `CID-REC-${Date.now()}`);
  try {
    const maDatVe = parseInt(req.params.maDatVe, 10);
    const pool = await getPool();
    const ttRes = await pool
      .request()
      .input("maDatVe", sql.Int, maDatVe)
      .query(`
        SELECT TOP 1 MaThanhToan, MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai
        FROM ThanhToan
        WHERE MaDatVe = @maDatVe
        ORDER BY NgayThanhToan DESC, MaThanhToan DESC
      `);

    if (ttRes.recordset.length === 0) {
      return res.status(404).json({
        errorType: "BusinessError",
        errorCode: "PAYMENT_NOT_FOUND",
        retryable: false,
        correlationId,
        message: `Đơn đặt vé #${maDatVe} chưa phát sinh giao dịch nào cần đối soát.`,
      });
    }

    const tt = ttRes.recordset[0];
    const donInfo = await callGrpcWithRetry(
      datVeGrpcClient,
      "LayDonChoThanhToan",
      { ma_dat_ve: maDatVe, correlation_id: correlationId },
      { deadlineMs: 6000, maxRetries: 2, correlationId }
    );

    if (donInfo.ton_tai && donInfo.trang_thai === "DaThanhToan") {
      if (tt.TrangThai !== "ThanhCong") {
        await pool.request().input("id", sql.Int, tt.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThanhCong' WHERE MaThanhToan = @id");
      }
      const confirmReply = await callGrpcWithRetry(
        datVeGrpcClient,
        "XacNhanThanhToanVaPhatHanhVe",
        {
          ma_dat_ve: maDatVe,
          phuong_thuc: tt.PhuongThuc,
          ma_giao_dich: tt.MaGiaoDich || "",
          correlation_id: correlationId,
          idempotency_key: `RECONCILE-${tt.MaThanhToan}`,
        },
        { deadlineMs: 6000, maxRetries: 2, correlationId }
      );

      console.info(`[CorrelationId=${correlationId}] [Reconcile] Đơn #${maDatVe} thực tế đã DaThanhToan -> Đồng bộ ThanhToan #${tt.MaThanhToan} thành ThanhCong (không trừ trùng).`);
      return res.json({
        reconciled: true,
        action: "CONFIRMED_FROM_DOWNSTREAM_TRUTH",
        correlationId,
        maThanhToan: tt.MaThanhToan,
        maDatVe,
        trangThaiThanhToan: "ThanhCong",
        trangThaiDonVe: "DaThanhToan",
        danhSachMaQR: confirmReply.danh_sach_ma_qr || [],
        message: "Đối soát thành công: Đơn đặt vé đã thực sự thanh toán trước đó, đã đồng bộ biên lai sang ThanhCong mà không thu tiền lần hai.",
      });
    }

    if (tt.TrangThai === "ChoXuLy") {
      await pool.request().input("id", sql.Int, tt.MaThanhToan).query("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaThanhToan = @id");
    }

    console.info(`[CorrelationId=${correlationId}] [Reconcile] Đơn #${maDatVe} chưa thanh toán (${donInfo.trang_thai}) -> Bù ThanhToan #${tt.MaThanhToan} thành ThatBai.`);
    return res.json({
      reconciled: true,
      action: "COMPENSATED_TO_FAILED",
      correlationId,
      maThanhToan: tt.MaThanhToan,
      maDatVe,
      trangThaiThanhToan: "ThatBai",
      trangThaiDonVe: donInfo.trang_thai || "Unknown",
      message: "Đối soát thành công: Đơn đặt vé chưa hoàn tất thanh toán ở dịch vụ Đặt vé, đã xử lý bù giao dịch sang ThatBai.",
    });
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, correlationId, message: "Lỗi đối soát giao dịch: " + err.message });
  }
});

// Hoàn tiền giao dịch và gọi gRPC sang DichVuDatVe (C#) -> DichVuQuanLySuatChieu (Python) giải phóng ghế
const handleHoanTien = async (req, res) => {
  const correlationId = String(req.headers["x-correlation-id"] || `CID-REF-${Date.now()}`);
  try {
    const id = parseInt(req.params.id, 10);
    const pool = await getPool();
    const ttRes = await pool
      .request()
      .input("id", sql.Int, id)
      .query("SELECT MaThanhToan, MaDatVe, TrangThai FROM ThanhToan WHERE MaThanhToan = @id");

    if (ttRes.recordset.length === 0) {
      return res.status(404).json({
        errorType: "BusinessError",
        errorCode: "PAYMENT_NOT_FOUND",
        retryable: false,
        correlationId,
        message: `Không tìm thấy giao dịch #${id}`,
      });
    }

    const currentTT = ttRes.recordset[0];
    if (currentTT.TrangThai === "HoanTien") {
      return res.status(409).json({
        errorType: "BusinessError",
        errorCode: "PAYMENT_ALREADY_REFUNDED",
        retryable: false,
        correlationId,
        message: `Giao dịch #${id} đã được hoàn tiền trước đó, không thể hoàn tiền trùng lặp.`,
      });
    }

    const maDatVe = currentTT.MaDatVe;

    await pool.request().input("id", sql.Int, id).query("UPDATE ThanhToan SET TrangThai = N'HoanTien' WHERE MaThanhToan = @id");

    let cancelReply;
    try {
      cancelReply = await callGrpcWithRetry(
        datVeGrpcClient,
        "HuyDonKhiHoanTien",
        {
          ma_dat_ve: maDatVe,
          ly_do: `Hoàn tiền giao dịch #${id}`,
          correlation_id: correlationId,
        },
        { deadlineMs: 6000, maxRetries: 2, correlationId }
      );
    } catch (rpcErr) {
      const mapped = mapGrpcErrorToHttp(rpcErr, correlationId, "DichVuDatVe");
      return res.status(mapped.status).json(mapped.body);
    }

    res.json({
      thanhCong: true,
      correlationId,
      message: `Đã hoàn tiền giao dịch #${id} và giải phóng ghế qua gRPC thành công (${cancelReply.thong_bao}).`,
    });
  } catch (err) {
    res.status(500).json({ errorType: "SystemError", retryable: true, correlationId, message: "Lỗi hoàn tiền gRPC: " + err.message });
  }
};

app.post("/api/ThanhToan/:id/hoan-tien", handleHoanTien);
app.put("/api/ThanhToan/:id/hoan-tien", handleHoanTien);

function startGrpcServer() {
  const grpcServer = new grpc.Server();

  grpcServer.addService(gwProto.CineGoServiceNode.service, {
    CheckHealth: (_call, callback) => {
      callback(null, {
        service_name: "DichVuThanhToan",
        language: "Node.js (Express + @grpc/grpc-js)",
        protocol: "gRPC (HTTP/2 + Protobuf)",
        grpc_port: GRPC_PORT,
        status: "Running",
        timestamp: new Date().toISOString(),
      });
    },
    InvokeOperation: async (call, callback) => {
      const req = call.request;
      const cid = req.correlation_id || `CID-JS-${Date.now()}`;
      try {
        console.info(`[CorrelationId=${cid}] [DichVuThanhToan] gRPC ${req.method} ${req.path}`);
        const p = req.path.startsWith("/") ? req.path : `/${req.path}`;
        const qs = req.query_string ? (req.query_string.startsWith("?") ? req.query_string : `?${req.query_string}`) : "";
        const url = `http://127.0.0.1:${PORT}${p}${qs}`;
        const method = (req.method || "GET").toUpperCase();
        const headers = {
          "content-type": "application/json",
          "x-correlation-id": cid,
        };
        if (req.idempotency_key) {
          headers["x-idempotency-key"] = req.idempotency_key;
        }
        if (req.headers && (req.headers["x-simulate-fault"] || req.headers["X-Simulate-Fault"])) {
          headers["x-simulate-fault"] = req.headers["x-simulate-fault"] || req.headers["X-Simulate-Fault"];
        }
        const fetchOpts = { method, headers };
        if (req.json_body && method !== "GET" && method !== "HEAD") {
          fetchOpts.body = req.json_body;
        }
        const resp = await fetch(url, fetchOpts);
        const text = await resp.text();
        callback(null, {
          status_code: resp.status,
          json_body: text,
          content_type: resp.headers.get("content-type") || "application/json",
          error_message: resp.status >= 400 ? text : "",
          error_type: resp.status < 400 ? "" : (resp.status >= 500 ? "ServiceError" : "BusinessError"),
          correlation_id: cid,
        });
      } catch (err) {
        callback(null, {
          status_code: 500,
          json_body: JSON.stringify({ errorType: "SystemError", message: err.message }),
          content_type: "application/json",
          error_message: err.message,
          error_type: "SystemError",
          correlation_id: cid,
        });
      }
    },
  });

  grpcServer.bindAsync(`${HOST}:${GRPC_PORT}`, grpc.ServerCredentials.createInsecure(), (err) => {
    if (err) {
      console.error("[Node.js gRPC] Lỗi bind DichVuThanhToan gRPC:", err);
      return;
    }
    console.log(`[Node.js gRPC] DichVuThanhToan gRPC Server listening on ${HOST}:${GRPC_PORT} -> Peers: DatVe(${DATVE_GRPC_ADDR}), ThongBao(${THONGBAO_GRPC_ADDR})`);
  });
}

app.listen(PORT, HOST, () => {
  console.log(`[Node.js HTTP] DichVuThanhToan listening on http://${HOST}:${PORT}`);
  startGrpcServer();
});
