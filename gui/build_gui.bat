@echo off
setlocal

echo [1/2] Looking for C# compiler...

:: Try dotnet first (needs the SDK; a runtime-only install cannot build)
dotnet --list-sdks 2>nul | findstr "." >nul
if not errorlevel 1 (
    echo Found: dotnet
    goto :use_dotnet
)

:: Fall back to .NET Framework csc.exe (ships with Windows / .NET Framework 4.x)
set CSC=
for %%v in (4.0.30319) do (
    if exist "%SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe" (
        set CSC=%SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe
    )
    if exist "%SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe" (
        if not defined CSC set CSC=%SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe
    )
)

if defined CSC goto :use_csc

echo ERROR: No C# compiler found.
echo   Install the .NET SDK from https://dot.net  OR
echo   ensure .NET Framework 4.x is installed ^(comes with Windows 10/11^).
exit /b 1

:: ── Build with dotnet ─────────────────────────────────────────────────────────
:use_dotnet
echo [2/2] Compiling with dotnet...

:: Create a minimal project on the fly
if not exist "%TEMP%\sscreator_build" mkdir "%TEMP%\sscreator_build"
copy /y ScreensaverCreator.cs "%TEMP%\sscreator_build\" >nul

(
    echo ^<Project Sdk="Microsoft.NET.Sdk"^>
    echo   ^<PropertyGroup^>
    echo     ^<OutputType^>WinExe^</OutputType^>
    echo     ^<TargetFramework^>net48^</TargetFramework^>
    echo     ^<AssemblyName^>ScreensaverCreator^</AssemblyName^>
    echo     ^<Nullable^>disable^</Nullable^>
    echo     ^<UseWindowsForms^>true^</UseWindowsForms^>
    echo     ^<UseWPF^>true^</UseWPF^>
    echo   ^</PropertyGroup^>
    echo ^</Project^>
) > "%TEMP%\sscreator_build\sscreator.csproj"

dotnet build "%TEMP%\sscreator_build\sscreator.csproj" -c Release -o "%~dp0" --nologo
if errorlevel 1 ( echo ERROR: Build failed. & exit /b 1 )
goto :done

:: ── Build with csc.exe ────────────────────────────────────────────────────────
:use_csc
echo Found: %CSC%
echo [2/2] Compiling with csc.exe...

for %%D in ("%CSC%") do set "FW=%%~dpD"
"%CSC%" /nologo /optimize+ /target:winexe /out:ScreensaverCreator.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:"%FW%WPF\PresentationCore.dll" /r:"%FW%WPF\WindowsBase.dll" ScreensaverCreator.cs
if errorlevel 1 ( echo ERROR: Compilation failed. & exit /b 1 )

:done
echo.
echo  SUCCESS: ScreensaverCreator.exe created!
echo  Copy it to the project root folder ^(next to screensaver.cpp^) and run it.
echo.
