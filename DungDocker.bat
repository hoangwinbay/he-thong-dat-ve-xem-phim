@echo off
chcp 65001 >nul
echo =======================================================================
echo       DANG DUNG HE THONG DOCKER COMPOSE CINEGO...
echo =======================================================================
docker compose down
echo Da dung toan bo Docker container thanh cong (du lieu SQL van duoc giu trong volume)!
pause
