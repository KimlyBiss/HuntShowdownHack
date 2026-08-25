@echo off
echo Starting Hunt ESP as Administrator...
echo.
echo Requesting admin rights...
timeout /t 2

powershell -Command "Start-Process -FilePath 'dotnet' -ArgumentList 'run -c Release' -Verb RunAs"

pause