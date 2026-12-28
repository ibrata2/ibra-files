// IBRA FILES — زر اللصق بقائمة الزر اليمين (IExplorerCommand)
// برمجة وتطوير ابراهيم الخزرجي — IBRAPROGRAM
#define _WIN32_WINNT 0x0A00
#define NTDDI_VERSION 0x0A00000C
#include <windows.h>
#include <shobjidl_core.h>
#include <shlwapi.h>
#include <shellapi.h>
#include <shlobj.h>
#include <shldisp.h>
#include <exdisp.h>
#include <servprov.h>
#include <wrl/module.h>
#include <wrl/implements.h>
#include <string>
#pragma comment(lib, "shlwapi.lib")
#pragma comment(lib, "shell32.lib")
#pragma comment(lib, "advapi32.lib")
#pragma comment(lib, "ole32.lib")
#pragma comment(lib, "user32.lib")
#pragma comment(lib, "oleaut32.lib")
#pragma comment(lib, "runtimeobject.lib")
using namespace Microsoft::WRL;
static HMODULE g_mod;

static std::wstring ExePath() { // shell-3\IbraFilesShell.dll  →  IBRA FILES.exe
  wchar_t b[2048]; DWORD n = GetModuleFileNameW(g_mod, b, 2048); std::wstring s(b, n);
  for (int i = 0; i < 2; i++) { size_t p = s.find_last_of(L'\\'); if (p == std::wstring::npos) return L""; s.resize(p); }
  return s + L"\\IBRA FILES.exe";
}
static bool Arabic() { wchar_t v[8] = L""; DWORD c = sizeof(v); RegGetValueW(HKEY_CURRENT_USER, L"Software\\IbraFiles", L"Lang", RRF_RT_REG_SZ, nullptr, v, &c); return _wcsicmp(v, L"en") != 0; }
static std::wstring PathOf(IShellItem* it) {
  PWSTR p = nullptr; std::wstring r; SFGAOF a = 0; if (!it || FAILED(it->GetAttributes(SFGAO_FOLDER | SFGAO_FILESYSTEM | SFGAO_STREAM, &a)) && !a) return r;
  if (!(a & SFGAO_FOLDER) || !(a & SFGAO_FILESYSTEM) || (a & SFGAO_STREAM)) return r; // STREAM: ملف ZIP يبين كفولدر
  if (SUCCEEDED(it->GetDisplayName(SIGDN_FILESYSPATH, &p)) && p) { r = p; CoTaskMemFree(p); } return r;
}
static std::wstring FromItems(IShellItemArray* a) { DWORD n = 0; ComPtr<IShellItem> it; if (!a || FAILED(a->GetCount(&n)) || n != 1 || FAILED(a->GetItemAt(0, &it))) return L""; return PathOf(it.Get()); }
static std::wstring FromSite(IUnknown* site) { // المكان المفتوح بالمستكشف
  ComPtr<IServiceProvider> sp; ComPtr<IFolderView> fv; ComPtr<IShellItem> it; if (!site || FAILED(site->QueryInterface(IID_PPV_ARGS(&sp)))) return L"";
  if (FAILED(sp->QueryService(SID_SFolderView, IID_PPV_ARGS(&fv)))) { ComPtr<IShellBrowser> br; ComPtr<IShellView> sv; if (FAILED(sp->QueryService(SID_STopLevelBrowser, IID_PPV_ARGS(&br))) || FAILED(br->QueryActiveShellView(&sv)) || FAILED(sv.As(&fv))) return L""; }
  return FAILED(fv->GetFolder(IID_PPV_ARGS(&it))) ? L"" : PathOf(it.Get());
}
static HRESULT Run(const std::wstring& args);
static HRESULT Launch(const std::wstring& dir) {
  std::wstring d = dir; if (!d.empty() && d.back() == L'\\') d += L'\\'; return Run(L"--paste \"" + d + L"\"");
}
static HRESULT Run(const std::wstring& args) {
  std::wstring exe = ExePath(), cwd = exe.substr(0, exe.find_last_of(L'\\'));
  // التشغيل عن طريق المستكشف نفسه: إذا شغلناه من هنا ياخذ هوية الحزمة
  ComPtr<IShellWindows> w; ComPtr<IDispatch> dp; long hwnd = 0; VARIANT e = {}; VARIANT loc = {}; loc.vt = VT_I4; loc.lVal = CSIDL_DESKTOP;
  ComPtr<IServiceProvider> sp; ComPtr<IShellBrowser> br; ComPtr<IShellView> vw; ComPtr<IDispatch> bg; ComPtr<IShellFolderViewDual> fv; ComPtr<IDispatch> ap; ComPtr<IShellDispatch2> sh; HRESULT hr;
  if (SUCCEEDED(hr = CoCreateInstance(CLSID_ShellWindows, nullptr, CLSCTX_LOCAL_SERVER, IID_PPV_ARGS(&w))) && SUCCEEDED(hr = w->FindWindowSW(&loc, &e, SWC_DESKTOP, &hwnd, SWFO_NEEDDISPATCH, &dp)) && dp && SUCCEEDED(hr = dp.As(&sp)) && SUCCEEDED(hr = sp->QueryService(SID_STopLevelBrowser, IID_PPV_ARGS(&br))) && SUCCEEDED(hr = br->QueryActiveShellView(&vw))
    && SUCCEEDED(hr = vw->GetItemObject(SVGIO_BACKGROUND, IID_PPV_ARGS(&bg))) && SUCCEEDED(hr = bg.As(&fv)) && SUCCEEDED(hr = fv->get_Application(&ap)) && SUCCEEDED(hr = ap.As(&sh))) {
    AllowSetForegroundWindow(ASFW_ANY); BSTR f = SysAllocString(exe.c_str()); VARIANT va, vd, vo = {}, vs = {}; va.vt = VT_BSTR; va.bstrVal = SysAllocString(args.c_str()); vd.vt = VT_BSTR; vd.bstrVal = SysAllocString(cwd.c_str()); vs.vt = VT_I4; vs.lVal = SW_SHOWNORMAL;
    hr = sh->ShellExecuteW(f, va, vd, vo, vs); SysFreeString(f); VariantClear(&va); VariantClear(&vd); if (hr == S_OK) return S_OK;
  }
  return FAILED(hr) ? hr : E_FAIL;
}

class Paste : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IExplorerCommand, IObjectWithSite> {
  ComPtr<IUnknown> _site; bool _into;
  std::wstring Target(IShellItemArray* a) { std::wstring p = FromItems(a); if (p.empty() && !_into) p = FromSite(_site.Get()); return p; }
public:
  Paste(bool into) : _into(into) {}
  IFACEMETHODIMP SetSite(IUnknown* s) override { _site = s; return S_OK; }
  IFACEMETHODIMP GetSite(REFIID i, void** o) override { *o = nullptr; return _site ? _site->QueryInterface(i, o) : E_FAIL; }
  IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* o) override { return SHStrDupW(_into ? (Arabic() ? L"لصق داخل هذا الفولدر" : L"Paste into this folder") : (Arabic() ? L"لصق بواسطة IBRA FILES" : L"Paste with IBRA FILES"), o); }
  IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* o) override { return SHStrDupW((ExePath() + L",0").c_str(), o); }
  IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* o) override { *o = nullptr; return E_NOTIMPL; }
  IFACEMETHODIMP GetCanonicalName(GUID* g) override { *g = GUID_NULL; return S_OK; }
  IFACEMETHODIMP GetState(IShellItemArray* a, BOOL, EXPCMDSTATE* s) override { *s = Target(a).empty() ? ECS_HIDDEN : ECS_ENABLED; return S_OK; } // يبقى ظاهر دائماً
  IFACEMETHODIMP Invoke(IShellItemArray* a, IBindCtx*) override { std::wstring p = Target(a); return p.empty() ? E_FAIL : Launch(p); }
  IFACEMETHODIMP GetFlags(EXPCMDFLAGS* f) override { *f = ECF_DEFAULT; return S_OK; }
  IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override { *e = nullptr; return E_NOTIMPL; }
};
// ───── حذف الملفات المستعصية: ملف أو فولدر أو أكثر من واحد ─────
static std::wstring FsPath(IShellItem* it, bool* folder) {
  PWSTR p = nullptr; std::wstring r; SFGAOF a = 0; if (!it) return r; it->GetAttributes(SFGAO_FOLDER | SFGAO_FILESYSTEM | SFGAO_STREAM, &a);
  if (!(a & SFGAO_FILESYSTEM)) return r; if (folder) *folder = (a & SFGAO_FOLDER) && !(a & SFGAO_STREAM);
  if (SUCCEEDED(it->GetDisplayName(SIGDN_FILESYSPATH, &p)) && p) { r = p; CoTaskMemFree(p); }
  if (r.size() <= 3) r.clear(); // جذر القسم ما ينحذف
  return r;
}
static bool Paths(IShellItemArray* a, std::wstring* out, int* n, bool* folder) {
  DWORD c = 0; if (!a || FAILED(a->GetCount(&c)) || c == 0) return false; if (n) *n = (int)c;
  for (DWORD i = 0; i < c; i++) { ComPtr<IShellItem> it; if (FAILED(a->GetItemAt(i, &it))) return false; bool f = false; std::wstring p = FsPath(it.Get(), &f); if (p.empty()) return false; if (folder && i == 0) *folder = f; if (out) { *out += p; *out += L"\r\n"; } if (!out && i >= 64) break; }
  return true;
}
class __declspec(uuid("3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B903")) DeleteCmd : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IExplorerCommand, IObjectWithSite> {
  ComPtr<IUnknown> _site;
public:
  IFACEMETHODIMP SetSite(IUnknown* s) override { _site = s; return S_OK; }
  IFACEMETHODIMP GetSite(REFIID i, void** o) override { *o = nullptr; return _site ? _site->QueryInterface(i, o) : E_FAIL; }
  IFACEMETHODIMP GetTitle(IShellItemArray* a, LPWSTR* o) override {
    int n = 0; bool f = false; Paths(a, nullptr, &n, &f); bool ar = Arabic();
    const wchar_t* t = n == 1 ? (f ? (ar ? L"حذف الفولدر بواسطة IBRA FILES" : L"Delete folder with IBRA FILES") : (ar ? L"حذف الملف بواسطة IBRA FILES" : L"Delete file with IBRA FILES")) : (ar ? L"حذف بواسطة IBRA FILES" : L"Delete with IBRA FILES");
    return SHStrDupW(t, o);
  }
  IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* o) override { return SHStrDupW((ExePath() + L",0").c_str(), o); }
  IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* o) override { *o = nullptr; return E_NOTIMPL; }
  IFACEMETHODIMP GetCanonicalName(GUID* g) override { *g = GUID_NULL; return S_OK; }
  IFACEMETHODIMP GetState(IShellItemArray* a, BOOL, EXPCMDSTATE* s) override { *s = Paths(a, nullptr, nullptr, nullptr) ? ECS_ENABLED : ECS_HIDDEN; return S_OK; }
  IFACEMETHODIMP Invoke(IShellItemArray* a, IBindCtx*) override {
    std::wstring all; if (!Paths(a, &all, nullptr, nullptr)) return E_FAIL;
    wchar_t tmp[MAX_PATH + 1]; GUID g; wchar_t gs[64]; if (!GetTempPathW(MAX_PATH, tmp) || FAILED(CoCreateGuid(&g))) return E_FAIL; StringFromGUID2(g, gs, 64);
    std::wstring f = std::wstring(tmp) + L"ibf-del-" + std::wstring(gs + 1, gs + 37) + L".txt";
    HANDLE h = CreateFileW(f.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_NEW, FILE_ATTRIBUTE_TEMPORARY, nullptr); if (h == INVALID_HANDLE_VALUE) return HRESULT_FROM_WIN32(GetLastError());
    DWORD w = 0; const wchar_t bom = 0xFEFF; BOOL ok = WriteFile(h, &bom, 2, &w, nullptr) && WriteFile(h, all.data(), (DWORD)(all.size() * sizeof(wchar_t)), &w, nullptr); CloseHandle(h); if (!ok) { DeleteFileW(f.c_str()); return E_FAIL; }
    HRESULT hr = Run(L"--delete-list \"" + f + L"\""); if (FAILED(hr)) DeleteFileW(f.c_str()); return hr;
  }
  IFACEMETHODIMP GetFlags(EXPCMDFLAGS* f) override { *f = ECF_DEFAULT; return S_OK; }
  IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override { *e = nullptr; return E_NOTIMPL; }
};
CoCreatableClass(DeleteCmd)
class __declspec(uuid("3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B901")) PasteHere : public Paste { public: PasteHere() : Paste(false) {} };
class __declspec(uuid("3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B902")) PasteInto : public Paste { public: PasteInto() : Paste(true) {} };
CoCreatableClass(PasteHere)
CoCreatableClass(PasteInto)
STDAPI DllGetClassObject(REFCLSID c, REFIID i, void** o) { return Module<InProc>::GetModule().GetClassObject(c, i, o); }
STDAPI DllCanUnloadNow() { return Module<InProc>::GetModule().GetObjectCount() == 0 ? S_OK : S_FALSE; }
BOOL APIENTRY DllMain(HMODULE m, DWORD r, LPVOID) { if (r == DLL_PROCESS_ATTACH) { g_mod = m; DisableThreadLibraryCalls(m); } return TRUE; }
