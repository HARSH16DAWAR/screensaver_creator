#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <windowsx.h>
#include <objbase.h>
#include <propidl.h>
#include <gdiplus.h>
#include <shellapi.h>
#include <wincodec.h>
#include <algorithm>
#include <vector>
#include "resource.h"

using namespace Gdiplus;

// ── timer IDs ─────────────────────────────────────────────────────────────────
#define TIMER_ANIM  1   // GIF frame advance
#define TIMER_SLIDE 2   // slideshow slide advance

// ── globals ───────────────────────────────────────────────────────────────────
static std::vector<Image*> g_images;       // all loaded images (1 for static/GIF, N for slideshow)
static Image*              g_pImage    = nullptr; // currently displayed image
static ULONG_PTR           g_gdipToken = 0;
static POINT               g_ptMouse   = {-1, -1}; // screen coords
static bool                g_bPreview  = false;
static std::vector<HWND>   g_windows;     // one per monitor (or one for preview)
static bool                g_bDestroying = false; // guard against recursive destroy

// GIF animation
static int              g_frameCount  = 1;
static int              g_frameIndex  = 0;
static std::vector<UINT> g_frameDelays; // per-frame delay in ms

// slideshow
static int  g_slideIndex      = 0;
#ifndef SLIDE_DURATION_MS
#define SLIDE_DURATION_MS 5000u
#endif
static UINT g_slideDurationMs = SLIDE_DURATION_MS;

// ── decode WebP through WIC (GDI+ has no WebP decoder) ───────────────────────
static bool IsWebP(const void* data, DWORD size)
{
    const char* p = (const char*)data;
    return size >= 12 && !memcmp(p, "RIFF", 4) && !memcmp(p + 8, "WEBP", 4);
}

static Image* DecodeWithWic(IStream* pStream)
{
    IWICImagingFactory*    factory   = nullptr;
    IWICBitmapDecoder*     decoder   = nullptr;
    IWICBitmapFrameDecode* frame     = nullptr;
    IWICFormatConverter*   converter = nullptr;
    Bitmap*                result    = nullptr;
    UINT w = 0, h = 0;

    if (SUCCEEDED(CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER,
                                   IID_IWICImagingFactory, (void**)&factory)) &&
        SUCCEEDED(factory->CreateDecoderFromStream(pStream, nullptr,
                                   WICDecodeMetadataCacheOnDemand, &decoder)) &&
        SUCCEEDED(decoder->GetFrame(0, &frame)) &&
        SUCCEEDED(factory->CreateFormatConverter(&converter)) &&
        SUCCEEDED(converter->Initialize(frame, GUID_WICPixelFormat32bppPBGRA,
                                   WICBitmapDitherTypeNone, nullptr, 0.0,
                                   WICBitmapPaletteTypeCustom)) &&
        SUCCEEDED(converter->GetSize(&w, &h)) && w && h)
    {
        result = new Bitmap(w, h, PixelFormat32bppPARGB);
        Rect rc(0, 0, w, h);
        BitmapData bits;
        bool ok = result->LockBits(&rc, ImageLockModeWrite, PixelFormat32bppPARGB, &bits) == Ok;
        if (ok) {
            ok = SUCCEEDED(converter->CopyPixels(nullptr, bits.Stride,
                                                 bits.Stride * h, (BYTE*)bits.Scan0));
            result->UnlockBits(&bits);
        }
        if (!ok) { delete result; result = nullptr; }
    }

    if (converter) converter->Release();
    if (frame)     frame->Release();
    if (decoder)   decoder->Release();
    if (factory)   factory->Release();
    return result;
}

// ── load one image from a numbered RCDATA resource ───────────────────────────
static Image* LoadImageFromResourceId(int id)
{
    HRSRC hRes = FindResourceW(nullptr, MAKEINTRESOURCEW(id), RT_RCDATA);
    if (!hRes) return nullptr;

    HGLOBAL hLoad = LoadResource(nullptr, hRes);
    if (!hLoad) return nullptr;

    void*  pSrc  = LockResource(hLoad);
    DWORD  nSize = SizeofResource(nullptr, hRes);
    if (!pSrc || !nSize) return nullptr;

    HGLOBAL hMem = GlobalAlloc(GMEM_MOVEABLE, nSize);
    if (!hMem) return nullptr;

    void* pDst = GlobalLock(hMem);
    if (!pDst) { GlobalFree(hMem); return nullptr; }
    memcpy(pDst, pSrc, nSize);
    GlobalUnlock(hMem);

    IStream* pStream = nullptr;
    if (FAILED(CreateStreamOnHGlobal(hMem, TRUE, &pStream))) {
        GlobalFree(hMem);
        return nullptr;
    }

    if (IsWebP(pSrc, nSize)) {
        Image* webp = DecodeWithWic(pStream);
        pStream->Release();
        return webp;
    }

    Image* pImg = new Image(pStream);
    pStream->Release();

    if (pImg->GetLastStatus() != Ok) { delete pImg; return nullptr; }
    return pImg;
}

// ── load all embedded images (IDs 101, 102, ... until FindResource fails) ────
static void LoadAllImages()
{
    for (int id = IDR_IMAGE_1; ; id++) {
        if (!FindResourceW(nullptr, MAKEINTRESOURCEW(id), RT_RCDATA)) break;
        Image* img = LoadImageFromResourceId(id);
        if (img) g_images.push_back(img);
    }
    if (!g_images.empty()) g_pImage = g_images[0];
}

// ── detect GIF frames and populate g_frameDelays ─────────────────────────────
static void DetectGifFrames()
{
    if (!g_pImage) return;

    GUID dim = FrameDimensionTime;
    g_frameCount = (int)g_pImage->GetFrameCount(&dim);
    if (g_frameCount <= 1) { g_frameCount = 1; return; }

    UINT sz = g_pImage->GetPropertyItemSize(PropertyTagFrameDelay);
    if (!sz) { g_frameCount = 1; return; }

    PropertyItem* pi = (PropertyItem*)malloc(sz);
    if (!pi) { g_frameCount = 1; return; }

    if (g_pImage->GetPropertyItem(PropertyTagFrameDelay, sz, pi) == Ok) {
        LONG* delays = (LONG*)pi->value;
        int count = (int)(pi->length / sizeof(LONG));
        for (int i = 0; i < count; i++) {
            UINT ms = (UINT)(delays[i]) * 10; // unit is 10 ms
            g_frameDelays.push_back(ms < 20 ? 100 : ms); // clamp zero-delay frames
        }
    }
    free(pi);

    if ((int)g_frameDelays.size() < g_frameCount) {
        // fill missing entries with 100 ms
        g_frameDelays.resize(g_frameCount, 100);
    }
}

// ── invalidate all monitor windows ───────────────────────────────────────────
static void InvalidateAll()
{
    for (HWND w : g_windows)
        if (IsWindow(w)) InvalidateRect(w, nullptr, FALSE);
}

// ── close all monitor windows ────────────────────────────────────────────────
static void DestroyAll()
{
    if (g_bDestroying) return;
    g_bDestroying = true;
    for (HWND w : g_windows)
        if (IsWindow(w)) DestroyWindow(w);
}

// ── paint with double-buffering ───────────────────────────────────────────────
static void OnPaint(HWND hwnd)
{
    PAINTSTRUCT ps;
    HDC hdc = BeginPaint(hwnd, &ps);

    RECT rc;
    GetClientRect(hwnd, &rc);
    int W = rc.right, H = rc.bottom;

    HDC     memDC  = CreateCompatibleDC(hdc);
    HBITMAP memBmp = CreateCompatibleBitmap(hdc, W, H);
    HBITMAP oldBmp = (HBITMAP)SelectObject(memDC, memBmp);

    HBRUSH black = (HBRUSH)GetStockObject(BLACK_BRUSH);
    FillRect(memDC, &rc, black);

    if (g_pImage) {
        Graphics gfx(memDC);
        gfx.SetInterpolationMode(InterpolationModeHighQualityBicubic);
        gfx.SetSmoothingMode(SmoothingModeHighQuality);
        gfx.SetCompositingQuality(CompositingQualityHighQuality);

        UINT imgW = g_pImage->GetWidth();
        UINT imgH = g_pImage->GetHeight();

        if (imgW > 0 && imgH > 0) {
            double scaleX = (double)W / imgW;
            double scaleY = (double)H / imgH;
            double scale  = (std::min)(scaleX, scaleY);
            int dW = (int)(imgW * scale);
            int dH = (int)(imgH * scale);
            int dX = (W - dW) / 2;
            int dY = (H - dH) / 2;
            gfx.DrawImage(g_pImage, dX, dY, dW, dH);
        }
    }

    BitBlt(hdc, 0, 0, W, H, memDC, 0, 0, SRCCOPY);
    SelectObject(memDC, oldBmp);
    DeleteObject(memBmp);
    DeleteDC(memDC);

    EndPaint(hwnd, &ps);
}

// ── window procedure ──────────────────────────────────────────────────────────
LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam)
{
    switch (msg) {
    case WM_CREATE:
        ShowCursor(FALSE);
        return 0;

    case WM_DESTROY:
        ShowCursor(TRUE);
        DestroyAll();           // close sibling windows on other monitors
        PostQuitMessage(0);
        return 0;

    case WM_PAINT:
        OnPaint(hwnd);
        return 0;

    case WM_ERASEBKGND:
        return 1;

    case WM_TIMER:
        if (!g_bPreview) {
            if (wParam == TIMER_ANIM && g_frameCount > 1) {
                // advance GIF frame
                g_frameIndex = (g_frameIndex + 1) % g_frameCount;
                GUID dim = FrameDimensionTime;
                g_pImage->SelectActiveFrame(&dim, g_frameIndex);
                InvalidateAll();
                // reset timer for next frame's delay
                KillTimer(hwnd, TIMER_ANIM);
                SetTimer(hwnd, TIMER_ANIM, g_frameDelays[g_frameIndex], nullptr);
            } else if (wParam == TIMER_SLIDE && g_images.size() > 1) {
                // advance slideshow
                g_slideIndex = (g_slideIndex + 1) % (int)g_images.size();
                g_pImage = g_images[g_slideIndex];
                InvalidateAll();
            }
        }
        return 0;

    case WM_MOUSEMOVE:
        if (!g_bPreview) {
            // convert to screen coords so cross-monitor movement is comparable
            POINT pt = { GET_X_LPARAM(lParam), GET_Y_LPARAM(lParam) };
            ClientToScreen(hwnd, &pt);
            if (g_ptMouse.x < 0) {
                g_ptMouse = pt;
            } else if (abs(pt.x - g_ptMouse.x) > 3 || abs(pt.y - g_ptMouse.y) > 3) {
                DestroyAll();
            }
        }
        return 0;

    case WM_LBUTTONDOWN:
    case WM_RBUTTONDOWN:
    case WM_MBUTTONDOWN:
    case WM_KEYDOWN:
    case WM_SYSKEYDOWN:
        if (!g_bPreview) DestroyAll();
        return 0;

    case WM_ACTIVATEAPP:
        if (!wParam && !g_bPreview) DestroyAll();
        return 0;
    }
    return DefWindowProc(hwnd, msg, wParam, lParam);
}

// ── EnumDisplayMonitors callback — creates one window per monitor ─────────────
struct MonitorCreateData { HINSTANCE hInst; };

static BOOL CALLBACK MonitorEnumProc(HMONITOR, HDC, LPRECT lprc, LPARAM lParam)
{
    auto* data = reinterpret_cast<MonitorCreateData*>(lParam);
    HWND w = CreateWindowExW(WS_EX_TOPMOST, L"ImageScreenSaver", L"",
        WS_POPUP | WS_VISIBLE,
        lprc->left, lprc->top,
        lprc->right  - lprc->left,
        lprc->bottom - lprc->top,
        nullptr, nullptr, data->hInst, nullptr);
    if (w) g_windows.push_back(w);
    return TRUE; // continue enumeration
}

// ── entry point ───────────────────────────────────────────────────────────────
int WINAPI WinMain(HINSTANCE hInst, HINSTANCE, LPSTR, int)
{
    // ── parse command line ────────────────────────────────────────────────────
    int     argc = 0;
    LPWSTR* argv = CommandLineToArgvW(GetCommandLineW(), &argc);

    enum { MODE_SAVE, MODE_CONFIG, MODE_PREVIEW } mode = MODE_SAVE;
    HWND hwndParent = nullptr;

    for (int i = 1; i < argc; i++) {
        if (wcslen(argv[i]) < 2) continue;
        WCHAR flag = towlower(argv[i][1]);
        if      (flag == L's') { mode = MODE_SAVE; }
        else if (flag == L'c') { mode = MODE_CONFIG; }
        else if (flag == L'p') {
            mode = MODE_PREVIEW;
            if (i + 1 < argc)
                hwndParent = (HWND)(UINT_PTR)_wcstoui64(argv[++i], nullptr, 10);
        }
    }
    if (argv) LocalFree(argv);

    if (mode == MODE_CONFIG) {
        MessageBoxW(nullptr,
            L"No configuration options available.\n\n"
            L"The image is embedded directly in the screensaver file.",
            L"Screensaver", MB_OK | MB_ICONINFORMATION);
        return 0;
    }

    // ── initialise GDI+ ───────────────────────────────────────────────────────
    GdiplusStartupInput gsi = {};
    if (GdiplusStartup(&g_gdipToken, &gsi, nullptr) != Ok) {
        MessageBoxW(nullptr, L"GDI+ initialisation failed.", L"Screensaver", MB_OK | MB_ICONERROR);
        return 1;
    }

    // ── load all embedded images ──────────────────────────────────────────────
    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED); // for WIC (WebP)
    LoadAllImages();

    // ── determine animation mode ──────────────────────────────────────────────
    bool isSlideshow = g_images.size() > 1;
    bool isGif       = false;
    if (!isSlideshow && g_pImage) {
        DetectGifFrames();
        isGif = g_frameCount > 1;
    }

    g_bPreview = (mode == MODE_PREVIEW);

    // ── register window class ─────────────────────────────────────────────────
    WNDCLASSEXW wc   = {};
    wc.cbSize        = sizeof(wc);
    wc.style         = CS_HREDRAW | CS_VREDRAW;
    wc.lpfnWndProc   = WndProc;
    wc.hInstance     = hInst;
    wc.hbrBackground = (HBRUSH)GetStockObject(BLACK_BRUSH);
    wc.lpszClassName = L"ImageScreenSaver";
    RegisterClassExW(&wc);

    // ── create window(s) ──────────────────────────────────────────────────────
    if (mode == MODE_PREVIEW && hwndParent) {
        // single child window inside the preview host
        RECT rc = {};
        GetClientRect(hwndParent, &rc);
        HWND w = CreateWindowExW(0, L"ImageScreenSaver", L"",
            WS_CHILD | WS_VISIBLE,
            0, 0, rc.right, rc.bottom,
            hwndParent, nullptr, hInst, nullptr);
        if (w) g_windows.push_back(w);
    } else {
        // one window per physical monitor
        MonitorCreateData mcd = { hInst };
        EnumDisplayMonitors(nullptr, nullptr, MonitorEnumProc, (LPARAM)&mcd);
    }

    if (g_windows.empty()) {
        for (Image* img : g_images) delete img;
        GdiplusShutdown(g_gdipToken);
        return 1;
    }

    // show + paint all windows
    for (HWND w : g_windows) { ShowWindow(w, SW_SHOW); UpdateWindow(w); }

    // ── start animation timers ────────────────────────────────────────────────
    // Timers are set on g_windows[0]; WM_TIMER fires for that window only,
    // which then calls InvalidateAll() to repaint every monitor.
    if (!g_bPreview) {
        if (isGif) {
            SetTimer(g_windows[0], TIMER_ANIM, g_frameDelays[0], nullptr);
        } else if (isSlideshow) {
            SetTimer(g_windows[0], TIMER_SLIDE, g_slideDurationMs, nullptr);
        }
    }

    // ── message loop ──────────────────────────────────────────────────────────
    MSG msg = {};
    while (GetMessage(&msg, nullptr, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessage(&msg);
    }

    // ── cleanup ───────────────────────────────────────────────────────────────
    for (Image* img : g_images) delete img;
    GdiplusShutdown(g_gdipToken);
    return (int)msg.wParam;
}
