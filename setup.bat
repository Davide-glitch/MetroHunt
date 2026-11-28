@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"

echo ========================================================
echo   Metro Hunt - first-time setup
echo ========================================================
echo.

rem 1. .NET SDK
echo [1/4] Checking the .NET SDK...
where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] The .NET SDK is not installed or not on PATH.
    echo         Install the .NET 9 SDK: https://dotnet.microsoft.com/download/dotnet/9.0
    pause
    exit /b 1
)
for /f "tokens=*" %%v in ('dotnet --version') do set "DOTNET_VER=%%v"
echo       .NET SDK !DOTNET_VER!
echo.

rem 2. Node.js and npm
echo [2/4] Checking Node.js and npm...
where node >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Node.js is not installed or not on PATH.
    echo         Install Node.js 20.19 or newer: https://nodejs.org/
    pause
    exit /b 1
)
node -e "const [a,b]=process.versions.node.split('.').map(Number);process.exit(a>20||(a===20&&b>=19)?0:1)"
if errorlevel 1 (
    for /f "tokens=*" %%v in ('node -v') do echo [ERROR] Node.js %%v is too old. Vite 8 needs Node.js 20.19 or newer.
    pause
    exit /b 1
)
for /f "tokens=*" %%v in ('node -v') do set "NODE_VER=%%v"
for /f "tokens=*" %%v in ('npm -v') do set "NPM_VER=%%v"
echo       Node.js !NODE_VER!, npm !NPM_VER!
echo.

rem 3. Database
echo [3/4] Preparing the database...
set "START_ARGS="
where docker >nul 2>&1
if errorlevel 1 (
    echo       Docker was not found, so SQL Server cannot be started for you.
    echo       Metro Hunt will use a local SQLite file instead: start it with "start.bat sqlite".
    echo       If you have your own SQL Server on port 1433, set ConnectionStrings__DefaultConnection.
    set "START_ARGS=sqlite"
) else (
    docker compose up -d
    if errorlevel 1 (
        echo [WARNING] Could not start the SQL Server container. Is Docker Desktop running?
        echo           You can still play with "start.bat sqlite".
        set "START_ARGS=sqlite"
    ) else (
        echo       SQL Server is starting in Docker on port 1433. The API waits for it on first launch.
    )
)
echo.

rem 4. Dependencies
echo [4/4] Restoring and building...
dotnet build MetroHunt.sln --configuration Debug
if errorlevel 1 (
    echo [ERROR] The .NET build failed.
    pause
    exit /b 1
)

pushd client
call npm ci --no-audit --no-fund
if errorlevel 1 (
    popd
    echo [ERROR] npm ci failed.
    pause
    exit /b 1
)
popd

echo.
echo ========================================================
echo   Setup complete.
echo   Start the game with:  start.bat !START_ARGS!
echo   Run the tests with:   dotnet test MetroHunt.sln
echo ========================================================
echo.

set /p RUN_NOW="Start Metro Hunt now? (Y/N): "
if /i "!RUN_NOW!"=="Y" call "%~dp0start.bat" !START_ARGS!

endlocal
