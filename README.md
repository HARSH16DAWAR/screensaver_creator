# Screensaver Creator

[![Latest Release](https://img.shields.io/github/v/release/HARSH16DAWAR/screensaver-creator?label=download&style=flat-square)](https://github.com/HARSH16DAWAR/screensaver-creator/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue?style=flat-square)](LICENSE)

Build a portable Windows screensaver (`.scr`) from any JPEG, PNG or WebP image. The image is embedded directly into the executable — no external files are needed on the target machine.

---

## Download

> **Just want to create a screensaver?**
> Head to the [Releases](https://github.com/HARSH16DAWAR/screensaver-creator/releases/latest) page and download:
>
> | File | What it is |
> |------|-----------|
> | `ScreensaverCreator.exe` | GUI wizard — the easiest way to build a screensaver |
> | `screensaver-creator-vX.X.X.zip` | Full package: GUI + source files + CLI build script |
>
> Place `ScreensaverCreator.exe` in the same folder as `screensaver.cpp`, `resource.h`, and `build.bat`, then run it.

---

## Prerequisites

**MinGW-w64** must be installed and both `g++` and `windres` must be available on your `PATH`.
The GUI and build script both rely on these tools to compile the screensaver.

### Installing MinGW-w64

**Option A — MSYS2 (recommended)**
1. Download and install MSYS2 from https://www.msys2.org
2. Open the MSYS2 terminal and run:
   ```
   pacman -S mingw-w64-x86_64-gcc
   ```
3. Add `C:\msys64\mingw64\bin` to your system `PATH`.

**Option B — WinLibs standalone**
1. Download a MinGW-w64 build from https://winlibs.com
2. Extract it and add the `bin` folder to your system `PATH`.

**Verify** by opening a Command Prompt and running:
```
g++ --version
windres --version
```

---

## Usage

### Option A — GUI (recommended)

1. Download and run `ScreensaverCreator.exe`
2. **Step 1:** Click **Browse** and select your image — a preview appears immediately
3. **Step 2:** Choose an output folder and filename
4. Click **Build Screensaver** and watch the live build log
5. Click **Open Output Folder** when done

### Option B — Command line

```
build.bat <path-to-image>
```

**Examples:**
```
build.bat C:\Pictures\wallpaper.jpg
build.bat photo.png
build.bat photo.webp
```

For a slideshow, pass several images. Set `SLIDE_SECONDS` to change the time per slide (default 5):
```
set SLIDE_SECONDS=10
build.bat one.jpg two.png three.webp
```

This produces `screensaver.scr` in the project directory.

### Option C — Ask an AI agent

Open this folder in a coding agent and describe what you want, for example: *"Make a screensaver from the pictures in my Goa folder, change every 8 seconds."* [AGENTS.md](AGENTS.md) tells the agent how to do the rest.

---

## Supported Image Formats

| Format | Extensions |
|--------|-----------|
| JPEG | `.jpg`, `.jpeg` |
| PNG | `.png` |
| BMP | `.bmp` |
| TIFF | `.tiff`, `.tif` |
| GIF | `.gif` |
| WebP | `.webp` (still images; animated files use the first frame only) |

WebP files are embedded unchanged, so they keep the `.scr` small. They are decoded with the Windows WebP codec (**WebP Image Extensions** in the Microsoft Store, preinstalled on most Windows 10/11 PCs). Both the PC that builds the screensaver and the PCs that run it need the codec; without it the screen stays black. Use JPEG if you must support PCs without it.

---

## Testing the Screensaver

| Command | Effect |
|---------|--------|
| `screensaver.scr /s` | Run fullscreen — press any key or move the mouse to exit |
| `screensaver.scr /c` | Open the configuration dialog |
| `screensaver.scr /p` | Preview mode |

---

## Installing the Screensaver

**Option A — System-wide**
```
copy screensaver.scr %SystemRoot%\System32\
```
Then go to **Settings → Personalization → Lock screen → Screen saver settings** and select it from the dropdown.

**Option B — Per-user**
Right-click `screensaver.scr` and select **Install**.

---

## How It Works

1. The build script copies your image to a temporary file.
2. `windres` compiles a resource script that embeds the image as `RT_RCDATA` inside the PE file.
3. `g++` compiles the Win32/GDI+ C++ source and links everything together with full static linking.
4. The result is a self-contained `.scr` — one file, no runtime dependencies.

At runtime the screensaver:
- Reads the embedded image from its own PE resource section via `FindResource` / `LoadResource`
- Decodes it with **GDI+** (JPEG, PNG, and more) or **WIC** (WebP)
- Renders it letterboxed on a black background using double-buffered GDI
- Covers the entire virtual desktop (all monitors)
- Exits on any key press, mouse click, or mouse movement > 3 px

---

## Build Flags

Compiled with `-static -static-libgcc -static-libstdc++` — no MinGW runtime DLLs needed.
Only standard Windows system DLLs are required (`kernel32`, `user32`, `gdi32`, `gdiplus`, `ole32`, `shell32`).

---

## Project Structure

```
screensaver-creator/
├── screensaver.cpp          # Win32 + GDI+ screensaver source
├── resource.h               # Resource ID definition
├── build.bat                # CLI build script
├── AGENTS.md                # Instructions for AI agents
├── gui/
│   ├── ScreensaverCreator.cs  # WinForms GUI source
│   └── build_gui.bat          # Compiles the GUI exe
└── .github/workflows/
    └── release.yml          # Auto-builds and publishes releases on version tags
```

---

## Antivirus / Sandbox Notes

Some scanners flag statically linked MinGW binaries with embedded compressed images as suspicious.
All findings are false positives.

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for how to set up a dev environment, make changes, and submit a pull request.

---

## License

This software is provided **as is**, without warranty of any kind. See [LICENSE](LICENSE) for full terms.
