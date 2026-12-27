# AGENTS.md

Instructions for AI agents. The user describes the screensaver they want in plain language; you build it and hand back one `.scr` file. Do the setup and building yourself. Do not make the user run commands or learn the tooling.

## What this project does

Embeds one or more images in a single Windows screensaver (`.scr`). Windows only. Use the command line below; `ScreensaverCreator.exe` is a GUI for people and is awkward to automate.

| The user wants | Give `build.bat` |
|---|---|
| One still picture | One image |
| An animation | One animated `.gif`, on its own |
| A rotating set of pictures | Two or more images, in display order |

Supported: JPG, PNG, BMP, TIFF, GIF, WebP.

Not supported, so say so rather than improvise: video, sound, transitions, text overlays, clocks, a different image per monitor, and animated WebP (only its first frame is shown).

## 1. Set up (once)

Check for the compiler:

```powershell
g++ --version
windres --version
```

If either is missing, tell the user you need to install MinGW-w64, then:

```powershell
winget install --id BrechtSanders.WinLibs.POSIX.UCRT -e
```

Open a new shell afterwards so `PATH` is refreshed. If `winget` is unavailable, use a build from https://winlibs.com and add its `bin` folder to `PATH`.

If you do not have the source yet:

```powershell
git clone https://github.com/HARSH16DAWAR/screensaver_creator.git
```

## 2. Work out the request

You need the image(s). Everything else has a default, so do not ask about it unless the request is unclear:

| Setting | Default |
|---|---|
| Slide order | The order the user gave, otherwise by filename |
| Seconds per slide | 5 |
| Output name | Something descriptive, such as `holiday-photos.scr` |
| Output location | Next to the user's images |

Find out whether the screensaver is for the user's own PC or for **other people's PCs**. It affects the image format (see Tips).

If the user names a folder, list its images and check that the selection makes sense before building.

## 3. Build

Run from the repository root. Quote every path.

```powershell
# One image or GIF
cmd /c '.\build.bat "C:\Pictures\photo.jpg"'

# Slideshow, 10 seconds per slide
$env:SLIDE_SECONDS = '10'
cmd /c '.\build.bat "C:\Pictures\one.jpg" "C:\Pictures\two.png"'
Remove-Item Env:SLIDE_SECONDS
```

`SLIDE_SECONDS` is a whole number from 1 to 3600.

The result is always `screensaver.scr` in the repository root, and each build overwrites it. Copy it to the output location under its final name.

## 4. Check it

1. The build exited with code 0 and printed `SUCCESS`.
2. Read any `WARNING` lines and pass them on.
3. The file size is about 200 KB plus the size of the images. Much more or less means something is wrong.
4. Offer to preview it: `& "C:\path\name.scr" /s`. This covers every monitor until a key press or mouse movement, so **ask before you run it**.

A successful build does not prove that the picture looks right. Do not claim that it does unless you or the user has seen it.

## 5. Hand it over

Tell the user where the file is, its size, and how to install it: right-click the `.scr`, choose **Install** (on Windows 11 it may be under **Show more options**), then set the wait time and click **OK**. Keep the file where it is afterwards, because Windows runs it from that location.

Only install it or change Windows settings yourself if the user asks.

## Tips

**Image choice**
- Match the screen's resolution and shape, for example 1920x1080 for a 16:9 screen. Other shapes get black bars; images are never cropped or stretched.
- Small images are scaled up and look soft. Very large ones only add file size.
- Keep important text and logos away from the edges.

**File size**
- Images are embedded unchanged, so the way to a smaller `.scr` is smaller images. Resize to the screen's resolution first, then compress.
- Use JPEG for photos, and PNG for flat graphics and sharp text.
- WebP is smallest, but see below. Never overwrite the user's originals; work on copies.

**Sending it to other people**
- WebP needs Microsoft's **WebP Image Extensions** on every PC that runs the screensaver. Without it the screen stays **black**. Windows Server, LTSC and locked-down company PCs often lack it. Prefer JPEG or PNG for other people's PCs.
- The `.scr` is unsigned, so SmartScreen, antivirus or email filters may flag it. Do not work around security controls. For a company rollout, have IT sign and deploy it.
- Try it on one target PC before sending it widely.

**Slideshows**
- 5 to 10 seconds suits photos. Use 15 or more for slides with text to read.
- A GIF inside a slideshow shows only its first frame.
- Keep to 100 images or fewer; the build only cleans up temporary files for the first 100.

## Troubleshooting

| Problem | Fix |
|---|---|
| `g++ not found` or `windres not found` | Do step 1, then open a new shell |
| `'build.bat' is not recognized` | Run it from the repository root as `.\build.bat` |
| `File not found` for a file that exists | Quote the path. If the name contains `!` or `%`, build from a renamed copy |
| `No imaging component suitable` | The WebP is damaged or the codec is missing. Install WebP Image Extensions or convert the image to JPEG |
| `Permission denied` writing `screensaver.scr` | The screensaver is still running. Close it and build again |
| Black screen | The image could not be decoded. Check that the extension matches the real format; for WebP, check the codec |
| Closes immediately | The mouse moved. Any movement over 3 pixels exits, by design |

## Rules

- Never commit the user's images or built `.scr` files. This repository is public and the images may be private.
- To make a screensaver, do not edit the source. Everything you need is in the `build.bat` arguments and `SLIDE_SECONDS`.
- To change the project itself, read [CONTRIBUTING.md](CONTRIBUTING.md) first.

## Example

> "Make a screensaver from the pictures in my Goa folder, change every 8 seconds"

1. List the images in the folder and sort them by filename.
2. Build with `SLIDE_SECONDS=8`.
3. Copy the result to `Goa\goa-photos.scr`.
4. Reply: "Your screensaver is ready: `C:\Users\...\Goa\goa-photos.scr` (4.2 MB, 12 photos, 8 seconds each). To install it, right-click it and choose Install. Want me to preview it now? It fills the screen until you move the mouse."
