@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"

rem Usage: start.bat [sqlite] [nobrowser]
rem   sqlite     store the game in MetroHunt.Server\metrohunt.db instead of SQL Server
rem   nobrowser  do not open http://localhost:5173 when everything is up

set "DB_MODE=SqlServer"
set "OPEN_BROWSER=1"
for %%A in (%*) do (
    if /i "%%~A"=="sqlite" set "DB_MODE=Sqlite"
    if /i "%%~A"=="nobrowser" set "OPEN_BROWSER=0"
)

echo ========================================================
echo   Metro Hunt - starting the API and the web client
echo   Database: !DB_MODE!
echo ========================================================

call :probe http://localhost:5000/api/health
if errorlevel 1 (
    taskkill /F /IM "MetroHunt.Api.exe" >nul 2>&1
    echo [1/2] Starting the API on http://localhost:5000 ...
    start "MetroHunt API" /D "%~dp0MetroHunt.Server" cmd /k "set Database__Provider=!DB_MODE!&& dotnet run --urls http://localhost:5000"
) else (
    echo [1/2] The API already answers on port 5000; reusing it.
)

echo       Waiting for the API. The first start can take a minute while SQL Server boots...
set /a TRIES=0
:wait_api
call :probe http://localhost:5000/api/health
if not errorlevel 1 goto api_ready
set /a TRIES+=1
if !TRIES! geq 90 (
    echo [WARNING] The API did not answer within 3 minutes. Check the "MetroHunt API" window.
    goto start_client
)
powershell -NoProfile -Command "Start-Sleep -Seconds 2" >nul 2>&1
goto wait_api

:api_ready
echo       The API is up.

:start_client
if not exist "client\node_modules\" (
    echo       Installing web client packages - first run only...
    pushd client
    call npm ci --no-audit --no-fund
    popd
)

call :port_open 5173
if errorlevel 1 (
    echo [2/2] Starting the web client on http://localhost:5173 ...
    start "MetroHunt Client" /D "%~dp0client" cmd /k "npm run dev"
) else (
    echo [2/2] The web client already answers on port 5173; reusing it.
)

echo ========================================================
echo   Game:    http://localhost:5173
echo   API:     http://localhost:5000/api/health
echo   Swagger: http://localhost:5000/swagger
echo   Close the two windows to stop Metro Hunt.
echo ========================================================

if "!OPEN_BROWSER!"=="1" (
    powershell -NoProfile -Command "Start-Sleep -Seconds 3" >nul 2>&1
    start "" http://localhost:5173
)
endlocal
exit /b 0

rem Succeeds when the URL answers 200.
:probe
powershell -NoProfile -Command "try { $r = Invoke-WebRequest -UseBasicParsing -Uri '%~1' -TimeoutSec 5; if ($r.StatusCode -eq 200) { exit 0 } } catch { }; exit 1" >nul 2>&1
exit /b %errorlevel%

rem Succeeds when something listens on the local TCP port (a busy dev server may answer HTTP slowly).
:port_open
powershell -NoProfile -Command "$c = New-Object Net.Sockets.TcpClient; try { $c.Connect('127.0.0.1', %~1); exit 0 } catch { exit 1 } finally { $c.Close() }" >nul 2>&1
exit /b %errorlevel%
