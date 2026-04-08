#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <windowsx.h>
#include <objbase.h>    // IStream, CreateStreamOnHGlobal  (must come before gdiplus)
#include <propidl.h>    // PROPID  (must come before gdiplus on MinGW)
#include <gdiplus.h>
#include <shellapi.h>
#include <algorithm>
#include "resource.h"

using namespace Gdiplus;

// ── globals ──────────────────────────────────────────────────────────────────
static Image*    g_pImage    = nullptr;
static ULONG_PTR g_gdipToken = 0;
static POINT     g_ptMouse   = {-1, -1};
static bool      g_bPreview  = false;

// ── load the RCDATA resource into a GDI+ Image ───────────────────────────────
static Image* LoadImageFromResource()
{
    HRSRC hRes = FindResourceW(nullptr, MAKEINTRESOURCEW(IDR_IMAGE), RT_RCDATA);
    if (!hRes) return nullptr;

    HGLOBAL hLoad = LoadResource(nullptr, hRes);
    if (!hLoad) return nullptr;

    void*  pSrc  = LockResource(hLoad);
    DWORD  nSize = SizeofResource(nullptr, hRes);
    if (!pSrc || !nSize) return nullptr;

    // CreateStreamOnHGlobal needs a GMEM_MOVEABLE block it can own (fDeleteOnRelease=TRUE)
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

    Image* pImg = new Image(pStream);
    pStream->Release();  // stream owns hMem; it frees it on release

    if (pImg->GetLastStatus() != Ok) {
        delete pImg;
        return nullptr;
    }
    return pImg;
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
            // letterbox / pillarbox to maintain aspect ratio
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

// ── window procedure ─────────────────────────────────────────────────────────
LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam)
{
    switch (msg) {
    case WM_CREATE:
        ShowCursor(FALSE);
        return 0;

    case WM_DESTROY:
        ShowCursor(TRUE);
        PostQuitMessage(0);
        return 0;

    case WM_PAINT:
        OnPaint(hwnd);
        return 0;

    case WM_ERASEBKGND:
        return 1;  // handled in WM_PAINT

    case WM_MOUSEMOVE:
        if (!g_bPreview) {
            POINT pt = { GET_X_LPARAM(lParam), GET_Y_LPARAM(lParam) };
            if (g_ptMouse.x < 0) {
                g_ptMouse = pt;  // ignore first event (Windows fires one on startup)
            } else if (abs(pt.x - g_ptMouse.x) > 3 || abs(pt.y - g_ptMouse.y) > 3) {
                DestroyWindow(hwnd);
            }
        }
        return 0;

    case WM_LBUTTONDOWN:
    case WM_RBUTTONDOWN:
    case WM_MBUTTONDOWN:
    case WM_KEYDOWN:
    case WM_SYSKEYDOWN:
        if (!g_bPreview) DestroyWindow(hwnd);
        return 0;

    case WM_ACTIVATEAPP:
        if (!wParam && !g_bPreview) DestroyWindow(hwnd);
        return 0;
    }
    return DefWindowProc(hwnd, msg, wParam, lParam);
}

// ── entry point ──────────────────────────────────────────────────────────────
int WINAPI WinMain(HINSTANCE hInst, HINSTANCE, LPSTR, int)
{
    int     argc = 0;
    LPWSTR* argv = CommandLineToArgvW(GetCommandLineW(), &argc);

    enum { MODE_SAVE, MODE_CONFIG, MODE_PREVIEW } mode = MODE_SAVE;
    HWND hwndParent = nullptr;

    for (int i = 1; i < argc; i++) {
        if (wcslen(argv[i]) < 2) continue;
        WCHAR flag = towlower(argv[i][1]);
        if (flag == L's') {
            mode = MODE_SAVE;
        } else if (flag == L'c') {
            mode = MODE_CONFIG;
        } else if (flag == L'p') {
            mode = MODE_PREVIEW;
            if (i + 1 < argc)
                hwndParent = (HWND)(UINT_PTR)_wcstoui64(argv[++i], nullptr, 10);
        }
    }
    if (argv) LocalFree(argv);

    if (mode == MODE_CONFIG) {
        MessageBoxW(nullptr,
            L"No configuration options are available.\n\n"
            L"The image is embedded directly in the screensaver file.",
            L"Screensaver", MB_OK | MB_ICONINFORMATION);
        return 0;
    }

    GdiplusStartupInput gsi = {};
    if (GdiplusStartup(&g_gdipToken, &gsi, nullptr) != Ok) {
        MessageBoxW(nullptr, L"GDI+ initialisation failed.", L"Screensaver", MB_OK | MB_ICONERROR);
        return 1;
    }

    g_pImage   = LoadImageFromResource();
    g_bPreview = (mode == MODE_PREVIEW);

    WNDCLASSEXW wc   = {};
    wc.cbSize        = sizeof(wc);
    wc.style         = CS_HREDRAW | CS_VREDRAW;
    wc.lpfnWndProc   = WndProc;
    wc.hInstance     = hInst;
    wc.hbrBackground = (HBRUSH)GetStockObject(BLACK_BRUSH);
    wc.lpszClassName = L"ImageScreenSaver";
    RegisterClassExW(&wc);

    HWND hwnd = nullptr;
    if (mode == MODE_PREVIEW && hwndParent) {
        RECT rc = {};
        GetClientRect(hwndParent, &rc);
        hwnd = CreateWindowExW(0, L"ImageScreenSaver", L"",
            WS_CHILD | WS_VISIBLE,
            0, 0, rc.right, rc.bottom,
            hwndParent, nullptr, hInst, nullptr);
    } else {
        // Cover entire virtual desktop for multi-monitor support
        int x = GetSystemMetrics(SM_XVIRTUALSCREEN);
        int y = GetSystemMetrics(SM_YVIRTUALSCREEN);
        int w = GetSystemMetrics(SM_CXVIRTUALSCREEN);
        int h = GetSystemMetrics(SM_CYVIRTUALSCREEN);
        hwnd = CreateWindowExW(WS_EX_TOPMOST, L"ImageScreenSaver", L"",
            WS_POPUP | WS_VISIBLE,
            x, y, w, h,
            nullptr, nullptr, hInst, nullptr);
    }

    if (!hwnd) {
        delete g_pImage;
        GdiplusShutdown(g_gdipToken);
        return 1;
    }

    ShowWindow(hwnd, SW_SHOW);
    UpdateWindow(hwnd);

    MSG msg = {};
    while (GetMessage(&msg, nullptr, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessage(&msg);
    }

    delete g_pImage;
    GdiplusShutdown(g_gdipToken);
    return (int)msg.wParam;
}
