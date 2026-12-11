const path = require("path");
const express = require("express");
const cors = require("cors");
const sql = require("mssql");
const grpc = require("@grpc/grpc-js");
const protoLoader = require("@grpc/proto-loader");

const app = express();
app.use(cors());
app.use(express.json());

const PORT = parseInt(process.env.PORT || "5089", 10);
const GRPC_PORT = parseInt(process.env.GRPC_PORT || "6089", 10);
const HOST = process.env.HOST || "0.0.0.0";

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

function ciGet(obj, key, fallback = undefined) {
  if (!obj || typeof obj !== "object") return fallback;
  const target = key.toLowerCase();
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === target) return obj[k];
  }
  return fallback;
}

function mapThongBao(r) {
  return {
    maThongBao: r.MaThongBao,
    maNguoiDung: r.MaNguoiDung,
    tenNguoiDung: r.HoTen || "Khách hàng",
    emailNguoiDung: r.Email || "",
    tieuDe: r.TieuDe,
    noiDung: r.NoiDung,
    ngayGui: r.NgayGui,
    daDoc: Boolean(r.DaDoc),
  };
}

async function insertNotificationInternal(maNguoiDung, tieuDe, noiDung) {
  const pool = await getPool();
  const ins = await pool
    .request()
    .input("maNguoiDung", sql.Int, maNguoiDung)
    .input("tieuDe", sql.NVarChar(200), tieuDe)
    .input("noiDung", sql.NVarChar(sql.MAX), noiDung)
    .query(`
      INSERT INTO ThongBao (MaNguoiDung, TieuDe, NoiDung, NgayGui, DaDoc)
      OUTPUT INSERTED.MaThongBao, INSERTED.NgayGui
      VALUES (@maNguoiDung, @tieuDe, @noiDung, GETDATE(), 0)
    `);
  return ins.recordset[0];
}

app.get("/", (_req, res) => {
  res.json({
    service: "DichVuThongBao",
    language: "Node.js (Express + @grpc/grpc-js)",
    port: PORT,
    grpcPort: GRPC_PORT,
    protocol: "gRPC (HTTP/2 + Protobuf)",
    status: "Running",
    description: "Dịch vụ SOA Quản lý Hộp thư Thông báo (Hỗ trợ gRPC Bắc-Nam & Liên dịch vụ Đông-Tây)",
    endpoints: ["/api/ThongBao", "/api/ThongBao/nguoidung/:id", "/api/ThongBao/chua-doc/:id"],
  });
});

app.get("/api/ThongBao", async (req, res) => {
  try {
    const pool = await getPool();
    const request = pool.request();
    let query = `
      SELECT tb.MaThongBao, tb.MaNguoiDung, nd.HoTen, nd.Email,
             tb.TieuDe, tb.NoiDung, tb.NgayGui, tb.DaDoc
      FROM ThongBao tb
      LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = tb.MaNguoiDung
      WHERE 1=1
    `;
    const daDocRaw = ciGet(req.query, "daDoc");
    if (daDocRaw !== undefined && daDocRaw !== "") {
      const daDoc = String(daDocRaw).toLowerCase() === "true" || String(daDocRaw) === "1";
      query += " AND tb.DaDoc = @daDoc";
      request.input("daDoc", sql.Bit, daDoc);
    }
    query += " ORDER BY tb.NgayGui DESC";
    const result = await request.query(query);
    res.json(result.recordset.map(mapThongBao));
  } catch (err) {
    res.status(500).json({ message: "Lỗi dịch vụ Thông báo: " + err.message });
  }
});

app.get("/api/ThongBao/nguoidung/:maNguoiDung", async (req, res) => {
  try {
    const maNguoiDung = parseInt(req.params.maNguoiDung, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("maNguoiDung", sql.Int, maNguoiDung)
      .query(`
        SELECT tb.MaThongBao, tb.MaNguoiDung, nd.HoTen, nd.Email,
               tb.TieuDe, tb.NoiDung, tb.NgayGui, tb.DaDoc
        FROM ThongBao tb
        LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = tb.MaNguoiDung
        WHERE tb.MaNguoiDung = @maNguoiDung
        ORDER BY tb.NgayGui DESC
      `);
    res.json(result.recordset.map(mapThongBao));
  } catch (err) {
    res.status(500).json({ message: "Lỗi dịch vụ Thông báo: " + err.message });
  }
});

app.get("/api/ThongBao/chua-doc/:maNguoiDung", async (req, res) => {
  try {
    const maNguoiDung = parseInt(req.params.maNguoiDung, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("maNguoiDung", sql.Int, maNguoiDung)
      .query("SELECT COUNT(*) AS SoChuaDoc FROM ThongBao WHERE MaNguoiDung = @maNguoiDung AND DaDoc = 0");
    res.json({
      maNguoiDung,
      soChuaDoc: result.recordset[0]?.SoChuaDoc || 0,
    });
  } catch (err) {
    res.status(500).json({ message: "Lỗi dịch vụ Thông báo: " + err.message });
  }
});

app.get("/api/ThongBao/:id", async (req, res) => {
  try {
    const id = parseInt(req.params.id, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("id", sql.Int, id)
      .query(`
        SELECT tb.MaThongBao, tb.MaNguoiDung, nd.HoTen, nd.Email,
               tb.TieuDe, tb.NoiDung, tb.NgayGui, tb.DaDoc
        FROM ThongBao tb
        LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = tb.MaNguoiDung
        WHERE tb.MaThongBao = @id
      `);
    if (result.recordset.length === 0) {
      return res.status(404).json({ message: `Không tìm thấy thông báo #${id}` });
    }
    res.json(mapThongBao(result.recordset[0]));
  } catch (err) {
    res.status(500).json({ message: "Lỗi dịch vụ Thông báo: " + err.message });
  }
});

app.post("/api/ThongBao", async (req, res) => {
  try {
    const maNguoiDung = parseInt(ciGet(req.body, "maNguoiDung", 0), 10);
    const tieuDe = String(ciGet(req.body, "tieuDe", "") || "").trim();
    const noiDung = ciGet(req.body, "noiDung", null);

    if (!maNguoiDung || !tieuDe) {
      return res.status(400).json({ message: "Mã người dùng và tiêu đề thông báo là bắt buộc." });
    }

    const row = await insertNotificationInternal(maNguoiDung, tieuDe, noiDung);
    res.status(201).json({
      maThongBao: row.MaThongBao,
      maNguoiDung,
      tieuDe,
      noiDung,
      ngayGui: row.NgayGui,
      daDoc: false,
    });
  } catch (err) {
    res.status(500).json({ message: "Lỗi gửi thông báo: " + err.message });
  }
});

app.post("/api/ThongBao/gui-tat-ca", async (req, res) => {
  try {
    const tieuDe = String(ciGet(req.body, "tieuDe", "") || "").trim();
    const noiDung = ciGet(req.body, "noiDung", null);
    if (!tieuDe) {
      return res.status(400).json({ success: false, message: "Tiêu đề thông báo không được để trống." });
    }

    const pool = await getPool();
    const ins = await pool
      .request()
      .input("tieuDe", sql.NVarChar(200), tieuDe)
      .input("noiDung", sql.NVarChar(sql.MAX), noiDung)
      .query(`
        INSERT INTO ThongBao (MaNguoiDung, TieuDe, NoiDung, NgayGui, DaDoc)
        SELECT MaNguoiDung, @tieuDe, @noiDung, GETDATE(), 0
        FROM NguoiDung
        WHERE TrangThai = 1
      `);

    const count = ins.rowsAffected[0] || 0;
    res.json({
      success: true,
      message: `Đã phát sóng thông báo tới ${count} người dùng thành công!`,
      soNguoiNhan: count,
    });
  } catch (err) {
    res.status(500).json({ success: false, message: "Lỗi gửi thông báo đồng loạt: " + err.message });
  }
});

app.put("/api/ThongBao/:id/doc", async (req, res) => {
  try {
    const id = parseInt(req.params.id, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("id", sql.Int, id)
      .query("UPDATE ThongBao SET DaDoc = 1 WHERE MaThongBao = @id");
    if ((result.rowsAffected[0] || 0) === 0) {
      return res.status(404).json({ message: `Không tìm thấy thông báo #${id}` });
    }
    res.json({ success: true, message: "Đã đánh dấu thông báo là đã đọc" });
  } catch (err) {
    res.status(500).json({ message: "Lỗi cập nhật thông báo: " + err.message });
  }
});

app.put("/api/ThongBao/nguoidung/:maNguoiDung/doc-tat-ca", async (req, res) => {
  try {
    const maNguoiDung = parseInt(req.params.maNguoiDung, 10);
    const pool = await getPool();
    await pool
      .request()
      .input("maNguoiDung", sql.Int, maNguoiDung)
      .query("UPDATE ThongBao SET DaDoc = 1 WHERE MaNguoiDung = @maNguoiDung");
    res.json({ success: true, message: "Đã đánh dấu tất cả thông báo là đã đọc" });
  } catch (err) {
    res.status(500).json({ message: "Lỗi cập nhật thông báo: " + err.message });
  }
});

app.delete("/api/ThongBao/:id", async (req, res) => {
  try {
    const id = parseInt(req.params.id, 10);
    const pool = await getPool();
    const result = await pool
      .request()
      .input("id", sql.Int, id)
      .query("DELETE FROM ThongBao WHERE MaThongBao = @id");
    if ((result.rowsAffected[0] || 0) === 0) {
      return res.status(404).json({ message: `Không tìm thấy thông báo #${id}` });
    }
    res.json({ success: true, message: "Đã xóa thông báo thành công" });
  } catch (err) {
    res.status(500).json({ message: "Lỗi xóa thông báo: " + err.message });
  }
});

// ============================================================================
// KHỞI ĐỘNG gRPC SERVER (@grpc/grpc-js) CHO GIAO TIẾP GATEWAY & LIÊN DỊCH VỤ
// ============================================================================
const loaderOpts = {
  keepCase: true,
  longs: String,
  enums: String,
  defaults: true,
  oneofs: true,
};

const gwProtoDef = protoLoader.loadSync(path.join(__dirname, "protos", "cinego_gateway.proto"), loaderOpts);
const tbProtoDef = protoLoader.loadSync(path.join(__dirname, "protos", "thongbao_service.proto"), loaderOpts);
const gwProto = grpc.loadPackageDefinition(gwProtoDef).cinego.gateway;
const tbProto = grpc.loadPackageDefinition(tbProtoDef).cinego.thongbao;

function startGrpcServer() {
  const grpcServer = new grpc.Server();

  // 1. Hợp đồng Bắc-Nam với CongKetNoiAPI
  grpcServer.addService(gwProto.CineGoServiceNode.service, {
    CheckHealth: (_call, callback) => {
      callback(null, {
        service_name: "DichVuThongBao",
        language: "Node.js (Express + @grpc/grpc-js)",
        protocol: "gRPC (HTTP/2 + Protobuf)",
        grpc_port: GRPC_PORT,
        status: "Running",
        timestamp: new Date().toISOString(),
      });
    },
    InvokeOperation: async (call, callback) => {
      const req = call.request;
      const cid = req.correlation_id || `CID-TB-${Date.now()}`;
      try {
        console.info(`[CorrelationId=${cid}] [DichVuThongBao] gRPC ${req.method} ${req.path}`);
        const p = req.path.startsWith("/") ? req.path : `/${req.path}`;
        const qs = req.query_string ? (req.query_string.startsWith("?") ? req.query_string : `?${req.query_string}`) : "";
        const url = `http://127.0.0.1:${PORT}${p}${qs}`;
        const method = (req.method || "GET").toUpperCase();
        const fetchOpts = {
          method,
          headers: { "content-type": "application/json", "x-correlation-id": cid },
        };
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

  // 2. Hợp đồng Đông-Tây: DichVuThanhToan gọi trực tiếp qua gRPC để bắn thông báo xác nhận vé
  grpcServer.addService(tbProto.ThongBaoGrpc.service, {
    GuiThongBaoNoiBo: async (call, callback) => {
      try {
        const { ma_nguoi_dung, tieu_de, noi_dung, correlation_id } = call.request;
        console.info(`[CorrelationId=${correlation_id || "-"}] [ThongBaoGrpc] GuiThongBaoNoiBo user=#${ma_nguoi_dung}`);
        if (!ma_nguoi_dung || !tieu_de) {
          return callback(null, {
            thanh_cong: false,
            ma_thong_bao: 0,
            thong_bao: "Thiếu mã người dùng hoặc tiêu đề thông báo.",
          });
        }
        const row = await insertNotificationInternal(ma_nguoi_dung, tieu_de, noi_dung || "");
        callback(null, {
          thanh_cong: true,
          ma_thong_bao: row.MaThongBao,
          thong_bao: "Đã gửi thông báo nội bộ qua gRPC thành công!",
        });
      } catch (err) {
        callback(null, {
          thanh_cong: false,
          ma_thong_bao: 0,
          thong_bao: "Lỗi gRPC GuiThongBaoNoiBo: " + err.message,
        });
      }
    },
  });

  grpcServer.bindAsync(`${HOST}:${GRPC_PORT}`, grpc.ServerCredentials.createInsecure(), (err) => {
    if (err) {
      console.error("[Node.js gRPC] Lỗi bind DichVuThongBao gRPC:", err);
      return;
    }
    console.log(`[Node.js gRPC] DichVuThongBao gRPC Server listening on ${HOST}:${GRPC_PORT} (CineGoServiceNode + ThongBaoGrpc)`);
  });
}

app.listen(PORT, HOST, () => {
  console.log(`[Node.js HTTP] DichVuThongBao listening on http://${HOST}:${PORT}`);
  startGrpcServer();
});
