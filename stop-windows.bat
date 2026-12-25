@echo off
cd /d "%~dp0"
taskkill /f /im nginx.exe
docker compose -f docker-compose.windows.yml down
pause
