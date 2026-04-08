# Sandbox Analysis Findings — Explanation

**File:** `screensaver_static.scr`
**Threat Score:** 49/100 (Suspicious)
**Suspicious Findings:** 8
**Verdict:** All 8 findings are false positives

---

## Finding 1 — PE file has unusual entropy resources

| Field | Value |
|-------|-------|
| Source | Static Parser |
| Relevance | 5/10 |
| MITRE ATT&CK | T1027.002 — Software Packing |

**What the sandbox saw:** The `RT_RCDATA` resource has an entropy of 7.78.

**Why it is a false positive:** The `RT_RCDATA` resource is the embedded `car.jpg` image. JPEG files use DCT compression, which produces byte sequences that are nearly random. An entropy of 7.5–8.0 is normal for any compressed image. The sandbox cannot distinguish a packed malicious payload from a compressed image file — both look identical statistically.

---

## Finding 2 — YARA Signature Match: `INDICATOR_SUSPICIOUS_EXE_Embedded_Gzip_B64Encoded_File`

| Field | Value |
|-------|-------|
| Source | YARA Signature |
| Relevance | 9/10 |
| MITRE ATT&CK | T1027.002 — Software Packing |

**What the sandbox saw:** A YARA rule authored by ditekSHen, designed to detect executables containing base64-encoded gzip streams, matched the binary.

**Why it is a false positive:** JPEG compressed data contains byte frequency distributions and byte sequences that can accidentally satisfy the pattern conditions of this YARA rule. The rule matched our embedded `car.jpg`, not an actual gzip or base64 payload. There is no encoded or obfuscated content in the binary.

---

## Finding 3 — PE file contains unusual section names

| Field | Value |
|-------|-------|
| Source | Static Parser |
| Relevance | 10/10 |
| MITRE ATT&CK | T1027.002 — Software Packing |

**What the sandbox saw:** The binary contains PE sections named `/4`, `/19`, `/31`, `/45`, `/57`, `/70`, `/81`, `/97`, `/113`.

**Why it is a false positive:** These are **MinGW-w64 DWARF debug information sections**. When compiling with `-static` using the GNU toolchain, multiple object files are merged and their debug tables are stored using the `/N` numeric naming convention from the GNU BFD linker. These sections contain only debug metadata — no executable code and no payload. They are a standard and expected feature of any binary statically compiled with MinGW-w64. They can be removed by adding the `-s` (strip) flag at compile time.

---

## Finding 4 — Attempts to execute a file with double extensions

| Field | Value |
|-------|-------|
| Source | Monitored Target |
| Relevance | 7/10 |
| MITRE ATT&CK | T1036.007 — Double File Extension |

**What the sandbox saw:** A process named `screensaver_static.scr.exe` was executed.

**Why it is a false positive:** The sandbox itself renamed the file from `screensaver_static.scr` to `screensaver_static.scr.exe` before detonation, as it appends `.exe` to `.scr` files to execute them in the analysis environment. The double-extension detection then fired on the sandbox's own rename operation. There is nothing in our code that creates or executes double-extension files.

---

## Finding 5 — Imports suspicious APIs

| Field | Value |
|-------|-------|
| Source | Static Parser |
| Relevance | 1/10 |
| MITRE ATT&CK | T1106 — Native API |

**What the sandbox saw:** The binary imports APIs including `IsDebuggerPresent`, `VirtualProtect`, `OpenProcess`, `GetProcAddress`, `Sleep`, and `OutputDebugStringA`.

**Why it is a false positive:** Every one of these imports was pulled in by the **statically linked MinGW C++ runtime**, not by the screensaver code itself. The C++ runtime uses them internally for stack unwinding, structured exception handling, runtime assertions, and process initialisation. None of these functions are called directly anywhere in the screensaver source code. The very low relevance score of 1/10 reflects the sandbox's own low confidence in this finding.

---

## Finding 6 — Found TLS callbacks

| Field | Value |
|-------|-------|
| Source | Static Parser |
| Relevance | 10/10 |
| MITRE ATT&CK | T1055.005 — Thread Local Storage |

**What the sandbox saw:** Three TLS (Thread Local Storage) callbacks were found at addresses `0x14000df50`, `0x14000df30`, and `0x14000011050`.

**Why it is a false positive:** These TLS callbacks are **C++ static initializer and destructor routines** injected by the MinGW C++ runtime. When a binary is statically linked with the C++ runtime, the linker registers constructors and destructors for global-scope objects using the TLS callback mechanism so they run before and after `WinMain`. While malware does abuse TLS callbacks to execute code before the entry point, this is equally true of every standard statically linked C++ binary. The callbacks here belong to the runtime, not to any malicious logic.

---

## Finding 7 — Section contains high entropy

| Field | Value |
|-------|-------|
| Source | Static Parser |
| Relevance | 1/10 |
| MITRE ATT&CK | T1027.009 — Embedded Payloads |

**What the sandbox saw:** The `.rsrc` section has an entropy of 7.78.

**Why it is a false positive:** The `.rsrc` section is where Windows stores embedded resources. Our build process places the `car.jpg` image there as an `RT_RCDATA` resource. This is the same compressed JPEG data described in Finding 1, flagged again at the PE section level. High entropy in `.rsrc` is expected whenever any compressed media file is embedded as a resource. The low relevance score of 1/10 reflects this.

---

## Finding 8 — Calls an API possibly used to take screenshots

| Field | Value |
|-------|-------|
| Source | API Call |
| Relevance | 5/10 |
| MITRE ATT&CK | T1113 — Screen Capture |

**What the sandbox saw:** `CreateCompatibleBitmap` was called with screen-sized dimensions (e.g. `1280×800`).

**Why it is a false positive:** The screensaver uses `CreateCompatibleBitmap` combined with `BitBlt` to implement **double-buffering** — a standard rendering technique that eliminates screen flicker by drawing to an off-screen bitmap first, then blitting the finished frame to the display in one operation. The bitmap dimensions match the screen size because the back-buffer must cover the entire screensaver window. The bitmap is created fresh on every paint cycle, never written to disk, and never transmitted anywhere. This is identical to what any GUI application that avoids flicker would do.

---

## Summary

| # | Finding | Root Cause | Verdict |
|---|---------|-----------|---------|
| 1 | Unusual entropy in RCDATA resource | Embedded JPEG is compressed | False positive |
| 2 | YARA gzip/base64 signature match | JPEG byte patterns match rule | False positive |
| 3 | Unusual PE section names `/N` | MinGW `-static` DWARF debug sections | False positive |
| 4 | Double file extension execution | Sandbox renamed the file itself | False positive |
| 5 | Suspicious API imports | Pulled in by MinGW C++ runtime | False positive |
| 6 | TLS callbacks present | MinGW C++ global constructors/destructors | False positive |
| 7 | High entropy `.rsrc` section | Embedded JPEG in resource section | False positive |
| 8 | `CreateCompatibleBitmap` API call | Double-buffered rendering in `OnPaint` | False positive |

All 8 suspicious findings are false positives. The score of **49/100** is attributable entirely to two characteristics of the binary: a **statically linked MinGW toolchain** (findings 3, 4, 5, 6) and an **embedded compressed JPEG image** (findings 1, 2, 7), plus a standard **double-buffered rendering pattern** (finding 8). None of these indicate malicious behaviour.
