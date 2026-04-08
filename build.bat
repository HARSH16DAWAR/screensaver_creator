@echo off
setlocal EnableDelayedExpansion

:: ── usage check ──────────────────────────────────────────────────────────────
if "%~1"=="" (
    echo.
    echo  Usage:  build.bat ^<path-to-image^>
    echo  Example: build.bat C:\Pictures\wallpaper.jpg
    echo.
    echo  Supported formats: JPEG, PNG, BMP, TIFF, GIF
    echo  Output: screensaver.scr  ^(self-contained, no external files needed^)
    echo.
    exit /b 1
)

:: ── verify image exists ───────────────────────────────────────────────────────
if not exist "%~1" (
    echo ERROR: Image not found: %~1
    exit /b 1
)

:: ── check toolchain ───────────────────────────────────────────────────────────
where g++     >nul 2>&1 || ( echo ERROR: g++ not found. Install MinGW-w64 and add it to PATH. & exit /b 1 )
where windres >nul 2>&1 || ( echo ERROR: windres not found. Install MinGW-w64 and add it to PATH. & exit /b 1 )

echo [1/4] Copying image...
copy /y "%~1" "_embedded_image.tmp" >nul
if errorlevel 1 ( echo ERROR: Could not copy "%~1" & exit /b 1 )

echo [2/4] Generating resource file...
(
    echo #include "resource.h"
    echo IDR_IMAGE RCDATA "_embedded_image.tmp"
) > _resource.rc

echo [3/4] Compiling resources...
windres _resource.rc -o _resource.o
if errorlevel 1 ( echo ERROR: windres failed. & goto :cleanup_fail )

echo [4/4] Compiling screensaver...
g++ -O2 -std=c++14 screensaver.cpp _resource.o ^
    -o screensaver.scr ^
    -lgdiplus -lgdi32 -lole32 -luuid -lshell32 ^
    -mwindows ^
    -static -static-libgcc -static-libstdc++
if errorlevel 1 ( echo ERROR: Compilation failed. & goto :cleanup_fail )

:: ── clean up temp files ───────────────────────────────────────────────────────
del /q _embedded_image.tmp _resource.rc _resource.o 2>nul

echo.
echo  SUCCESS: screensaver.scr created!
echo.
echo  To test:          screensaver.scr /s
echo  To configure:     screensaver.scr /c
echo  To install:       copy screensaver.scr "%%SystemRoot%%\System32\"
echo                    then select it in Display Settings ^> Screen Saver
echo.
exit /b 0

:cleanup_fail
del /q _embedded_image.tmp _resource.rc _resource.o 2>nul
exit /b 1
