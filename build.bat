@echo off
setlocal EnableDelayedExpansion

:: ── usage ─────────────────────────────────────────────────────────────────────
if "%~1"=="" (
    echo.
    echo  Usage:
    echo    Single image:  build.bat photo.jpg
    echo    Animated GIF:  build.bat animation.gif
    echo    Slideshow:     build.bat img1.jpg img2.png img3.webp ...
    echo.
    echo  Slideshow timing: set SLIDE_SECONDS=10 before running ^(1-3600, default 5^)
    echo.
    echo  Output: screensaver.scr  ^(self-contained, no external files needed^)
    echo.
    exit /b 1
)

:: ── seconds per slide (optional SLIDE_SECONDS environment variable) ──────────
if not defined SLIDE_SECONDS set "SLIDE_SECONDS=5"
set "SLIDE_MS="
echo(!SLIDE_SECONDS!| findstr /r /x "[1-9] [1-9][0-9] [1-9][0-9][0-9] [1-3][0-9][0-9][0-9]" >nul && set /a SLIDE_MS=SLIDE_SECONDS*1000
if not defined SLIDE_MS set "SLIDE_MS=9999999"
if !SLIDE_MS! GTR 3600000 (
    echo ERROR: SLIDE_SECONDS must be a whole number from 1 to 3600.
    exit /b 1
)

:: ── verify all supplied images exist ─────────────────────────────────────────
for %%F in (%*) do (
    if not exist "%%~F" (
        echo ERROR: File not found: %%~F
        exit /b 1
    )
)

:: ── check toolchain ───────────────────────────────────────────────────────────
where g++     >nul 2>&1 || ( echo ERROR: g++ not found. Install MinGW-w64 and add it to PATH. & exit /b 1 )
where windres >nul 2>&1 || ( echo ERROR: windres not found. Install MinGW-w64 and add it to PATH. & exit /b 1 )

:: ── copy each image to a numbered temp file and build the resource script ─────
echo [1/4] Preparing images...
echo #include "resource.h" > _resource.rc
set /a ID=101
for %%F in (%*) do (
    if /i "%%~xF"==".webp" (
        set "WEBP_SRC=%%~fF"
        call :check_webp
        if errorlevel 1 ( echo ERROR: Could not read "%%~F" & goto :cleanup_fail )
    )
    copy /y "%%~F" "_img_!ID!.tmp" >nul
    if errorlevel 1 ( echo ERROR: Could not copy "%%~F" & goto :cleanup_fail )
    echo !ID! RCDATA "_img_!ID!.tmp" >> _resource.rc
    set /a ID+=1
)
set /a COUNT=ID-101
echo   Embedded !COUNT! image(s^).

echo [2/4] Generating resource file...
:: (already written above)

echo [3/4] Compiling resources...
windres _resource.rc -o _resource.o
if errorlevel 1 ( echo ERROR: windres failed. & goto :cleanup_fail )

echo [4/4] Compiling screensaver...
g++ -O2 -std=c++14 -DSLIDE_DURATION_MS=!SLIDE_MS!u screensaver.cpp _resource.o ^
    -o screensaver.scr ^
    -lgdiplus -lgdi32 -lole32 -luuid -lshell32 ^
    -mwindows ^
    -s ^
    -static -static-libgcc -static-libstdc++
if errorlevel 1 ( echo ERROR: Compilation failed. & goto :cleanup_fail )

:: ── clean up ──────────────────────────────────────────────────────────────────
del /q _resource.rc _resource.o 2>nul
for /l %%N in (101,1,200) do if exist "_img_%%N.tmp" del /q "_img_%%N.tmp"

echo.
echo  SUCCESS: screensaver.scr created!
echo.
echo  To test:      screensaver.scr /s
echo  To install:   copy screensaver.scr "%%SystemRoot%%\System32\"
echo.
exit /b 0

:: ── check that Windows can decode %WEBP_SRC%, and warn if it is animated ──────
:check_webp
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; try { Add-Type -AssemblyName PresentationCore; $in=[IO.File]::OpenRead($env:WEBP_SRC); $dec=[Windows.Media.Imaging.BitmapDecoder]::Create($in,'PreservePixelFormat','OnLoad'); $in.Close(); if ($dec.Frames.Count -gt 1) { Write-Host '  WARNING: animated WebP - only the first frame is shown. Convert it to GIF to keep the animation.' } } catch { Write-Host ('  ' + $_.Exception.Message); Write-Host '  Check that the file is valid and that WebP Image Extensions (Microsoft Store) is installed.'; exit 1 }"
exit /b %errorlevel%

:cleanup_fail
del /q _resource.rc _resource.o 2>nul
for /l %%N in (101,1,200) do if exist "_img_%%N.tmp" del /q "_img_%%N.tmp"
exit /b 1
