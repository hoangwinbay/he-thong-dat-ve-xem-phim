# PowerShell script khoi chay he thong SOA Da Ngon Ngu giao tiep gRPC (C# + Python + Node.js) - CINEGO
Write-Host "=======================================================================" -ForegroundColor Cyan
Write-Host "   KHOI CHAY HE THONG DAT VE CINEGO (POLYGLOT SOA + gRPC HTTP/2)" -ForegroundColor Yellow
Write-Host "=======================================================================" -ForegroundColor Cyan

$root = $PSScriptRoot

Write-Host "[-] Kiem tra va bien dich cac du an C# (.NET 8 + gRPC Protobuf)..." -ForegroundColor Cyan
dotnet build (Join-Path $root "HeThongDatVeXemPhim.sln") -v q --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "[X] Bien dich C# that bai! Vui long kiem tra lai loi code." -ForegroundColor Red
    exit $LASTEXITCODE
}

$services = @(
    @{ Name = "DichVuQuanLyNguoiDung"; Lang = "C# .NET 8 gRPC"; Port = "5244 / gRPC 6244"; Cmd = "dotnet run --no-build" },
    @{ Name = "DichVuQuanLyPhim"; Lang = "Python FastAPI+gRPC"; Port = "5081 / gRPC 6081"; Cmd = "python app.py" },
    @{ Name = "DichVuQuanLySuatChieu"; Lang = "Python FastAPI+gRPC"; Port = "5053 / gRPC 6053"; Cmd = "python app.py" },
    @{ Name = "DichVuDatVe"; Lang = "C# .NET 8 gRPC"; Port = "5086 / gRPC 6086"; Cmd = "dotnet run --no-build" },
    @{ Name = "DichVuThongBao"; Lang = "Node.js gRPC"; Port = "5089 / gRPC 6089"; Cmd = "node server.js" },
    @{ Name = "DichVuThanhToan"; Lang = "Node.js gRPC"; Port = "5087 / gRPC 6087"; Cmd = "node server.js" },
    @{ Name = "CongKetNoiAPI"; Lang = "C# gRPC Gateway"; Port = "5005"; Cmd = "dotnet run --no-build" },
    @{ Name = "GiaoDienQuanTri"; Lang = "C# MVC"; Port = "5074"; Cmd = "dotnet run --no-build" },
    @{ Name = "GiaoDienKhachHang"; Lang = "C# MVC"; Port = "5254"; Cmd = "dotnet run --no-build" }
)

foreach ($s in $services) {
    Write-Host "[-] Dang khoi chay [$($s.Lang)] $($s.Name) (Port $($s.Port))..." -ForegroundColor Green
    $projectDir = Join-Path $root $s.Name
    $title = "[$($s.Lang)] $($s.Name) ($($s.Port))"
    $cmd = "try { `$host.UI.RawUI.WindowTitle = '$title' } catch {}; Set-Location -LiteralPath '$projectDir'; $($s.Cmd)"
    Start-Process powershell.exe -ArgumentList "-NoExit", "-Command", $cmd
    Start-Sleep -Milliseconds 350
}

Write-Host ""
Write-Host "=======================================================================" -ForegroundColor Cyan
Write-Host "  TOAN BO HE THONG POLYGLOT SOA + gRPC (9 TIEN TRINH) DA KHOI CHAY!" -ForegroundColor Green
Write-Host "  - API Gateway (REST->gRPC):  http://localhost:5005" -ForegroundColor White
Write-Host "  - Giao dien Khach hang:      http://localhost:5254" -ForegroundColor White
Write-Host "  - Giao dien Quan tri:        http://localhost:5074" -ForegroundColor White
Write-Host "  - [C#]     QL Nguoi Dung:    HTTP :5244 | gRPC :6244" -ForegroundColor White
Write-Host "  - [C#]     Dat Ve & Ve QR:   HTTP :5086 | gRPC :6086 (-> Python :6053)" -ForegroundColor White
Write-Host "  - [Python] Phim & Danh Gia:  HTTP :5081 | gRPC :6081" -ForegroundColor White
Write-Host "  - [Python] Suat/Phong/Ghe:   HTTP :5053 | gRPC :6053 (SuatChieuGrpc)" -ForegroundColor White
Write-Host "  - [NodeJS] Thanh Toan:       HTTP :5087 | gRPC :6087 (-> C# :6086 & Node :6089)" -ForegroundColor White
Write-Host "  - [NodeJS] Thong Bao:        HTTP :5089 | gRPC :6089 (ThongBaoGrpc)" -ForegroundColor White
Write-Host "=======================================================================" -ForegroundColor Cyan
