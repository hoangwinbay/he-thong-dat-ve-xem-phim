@echo off
chcp 65001 >nul
echo =======================================================================
echo       DANG DUNG CAC TIEN TRINH POLYGLOT SOA CINEGO (C#/PYTHON/NODE)...
echo =======================================================================
taskkill /F /IM dotnet.exe 2>nul
powershell -NoProfile -Command "foreach ($p in @(5005,5244,5086,5081,5053,5087,5089,5074,5254)) { Get-NetTCPConnection -LocalPort $p -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess -Unique | ForEach-Object { Stop-Process -Id $_ -Force -ErrorAction SilentlyContinue } }"
echo Da dung toan bo dich vu CineGo thanh cong!
pause
