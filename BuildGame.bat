@echo off
REM Build script for Gem Match 3 game

set UNITY_PATH=C:\Program Files\Unity\Hub\Editor\2022.3.4f1\Editor\Unity.exe
set PROJECT_PATH=%~dp0
set BUILD_PATH=%PROJECT_PATH%Build\Windows
set LOG_FILE=%PROJECT_PATH%build.log

echo Starting build process...
echo Project Path: %PROJECT_PATH%
echo Build Path: %BUILD_PATH%

REM Create build directory if it doesn't exist
if not exist "%BUILD_PATH%" mkdir "%BUILD_PATH%"

REM Run Unity in batch mode to build the project
"%UNITY_PATH%" -quit -batchmode -projectPath "%PROJECT_PATH%" -buildWindows64Player "%BUILD_PATH%\GemMatch3.exe" -logFile "%LOG_FILE%"

if %ERRORLEVEL% EQU 0 (
    echo Build completed successfully!
    echo Build location: %BUILD_PATH%\GemMatch3.exe
    echo Log file: %LOG_FILE%
) else (
    echo Build failed with error code %ERRORLEVEL%
    echo Check log file for details: %LOG_FILE%
)

pause
