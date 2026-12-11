@echo off
chcp 65001 >nul
echo =======================================================================
echo    KHOI CHAY HE THONG CINEGO POLYGLOT SOA BANG DOCKER COMPOSE...
echo =======================================================================
docker compose up --build -d
echo.
echo Da khoi chay cac container! Truy cap:
echo   - Web Khach Hang:      http://localhost:5254
echo   - Web Quan Tri:        http://localhost:5074
echo   - API Gateway Console: http://localhost:5005
echo   - SQL Server Container: localhost,14330 (sa / CineGo@2026!)
pause
