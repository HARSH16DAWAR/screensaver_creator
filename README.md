# Image Screensaver Creator

Build a portable Windows screensaver (`.scr`) from any JPEG or PNG image. The image is embedded directly into the executable — no external files are needed on the target machine.

## Prerequisites

**MinGW-w64** must be installed and both `g++` and `windres` must be available on your `PATH`.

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

**Verify the installation** by opening a Command Prompt and running:
```
g++ --version
windres --version
```
Both commands should print a version number.

---

## Supported Image Formats

| Format | Extensions |
|--------|-----------|
| JPEG | `.jpg`, `.jpeg` |
| PNG | `.png` |
| BMP | `.bmp` |
| TIFF | `.tiff`, `.tif` |
| GIF | `.gif` |

---

## Usage

Open a Command Prompt in the project directory and run:

```
build.bat <path-to-image>
```

**Examples:**
```
build.bat C:\Pictures\wallpaper.jpg
build.bat C:\Photos\car.png
build.bat photo.jpg
```

This produces `screensaver.scr` in the project directory.

---

## Testing the Screensaver

| Command | Effect |
|---------|--------|
| `screensaver.scr /s` | Run fullscreen (press any key or move the mouse to exit) |
| `screensaver.scr /c` | Open the configuration dialog |
| `screensaver.scr /p` | Preview mode |

---

## Installing the Screensaver

**Option A — System-wide install**
```
copy screensaver.scr %SystemRoot%\System32\
```
Then go to **Settings → Personalization → Lock screen → Screen saver settings** and select it from the dropdown.

**Option B — Per-user install**
Right-click `screensaver.scr` and select **Install**.

---

## How It Works

1. `build.bat` copies your image to a temporary file.
2. `windres` compiles a resource script that embeds the image as `RT_RCDATA` inside the PE file.
3. `g++` compiles the Win32 C++ source and links it with the resource object.
4. The result is a fully self-contained `.scr` file with the image baked in.

At runtime the screensaver:
- Reads the embedded image from its own resource section using `FindResource` / `LoadResource`
- Decodes it via **GDI+** (supports JPEG, PNG, and other formats natively)
- Renders it letterboxed / pillarboxed on a black background using double-buffered GDI
- Covers the entire virtual desktop (all monitors)
- Exits immediately on any key press, mouse click, or mouse movement greater than 3 px

---

## Build Flags

The binary is compiled with full static linking (`-static -static-libgcc -static-libstdc++`), so it has **no dependency on MinGW runtime DLLs**. The only DLLs required at runtime are standard Windows system libraries present on every modern Windows installation:

- `kernel32.dll`
- `user32.dll`
- `gdi32.dll`
- `gdiplus.dll`
- `ole32.dll`
- `shell32.dll`

---

## Sandbox / Antivirus Notes

See [sandbox_findings.md](sandbox_findings.md) for a detailed explanation of why some scanners may flag this binary as suspicious and why all findings are false positives.

---

## License

This software is provided **as is**, without warranty of any kind. See [LICENSE](LICENSE) for full terms.
