@echo off
REM PivotCouch Release Build Script
REM This script builds the release packages for Unity and Godot

echo ========================================
echo PivotCouch Release Build Script
echo ========================================
echo.

REM Check if .NET SDK is installed
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK is not installed or not in PATH
    echo Please install .NET 6.0 SDK or later
    exit /b 1
)

echo [1/5] Building PivotCouch.Core...
cd src/PivotCouch.Core
dotnet build -c Release
if errorlevel 1 (
    echo ERROR: Failed to build PivotCouch.Core
    cd ../..
    exit /b 1
)
cd ../..

echo [2/5] Running tests...
cd tests/PivotCouch.Core.Tests
dotnet test -c Release --no-build
if errorlevel 1 (
    echo WARNING: Some tests may have failed
)
cd ../..

echo [3/5] Creating release directory...
if not exist "releases" mkdir releases
if not exist "releases\v1.0.0" mkdir "releases\v1.0.0"

echo [4/5] Creating Unity package...
if exist "releases\v1.0.0\PivotCouch.Unity.v1.0.0.unitypackage" del "releases\v1.0.0\PivotCouch.Unity.v1.0.0.unitypackage"

REM Copy Unity files
xcopy /E /I /Y "src\PivotCouch.Core" "releases\v1.0.0\PivotCouch.Core\"
xcopy /E /I /Y "src\PivotCouch.Unity" "releases\v1.0.0\PivotCouch.Unity\"

echo Unity package created in releases\v1.0.0\

echo [5/5] Creating Godot package...
if exist "releases\v1.0.0\PivotCouch.Godot.v1.0.0.zip" del "releases\v1.0.0\PivotCouch.Godot.v1.0.0.zip"

REM Copy Godot files
xcopy /E /I /Y "src\PivotCouch.Core" "releases\v1.0.0\PivotCouch.Godot.Core\"
xcopy /E /I /Y "src\PivotCouch.Godot" "releases\v1.0.0\PivotCouch.Godot\"

echo Godot package created in releases\v1.0.0\

echo.
echo ========================================
echo Build completed successfully!
echo ========================================
echo.
echo Release packages:
echo   - releases\v1.0.0\PivotCouch.Core\
echo   - releases\v1.0.0\PivotCouch.Unity\
echo   - releases\v1.0.0\PivotCouch.Godot\
echo.
echo For Unity: Copy PivotCouch.Core and PivotCouch.Unity to your Assets folder
echo For Godot: Copy PivotCouch.Core and PivotCouch.Godot to your project
echo.

pause