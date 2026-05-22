@echo off
setlocal enabledelayedexpansion

echo.
echo ========================================
echo.
echo GRC auto Modding Build Script
echo.
echo ========================================
echo.

:: Project settings
set "PROJECT_NAME=GRC auto"
set "PROJECT_DIR=GRC auto"
set "SOLUTION_FILE=GRC auto.sln"
set "GAME_PATH=H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle"

:: Get script directory (absolute path)
set "SCRIPT_DIR=%~dp0"
set "SOURCE_ROOT=%SCRIPT_DIR:~0,-1%"

:: Build configuration (default: Debug)
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Debug"

:: Optional override game path (2nd arg)
if not "%~2"=="" set "GAME_PATH=%~2"

:: Build paths
set "DLL_NAME=%PROJECT_NAME%.dll"
set "MODS_DIR=%GAME_PATH%\Mods"
set "SOURCE_DLL=%SOURCE_ROOT%\%PROJECT_DIR%\bin\%CONFIG%\%DLL_NAME%"
set "TARGET_DLL=%MODS_DIR%\%DLL_NAME%"
set "SOLUTION_PATH=%SOURCE_ROOT%\%SOLUTION_FILE%"

:: Find MSBuild
set "MSBUILD_PATH="

:: Prefer vswhere if available (most robust)
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%VSWHERE%" (
    for /f "usebackq tokens=* delims=" %%I in (`"%VSWHERE%" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do (
        set "MSBUILD_PATH=%%I"
        goto msbuild_found
    )
)

:: Visual Studio 18 Community
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\18\Enterprise\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\18\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
)

:: Visual Studio 2026 Community
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2026\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2026\Community\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2026\Professional\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2026\Professional\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2026\Enterprise\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2026\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
)

:: Visual Studio 2022 Community
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
)
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
)

:: Visual Studio 2019 Community
if "!MSBUILD_PATH!"=="" if exist "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD_PATH=C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
)

:: Fallback: PATH lookup
if "!MSBUILD_PATH!"=="" (
    for /f "tokens=* delims=" %%I in ('where msbuild 2^>nul') do (
        set "MSBUILD_PATH=%%I"
        goto msbuild_found
    )
)

:msbuild_found

if "!MSBUILD_PATH!"=="" (
    echo [ERROR] MSBuild not found.
    echo [ERROR] Please check if Visual Studio is installed.
    pause
    exit /b 1
)

echo [INFO] MSBuild path: !MSBUILD_PATH!
echo.

:: Verify game directory (for MelonLoader dll lookup + Mods deploy)
if not exist "!GAME_PATH!" (
    echo [ERROR] Game directory not found: !GAME_PATH!
    echo [INFO] Please check the game path and modify the script.
    pause
    exit /b 1
)

:: Ensure MelonLoader.dll exists in repo lib (used by csproj HintPath)
set "MELON_DLL=%SOURCE_ROOT%\%PROJECT_DIR%\lib\MelonLoader.dll"
if not exist "!MELON_DLL!" (
    echo [INFO] MelonLoader.dll not found in repo lib, trying to copy from game folder...
    set "MELON_SRC="
    if exist "!GAME_PATH!\MelonLoader\net472\MelonLoader.dll" set "MELON_SRC=!GAME_PATH!\MelonLoader\net472\MelonLoader.dll"
    if not defined MELON_SRC if exist "!GAME_PATH!\MelonLoader\net35\MelonLoader.dll" set "MELON_SRC=!GAME_PATH!\MelonLoader\net35\MelonLoader.dll"
    if not defined MELON_SRC if exist "!GAME_PATH!\MelonLoader.dll" set "MELON_SRC=!GAME_PATH!\MelonLoader.dll"

    if not defined MELON_SRC (
        for /f "usebackq tokens=* delims=" %%F in (`dir /b /s "!GAME_PATH!\MelonLoader.dll" 2^>nul`) do (
            set "MELON_SRC=%%F"
            goto melonsrc_found
        )
    )

    :melonsrc_found
    if defined MELON_SRC (
        if not exist "%SOURCE_ROOT%\%PROJECT_DIR%\lib" mkdir "%SOURCE_ROOT%\%PROJECT_DIR%\lib" >nul 2>&1
        copy /y "!MELON_SRC!" "!MELON_DLL!" >nul
        if exist "!MELON_DLL!" (
            echo [INFO] MelonLoader.dll copied to: !MELON_DLL!
        )
    )
)

if not exist "!MELON_DLL!" (
    echo [ERROR] MelonLoader.dll not found.
    echo [ERROR] Expected at: !MELON_DLL!
    echo [INFO] Put MelonLoader.dll into "%SOURCE_ROOT%\%PROJECT_DIR%\lib\" or install MelonLoader in the game folder.
    pause
    exit /b 1
)

echo [INFO] Starting %CONFIG% build...
echo [INFO] GamePath: !GAME_PATH!
echo.

:: Restore NuGet packages
echo [INFO] Restoring NuGet packages...
"!MSBUILD_PATH!" "!SOLUTION_PATH!" /p:Configuration=%CONFIG% /p:Platform="Any CPU" /p:GamePath="!GAME_PATH!" /p:MelonLoaderHintPath="!MELON_DLL!" /t:Restore /v:minimal /nologo

:: Build project
echo [INFO] Building project...
"!MSBUILD_PATH!" "!SOLUTION_PATH!" /p:Configuration=%CONFIG% /p:Platform="Any CPU" /p:GamePath="!GAME_PATH!" /p:MelonLoaderHintPath="!MELON_DLL!" /t:Build /v:minimal /nologo

if errorlevel 1 (
    echo.
    echo ========================================
    echo [ERROR] Build failed
    echo ========================================
    pause
    exit /b 1
)

echo.
echo ========================================
echo [SUCCESS] Build completed
echo ========================================
echo.

:: Verify DLL file
if not exist "!SOURCE_DLL!" (
    echo [ERROR] DLL file not found: !SOURCE_DLL!
    pause
    exit /b 1
)

for %%F in ("!SOURCE_DLL!") do (
    set "FILE_SIZE=%%~zF"
    set "FILE_TIME=%%~tF"
)

echo [INFO] Built DLL file: !SOURCE_DLL!
echo [INFO] File size: !FILE_SIZE! bytes
echo [INFO] Modified time: !FILE_TIME!
echo.

if !FILE_SIZE! LSS 1024 (
    echo [ERROR] DLL file size is too small: !FILE_SIZE! bytes
    pause
    exit /b 1
)

:: Copy to Mods directory
echo ========================================
echo [STEP] Copying DLL to Mods directory...
echo ========================================
echo.

if not exist "!GAME_PATH!" (
    echo [ERROR] Game directory not found: !GAME_PATH!
    pause
    exit /b 1
)

if not exist "!MODS_DIR!" (
    echo [INFO] Creating Mods directory...
    mkdir "!MODS_DIR!"
)

echo [INFO] Copying !SOURCE_DLL!
echo [INFO]      to !TARGET_DLL!
echo.

copy /Y "!SOURCE_DLL!" "!TARGET_DLL!" >nul

if errorlevel 1 (
    echo [ERROR] File copy failed
    pause
    exit /b 1
)

:: Verify copied file
for %%F in ("!TARGET_DLL!") do set "COPIED_SIZE=%%~zF"

if not "!FILE_SIZE!"=="!COPIED_SIZE!" (
    echo [ERROR] File sizes do not match!
    echo [ERROR] Source: !FILE_SIZE! bytes
    echo [ERROR] Copied: !COPIED_SIZE! bytes
    pause
    exit /b 1
)

echo ========================================
echo [SUCCESS] DLL copied successfully
echo ========================================
echo.
echo [INFO]  Source: !SOURCE_DLL!
echo [INFO]  Target: !TARGET_DLL!
echo [INFO]  File size: !COPIED_SIZE! bytes
echo.

pause


