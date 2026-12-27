# Contributing

Thank you for your interest in contributing. This document covers how to set up a local development environment, make changes, and submit a pull request.

## Prerequisites

| Tool | Purpose | Install |
|------|---------|---------|
| MinGW-w64 | Compiles the `.scr` screensaver (g++, windres) | [winlibs.com](https://winlibs.com) or MSYS2 |
| .NET Framework 4.x | Compiles the GUI (csc.exe, ships with Windows 10/11) | Already on your machine |
| Git | Version control | [git-scm.com](https://git-scm.com) |

Verify MinGW-w64 is on your PATH:
```
g++ --version
windres --version
```

## Project structure

```
screensaver-creator/
├── screensaver.cpp          # Win32 + GDI+ screensaver source
├── resource.h               # Resource ID definition (IDR_IMAGE)
├── build.bat                # CLI build script: build.bat <image>
│
├── gui/
│   ├── ScreensaverCreator.cs  # WinForms GUI source (C# 5, .NET Framework 4.x)
│   └── build_gui.bat          # Compiles the GUI → ScreensaverCreator.exe
│
├── .github/
│   └── workflows/
│       └── release.yml      # GitHub Actions: build + publish on version tag
│
├── AGENTS.md                # Instructions for AI agents
├── README.md
├── CONTRIBUTING.md
└── LICENSE
```

## Setting up locally

```
git clone https://github.com/<your-fork>/screensaver-creator.git
cd screensaver-creator
```

**Build the CLI tool** (test with an image):
```
build.bat C:\path\to\photo.jpg
```

**Build the GUI**:
```
cd gui
build_gui.bat
cd ..
copy gui\ScreensaverCreator.exe .
```

## Making changes

### Screensaver logic (`screensaver.cpp`)
- The Win32 entry point is `WinMain` at the bottom
- `LoadImageFromResource()` reads the JPEG/PNG from the embedded `RT_RCDATA` resource
- `OnPaint()` handles double-buffered rendering with GDI+
- Rebuild and test with `build.bat <image>`, then run `screensaver.scr /s`

### GUI (`gui/ScreensaverCreator.cs`)
- Single-file WinForms app targeting .NET Framework 4.x / C# 5
- Avoid C# 6+ features (string interpolation, expression-bodied members, `nameof`, etc.) — `csc.exe` on Windows 10/11 only supports C# 5
- Rebuild with `gui/build_gui.bat`, then run `ScreensaverCreator.exe` from the project root

## Submitting a pull request

1. Fork the repository and create a branch:
   ```
   git checkout -b feature/my-change
   ```
2. Make your changes and test them locally (see above)
3. Commit with a clear message describing what and why
4. Push to your fork and open a pull request against `main`
5. In the PR description, explain the change and attach a screenshot if it touches the GUI

## Releasing a new version (maintainers)

Releases are fully automated. To publish a new release:

```
git tag v1.2.3
git push origin v1.2.3
```

GitHub Actions will:
1. Build `ScreensaverCreator.exe` using `csc.exe`
2. Package `screensaver-creator-v1.2.3.zip` (GUI + source + build script)
3. Create a GitHub Release with both files attached

## Code style

- C++: follow existing style — braces on same line, 4-space indentation
- C#: follow existing style — braces on new line, 4-space indentation
- Keep both files self-contained and dependency-free (no external libraries)
