// 메랜99 타이머 단축키 (Windows)
// - 브라우저를 거치지 않고 메랜99 서버(https://메랜99.com)와 직접 이야기한다.
//   (크롬·광고 차단기가 ‘사이트 → 내 PC 프로그램’ 연결을 막아서 이렇게 바꿈)
// - 사이트에서 ‘단축키 프로그램 켜기’를 누르면 maplesquadkeys://start/?t=토큰 링크로 실행된다.
//   토큰은 이 PC 사용자 계정으로만 풀 수 있게 암호화해서(%APPDATA%\MapleSquad\keys.dat) 저장한다.
//   처음 한 번 직접 실행하면 maplesquadkeys:// 링크가 이 PC에 등록된다(관리자 권한 필요 없음).
//   스토어(MSIX)로 설치한 경우에는 패키지 설정(Package.appxmanifest)이 링크를 등록하므로 레지스트리를 건드리지 않는다.
// - 사이트의 파티 타이머 화면이 열려 있을 때만 F7·F8·F9을 전역 단축키로 잡고, 누르면 서버에 알린다.
// - 버프 타이머(1.4~): 사용자가 설정 창에서 직접 눌러 정한 버프 키(A·Shift·1·F5 …)가 눌리면 그 버프의 남은 시간을
//   게임 위 작은 창(오버레이, 클릭 통과)에 보여 주고 끝나기 전에 소리로 알린다.
//   버프 타이머를 켜 두면 사이트를 닫아도 프로그램이 꺼지지 않는다.
// - 버프 키 감지(1.5): 저수준 키보드 훅(WH_KEYBOARD_LL)으로 ‘정한 키가 눌렸는지’만 본다.
//   키는 막지 않고 그대로 게임에 넘기며(CallNextHookEx), 입력을 보내지 않고, 키 기록을 남기거나 서버로 보내지 않는다.
//   기본은 메이플스토리 월드 창이 앞에 있을 때만 반응. 게임 메모리·화면은 읽지 않는다.
// - 파티 타이머 F7·F8·F9 은 예전처럼 RegisterHotKey.
// 빌드: build.bat (Windows 기본 C# 컴파일러 사용, 따로 설치할 것 없음) — C# 5 문법만 쓸 것
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("메랜99 타이머 단축키")]
[assembly: System.Reflection.AssemblyProduct("메랜99")]
[assembly: System.Reflection.AssemblyVersion("1.6.3.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.6.3.0")]

static class Program
{
    public const string PROTO = "maplesquadkeys";
    public const string SITE = "https://xn--99-718iy3g.com";   // 메랜99.com
    public const string NAME = "메랜99 단축키";
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MapleSquad");
    static readonly string TokenFile = Path.Combine(Dir, "keys.dat");
    public const string SHOW_EVENT = "MapleSquadTimerKeys_Show";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, StringBuilder name);

    // 스토어(MSIX)로 설치돼 있으면 true
    public static bool IsPackaged()
    {
        try { int len = 0; return GetCurrentPackageFullName(ref len, null) != 15700; }   // 15700 = APPMODEL_ERROR_NO_PACKAGE
        catch { return false; }   // Windows 7 등 API 없음
    }

    public static bool FromSite;

    [STAThread]
    static void Main(string[] args)
    {
        // 사이트가 넘겨준 토큰 저장 (이미 켜져 있는 프로그램도 이 파일을 다시 읽는다)
        string link = args.Length > 0 ? args[0] : "";
        FromSite = link.StartsWith(PROTO + ":", StringComparison.OrdinalIgnoreCase);
        var m = Regex.Match(link, @"[?&]t=([A-Za-z0-9_\-]{20,200})");
        if (m.Success) SaveToken(m.Groups[1].Value);

        bool created;
        using (var mx = new Mutex(true, "MapleSquadTimerKeys", out created))
        {
            if (!created)
            {
                // 이미 켜져 있으면 그 프로그램의 상태 창을 앞으로
                if (!FromSite) { try { EventWaitHandle ev; if (EventWaitHandle.TryOpenExisting(SHOW_EVENT, out ev)) ev.Set(); } catch { } }
                return;
            }
            if (!IsPackaged()) RegisterLink();
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new KeysApp());
        }
    }

    public static void SaveToken(string tok)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            byte[] enc = ProtectedData.Protect(Encoding.UTF8.GetBytes(tok), null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(TokenFile, enc);
        }
        catch { }
    }

    public static string LoadToken()
    {
        try
        {
            if (!File.Exists(TokenFile)) return null;
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(TokenFile), null, DataProtectionScope.CurrentUser));
        }
        catch { return null; }
    }

    // 사이트가 이 프로그램을 켤 수 있게 maplesquadkeys:// 링크를 현재 사용자에 등록 (실행할 때마다 경로 갱신)
    static void RegisterLink()
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + PROTO))
            {
                k.SetValue("", "URL:메랜99 타이머 단축키");
                k.SetValue("URL Protocol", "");
                using (var ic = k.CreateSubKey("DefaultIcon")) ic.SetValue("", "\"" + Application.ExecutablePath + "\",0");
                using (var cmd = k.CreateSubKey(@"shell\open\command")) cmd.SetValue("", "\"" + Application.ExecutablePath + "\" \"%1\"");
            }
        }
        catch { }
    }
}

class HotkeyWindow : NativeWindow
{
    public Action<int> OnHotkey;
    public HotkeyWindow() { CreateHandle(new CreateParams()); }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && OnHotkey != null) OnHotkey(m.WParam.ToInt32());   // WM_HOTKEY
        base.WndProc(ref m);
    }
}

static class Win
{
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    public const uint MOD_NOREPEAT = 0x4000;
    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000, WS_EX_TOPMOST = 0x8;
    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
}

// ====================================================================== 버프 타이머 설정
class Buff
{
    public string Name = "";
    public int Seconds = 200;
    public string Key = "F5";
    public int Warn = 10;     // 끝나기 몇 초 전에 알릴지 (0 = 끝날 때만)
    public bool Share = true; // 파티에 공유 (사이트 파티 타이머 화면의 ‘파티 버프’에 보임)
    public int Icon;          // 버프 아이콘 = 스킬 ID (BuffCatalog, 0 = 없음)
    public int Cooldown;      // 재사용 대기(초, 누른 때부터). 0 = 없음. 연막탄처럼 지속 시간 + 쿨타임이 있는 스킬
    public bool Mute;         // 1.5.8: 소리 끔 (작은 창에만 보이고 음성 알림 없음, buffs.txt 8번째 칸 = 1)
    public int Hold;          // 1.6.0: 다시 눌러도 이만큼(초) 넘게 남았으면 그대로 (홀리심볼 보충 — 못 받은 사람에게 다시 걸어도 시간 유지). 0 = 늘 처음부터. buffs.txt 9번째 칸
    public Buff Clone() { return (Buff)MemberwiseClone(); }
}

static class BuffKeys
{
    // 버프 키 이름: 수식키 + 키 (예: "A", "Shift", "Ctrl+1", "F5", "NumPad3"). 사용자가 설정 창에서 직접 눌러서 정한다.
    // 감지는 저수준 키보드 훅으로 ‘보기만’ 하고 키는 그대로 게임에 넘긴다(막거나 입력을 보내지 않음).
    // F7·F8·F9은 파티 타이머 단축키(RegisterHotKey)라 버프 키로 못 쓴다.
    public static bool Parse(string name, out bool ctrl, out bool alt, out bool shift, out int vk)
    {
        ctrl = alt = shift = false; vk = 0;
        if (string.IsNullOrEmpty(name)) return false;
        string k = name;
        while (true)
        {
            if (k.StartsWith("Ctrl+")) { ctrl = true; k = k.Substring(5); }
            else if (k.StartsWith("Alt+")) { alt = true; k = k.Substring(4); }
            else if (k.StartsWith("Shift+")) { shift = true; k = k.Substring(6); }
            else break;
        }
        if (k == "Shift") { vk = 0x10; return true; }
        if (k == "Ctrl") { vk = 0x11; return true; }
        if (k == "Alt") { vk = 0x12; return true; }
        if (k == "ScrollLock") k = "Scroll";
        if (k.Length == 1 && k[0] >= '0' && k[0] <= '9') k = "D" + k;
        Keys key;
        if (!Enum.TryParse(k, true, out key)) return false;
        vk = (int)(key & Keys.KeyCode);
        if (vk == 0x76 || vk == 0x77 || vk == 0x78) return false;   // F7·F8·F9
        return vk > 0;
    }

    // 설정 창에서 누른 키 → 저장용 이름
    public static string NameOf(Keys key, bool ctrl, bool alt, bool shift)
    {
        key &= Keys.KeyCode;
        string b;
        if (key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey) { b = "Shift"; shift = false; }
        else if (key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey) { b = "Ctrl"; ctrl = false; }
        else if (key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu) { b = "Alt"; alt = false; }
        else if (key >= Keys.D0 && key <= Keys.D9) b = ((int)key - (int)Keys.D0).ToString();
        else if (key == Keys.Scroll) b = "ScrollLock";
        else b = key.ToString();
        return (ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (shift ? "Shift+" : "") + b;
    }

    // 화면에 보일 이름 (저장 이름과 거의 같고, 몇 개만 알아보기 쉽게)
    public static string Pretty(string name)
    {
        if (string.IsNullOrEmpty(name)) return "(없음)";
        return name.Replace("NumPad", "숫자패드 ").Replace("Oemtilde", "`").Replace("OemMinus", "-").Replace("Oemplus", "=")
                   .Replace("OemOpenBrackets", "[").Replace("Oem6", "]").Replace("Oem5", "\\").Replace("Oem1", ";").Replace("Oem7", "'")
                   .Replace("Oemcomma", ",").Replace("OemPeriod", ".").Replace("OemQuestion", "/").Replace("Space", "스페이스")
                   .Replace("Next", "PageDown").Replace("Prior", "PageUp").Replace("Return", "Enter");
    }

    // 왼쪽/오른쪽 수식키를 하나로 (훅은 LShift 0xA0 처럼 따로 준다)
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
    // 한글 입력 상태(IME)에선 S 대신 VK_PROCESSKEY(229)가 오기도 함 → 키보드 위치(스캔 코드)로 원래 키를 찾는다 (ㄴ = S, ㅁ = A …)
    public static int FromScan(int vk, int scan)
    {
        if (vk != 0xE5 && vk != 0xE7) return vk;   // VK_PROCESSKEY / VK_PACKET
        if (scan <= 0) return vk;
        int real = (int)MapVirtualKey((uint)scan, 1);   // MAPVK_VSC_TO_VK
        return real != 0 ? real : vk;
    }
    public static int Norm(int vk)
    {
        if (vk == 0xA0 || vk == 0xA1) return 0x10;
        if (vk == 0xA2 || vk == 0xA3) return 0x11;
        if (vk == 0xA4 || vk == 0xA5) return 0x12;
        return vk;
    }
}

// 저수준 키보드 훅: 정한 버프 키가 눌렸는지 ‘보기만’ 한다. 모든 키는 그대로 다음(게임)으로 넘긴다.
class KeyWatcher : IDisposable
{
    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);

    readonly HookProc proc;   // GC 가 치우지 않게 붙잡아 둠
    IntPtr hook = IntPtr.Zero;
    readonly HashSet<int> down = new HashSet<int>();
    public Action<int> OnKey;          // 버프 순서
    public List<Buff> Buffs = new List<Buff>();
    public HashSet<int> ChatVks = new HashSet<int>();   // 1.6.2: 채팅 여는 키 (누르면 채팅 시작, 다음 Enter·Esc 가 끝)
    public bool GameOnly = true;
    public bool Paused;                // 설정 창에서 키를 고르는 중
    IntPtr lastFg = IntPtr.Zero; bool lastFgGame;
    // 채팅 중: 게임에서 Enter로 채팅창을 열면 다음 Enter(보내기)·Esc·창 바뀜까지 버프 키를 무시 (채팅 글자에 버프 타이머가 돌지 않게)
    //   혹시 어긋나도(마우스로 채팅창 닫기 등) 15초 뒤엔 저절로 풀림
    public bool Chat; int chatAt;
    bool InChat() { if (Chat && unchecked(Environment.TickCount - chatAt) > 20000) Chat = false; return Chat; }
    // 1.6.1 (유저 2026-12-17 ‘채팅 치고 나면 버프 키를 두세 번 눌러야 먹음 · 가끔 채팅 중에 버프가 돌아감’):
    //   한글을 조합하던 중 Enter 를 누르면 첫 Enter 는 조합만 끝내고(게임은 아직 채팅 중) 두 번째 Enter 에 보내지는 일이 있어
    //   Enter 를 번갈아 세면 한 번씩 밀림 → 채팅 끝났는데 ‘채팅 중’으로 알고 버프 키 무시, 다음 채팅 때는 거꾸로 글자가 버프 키로 잡힘.
    //   채팅을 닫은 Enter 뒤 2.5초 안에 다른 키 없이 또 Enter 면 같은 보내기로 보고 무시 (맥 1.0.6 과 같음)
    int closedAt = int.MinValue / 2, keysSinceClose;
    void EnterKey()
    {
        int now = Environment.TickCount;
        if (Chat) { Chat = false; closedAt = now; keysSinceClose = 0; }
        else if (unchecked(now - closedAt) < 2500 && keysSinceClose == 0) closedAt = int.MinValue / 2;   // 한글 조합 끝내기 + 보내기 두 번째 Enter
        else { Chat = true; chatAt = now; }
    }

    public KeyWatcher() { proc = Hook; }
    public bool Active { get { return hook != IntPtr.Zero; } }

    // 1.5.3: 훅은 전용 스레드(자기 메시지 루프)에서 돈다.
    //   예전엔 화면(UI) 스레드에 걸어서, 화면이 잠깐 바쁘면 윈도우가 훅을 몰래 떼어 버림(LowLevelHooksTimeout)
    //   → 트레이로 숨겨 두면 버프 키가 안 먹다가 설정 창을 열어 훅을 다시 걸면 되던 문제. 30초마다 훅을 다시 걸어 혹시 떨어져도 살아남.
    Thread thread; volatile bool stopping; readonly ManualResetEvent ready = new ManualResetEvent(false);
    public bool Start()
    {
        if (thread != null && thread.IsAlive) return hook != IntPtr.Zero;
        stopping = false; ready.Reset();
        thread = new Thread(Loop) { IsBackground = true, Name = "KeyWatcher" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.WaitOne(3000);
        return hook != IntPtr.Zero;
    }
    void Loop()
    {
        try
        {
            hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);   // WH_KEYBOARD_LL
            ready.Set();
            var t = new System.Windows.Forms.Timer { Interval = 1000 };
            int n = 0;
            t.Tick += delegate
            {
                if (stopping) { t.Stop(); if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } Application.ExitThread(); return; }
                if (++n % 30 == 0)   // 다시 걸기 (윈도우가 떼어 냈어도 살아나게)
                {
                    IntPtr h = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);
                    if (h != IntPtr.Zero) { IntPtr old = hook; hook = h; if (old != IntPtr.Zero) UnhookWindowsHookEx(old); }
                }
            };
            t.Start();
            Application.Run();
        }
        catch { ready.Set(); }
    }
    public void Stop() { stopping = true; if (thread != null) thread.Join(2500); thread = null; down.Clear(); }
    public void Dispose() { Stop(); }

    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);

    // 앞에 있는 창이 메이플스토리 월드인지 (실행 파일 msw.exe, 또는 이름·창 제목에 maple / 메이플)
    bool GameInFront()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == lastFg) return lastFgGame;
        lastFg = fg; Chat = false;
        string pn; lastFgGame = IsGame(fg, out pn);
        return lastFgGame;
    }

    // 화면(트레이 상태 표시)에서도 씀: 지금 앞 창이 게임인지 + 그 실행 파일 이름
    public static bool FrontIsGame(out string exe) { return IsGame(GetForegroundWindow(), out exe); }

    // 게임이 관리자 권한으로 떠 있고 이 프로그램은 아니면, 윈도우가 게임 창으로 가는 키를 이 프로그램에 안 보여 줌(UIPI)
    //   → 버프 키가 전혀 안 먹음. 이때는 이 프로그램도 관리자 권한으로 실행해야 함.
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint access, out IntPtr tok);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetTokenInformation(IntPtr tok, int cls, out int info, int len, out int ret);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    static int Elevated(IntPtr proc)   // 1 = 관리자, 0 = 아님, -1 = 알 수 없음(못 열어 봄 = 대개 관리자/보호된 프로세스)
    {
        IntPtr tok;
        if (!OpenProcessToken(proc, 0x0008, out tok)) return -1;   // TOKEN_QUERY
        try { int e, n; return GetTokenInformation(tok, 20, out e, 4, out n) ? (e != 0 ? 1 : 0) : -1; }   // TokenElevation
        finally { CloseHandle(tok); }
    }
    public static bool SelfElevated { get { return Elevated(GetCurrentProcess()) == 1; } }
    public static bool FrontNeedsAdmin()
    {
        if (SelfElevated) return false;
        uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        IntPtr ph = OpenProcess(0x1000, false, pid);
        if (ph == IntPtr.Zero) return true;
        try { return Elevated(ph) != 0; } finally { CloseHandle(ph); }
    }

    static bool IsGame(IntPtr fg, out string pn)
    {
        pn = "";
        try
        {
            uint pid; GetWindowThreadProcessId(fg, out pid);
            IntPtr ph = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION (Process.GetProcessById 보다 훨씬 빠름 — 훅 안에서 부름)
            if (ph != IntPtr.Zero) { var pb = new StringBuilder(520); int len = pb.Capacity; if (QueryFullProcessImageName(ph, 0, pb, ref len)) pn = Path.GetFileName(pb.ToString()).ToLowerInvariant(); CloseHandle(ph); }
            var sb = new StringBuilder(256); GetWindowText(fg, sb, 256);
            string title = sb.ToString().ToLowerInvariant();
            return pn == "msw.exe" || pn.StartsWith("msw") || pn.Contains("maplestoryworlds") || pn.Contains("maple")
                || title.Contains("maplestory") || title.Contains("메이플")
                // 원격 플레이: Parsec 창(parsecd.exe)으로 다른 PC의 게임을 하는 경우도 게임 창으로 봄 (유저 2026-11-30 ‘parsec 으로 넘어가면 동작 안 함’)
                || pn == "parsecd.exe" || pn.StartsWith("parsec") || title.StartsWith("parsec");
        }
        catch { return false; }
    }

    IntPtr Hook(int code, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (code >= 0 && !Paused)
            {
                int msg = wParam.ToInt32();
                int vk = BuffKeys.Norm(BuffKeys.FromScan(Marshal.ReadInt32(lParam), Marshal.ReadInt32(lParam, 4)));   // 한글 상태 ㄴ도 S로
                int flags = Marshal.ReadInt32(lParam, 8);
                bool injected = (flags & 0x10) != 0;   // 다른 프로그램이 보낸 입력(매크로)은 무시
                if (msg == 0x100 || msg == 0x104)       // WM_KEYDOWN / WM_SYSKEYDOWN
                {
                    if (!down.Contains(vk))             // 꾹 누르고 있을 때 반복 입력은 한 번만
                    {
                        down.Add(vk);
                        bool here = !GameOnly || GameInFront();
                        if (vk == 0x0D) { if (!injected && here) EnterKey(); }   // Enter: 게임 채팅창 열기/보내기
                        else if (vk == 0x1B) Chat = false;                         // Esc: 채팅창 닫기
                        else
                        {
                            keysSinceClose++;
                            if (!injected && here && ChatVks.Contains(vk)) { Chat = true; chatAt = Environment.TickCount; }   // 1.6.2: 모두·파티·친구·길드·원정대에게 채팅 단축키로 연 채팅
                            else if (!injected && OnKey != null && here && !InChat()) Match(vk);
                        }
                    }
                }
                else if (msg == 0x101 || msg == 0x105) down.Remove(vk);   // WM_KEYUP / WM_SYSKEYUP
            }
        }
        catch { }
        return CallNextHookEx(hook, code, wParam, lParam);   // 키는 언제나 그대로 넘긴다
    }

    void Match(int vk)
    {
        bool c = (GetAsyncKeyState(0x11) & 0x8000) != 0, a = (GetAsyncKeyState(0x12) & 0x8000) != 0, sh = (GetAsyncKeyState(0x10) & 0x8000) != 0;
        for (int i = 0; i < Buffs.Count; i++)
        {
            bool bc, ba, bs; int bvk;
            if (!BuffKeys.Parse(Buffs[i].Key, out bc, out ba, out bs, out bvk) || bvk != vk) continue;
            if ((bc && !c) || (ba && !a) || (bs && !sh)) continue;   // 정한 수식키가 안 눌렸으면 아님 (수식키 없이 정한 키는 수식키 상관없이)
            OnKey(i);
        }
    }
}

// 1.6.0 캐릭터 프리셋 (유저 2026-12-17): 본캐·부캐마다 버프 목록을 따로. 고른 캐릭터의 목록 = BuffConfig.Buffs
class CharProfile
{
    public string Name = "기본";
    public List<Buff> Buffs = new List<Buff>();
}

class BuffConfig
{
    public bool Enabled = true;
    public bool Sound = true;
    public bool GameOnly = true;  // 메이플스토리 월드 창이 앞에 있을 때만 버프 키에 반응
    public bool PartyView = true; // 사이트 파티 타이머·다른 파티원 버프도 작은 창에 같이 보기 (사이트와 연결돼 있어야 함)
    public bool Voice = true;     // (1.5.5~ 안 씀: 알림은 늘 사이트와 같은 서버 음성만, 체크칸 없음 — 예전 설정 파일 호환용)
    public int Opacity = 85;      // %
    public const int Scale = 90;  // % — 90% 고정 (유저 2026-11-30, 크기 칸 없앰)
    public int X = -1, Y = -1;    // 오버레이 위치 (-1 = 화면 오른쪽 위)
    public bool AlertOn = true;   // 1.6.3: 사이트 알림(내 파티 신청·자리 알림)을 게임 위 알림 창에
    public int AX = -1, AY = -1;  // 1.6.3: 알림 창 위치 (-1 = 화면 위 가운데) — 버프 타이머와 따로
    public string ChatKeys = "";  // 1.6.2: 채팅 여는 키 (모두·파티·친구·길드·원정대에게 채팅 단축키, 쉼표로 여러 개). 누르면 채팅 시작, 다음 Enter·Esc 가 끝
    public List<Buff> Buffs = new List<Buff>();
    // 캐릭터 프리셋: 파일엔 char=이름(순서대로) · cur=고른 번호 · buff=고른 캐릭터 버프 · cbuff=번호\t버프(다른 캐릭터)
    //   예전 버전(1.5.x)은 char·cur·cbuff 를 모르고 buff 줄(고른 캐릭터)만 읽음
    public List<CharProfile> Chars = new List<CharProfile>();
    public int Cur;

    /// 캐릭터 목록 (없으면 ‘기본’ 하나, 고른 캐릭터의 버프 = Buffs)
    public List<CharProfile> CharList
    {
        get
        {
            if (Chars.Count == 0) Chars.Add(new CharProfile { Name = "기본" });
            Cur = Math.Max(0, Math.Min(Chars.Count - 1, Cur));
            Chars[Cur].Buffs = Buffs;
            return Chars;
        }
    }
    public string CharName { get { return CharList[Cur].Name; } }
    public void SwitchChar(int i)
    {
        var l = CharList;
        if (i < 0 || i >= l.Count) return;
        Cur = i; Buffs = l[i].Buffs;
    }
    public void AddChar(string name, bool copyBuffs)
    {
        var l = CharList;
        var nb = new List<Buff>();
        if (copyBuffs) foreach (var b in Buffs) nb.Add(b.Clone());
        l.Add(new CharProfile { Name = name, Buffs = nb });
        SwitchChar(l.Count - 1);
    }
    public void RenameChar(string name) { CharList[Cur].Name = name; }
    public void RemoveChar()
    {
        var l = CharList;
        if (l.Count <= 1) return;
        l.RemoveAt(Cur); Cur = 0; Buffs = l[0].Buffs;
    }

    static string FilePath { get { return Path.Combine(Program.Dir, "buffs.txt"); } }
    public bool Active { get { return Enabled && Buffs.Count > 0; } }

    /// 채팅 여는 키 → 가상 키 번호 (Enter·Esc·F7~F9·틀린 이름은 bad 로)
    public static HashSet<int> ChatVks(string s, List<string> bad)
    {
        var set = new HashSet<int>();
        foreach (string raw in (s ?? "").Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string t = raw.Trim(); bool c, a, sh; int vk;
            if (t.Length == 0) continue;
            if (!BuffKeys.Parse(t, out c, out a, out sh, out vk) || vk == 0x0D || vk == 0x1B || vk == 0x76 || vk == 0x77 || vk == 0x78) { if (bad != null) bad.Add(t); continue; }
            set.Add(BuffKeys.Norm(vk));
        }
        return set;
    }

    public static BuffConfig Load()
    {
        var c = new BuffConfig();
        try
        {
            if (!File.Exists(FilePath)) return c;
            foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                string line = raw.TrimEnd('\r');
                int eq = line.IndexOf('=');
                if (line.StartsWith("#") || eq < 0) continue;
                string k = line.Substring(0, eq), v = line.Substring(eq + 1);
                int n;
                if (k == "enabled") c.Enabled = v == "1";
                else if (k == "sound") c.Sound = v == "1";
                else if (k == "gameonly") c.GameOnly = v == "1";
                else if (k == "voice") c.Voice = v == "1";
                else if (k == "partyview") c.PartyView = v == "1";
                else if (k == "chatkeys") c.ChatKeys = v.Trim();
                else if (k == "alerts") c.AlertOn = v == "1";
                else if (k == "apos")
                {
                    var p = v.Split(',');
                    int x, y;
                    if (p.Length == 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y)) { c.AX = x; c.AY = y; }
                }
                else if (k == "opacity" && int.TryParse(v, out n)) c.Opacity = Math.Max(30, Math.Min(100, n));
                else if (k == "pos")
                {
                    var p = v.Split(',');
                    int x, y;
                    if (p.Length == 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y)) { c.X = x; c.Y = y; }
                }
                else if (k == "char") c.Chars.Add(new CharProfile { Name = v.Trim() == "" ? "캐릭터" : v.Trim() });
                else if (k == "cur" && int.TryParse(v, out n)) c.Cur = n;
                else if (k == "buff" || k == "cbuff")
                {
                    var p = v.Split('\t');
                    int owner = -1;
                    if (k == "cbuff")
                    {   // cbuff=캐릭터번호\t버프 칸들
                        if (p.Length < 5 || !int.TryParse(p[0], out owner) || owner < 0) continue;
                        var q = new string[p.Length - 1]; Array.Copy(p, 1, q, 0, q.Length); p = q;
                    }
                    if (p.Length < 4) continue;
                    var b = new Buff { Name = p[0] };
                    if (int.TryParse(p[1], out n)) b.Seconds = Math.Max(0, Math.Min(7200, n));
                    b.Key = p[2];
                    if (int.TryParse(p[3], out n)) b.Warn = Math.Max(0, Math.Min(600, n));
                    b.Share = p.Length < 5 || p[4] != "0";
                    if (p.Length >= 6 && int.TryParse(p[5], out n)) b.Icon = n;
                    if (p.Length >= 7 && int.TryParse(p[6], out n)) b.Cooldown = Math.Max(0, Math.Min(7200, n));
                    b.Mute = p.Length >= 8 && p[7] == "1";
                    if (p.Length >= 9 && int.TryParse(p[8], out n)) b.Hold = Math.Max(0, Math.Min(7200, n));
                    if (owner < 0) c.Buffs.Add(b);
                    else
                    {
                        while (c.Chars.Count <= owner) c.Chars.Add(new CharProfile { Name = "캐릭터 " + (c.Chars.Count + 1) });
                        c.Chars[owner].Buffs.Add(b);
                    }
                }
            }
        }
        catch { }
        if (c.Chars.Count > 0)
        {   // buff 줄 = 고른 캐릭터 것
            c.Cur = Math.Max(0, Math.Min(c.Chars.Count - 1, c.Cur));
            c.Chars[c.Cur].Buffs = c.Buffs;
        }
        return c;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Program.Dir);
            var sb = new StringBuilder();
            sb.AppendLine("# 메랜99 단축키 - 버프 타이머 설정 (프로그램에서 고치세요)");
            sb.AppendLine("enabled=" + (Enabled ? "1" : "0"));
            sb.AppendLine("sound=" + (Sound ? "1" : "0"));
            sb.AppendLine("gameonly=" + (GameOnly ? "1" : "0"));
            sb.AppendLine("voice=" + (Voice ? "1" : "0"));
            sb.AppendLine("partyview=" + (PartyView ? "1" : "0"));
            sb.AppendLine("opacity=" + Opacity);
            sb.AppendLine("pos=" + X + "," + Y);
            sb.AppendLine("chatkeys=" + (ChatKeys ?? "").Replace("\r", "").Replace("\n", ""));
            sb.AppendLine("alerts=" + (AlertOn ? "1" : "0"));
            sb.AppendLine("apos=" + AX + "," + AY);
            var chars = CharList;
            foreach (var ch in chars) sb.AppendLine("char=" + ch.Name.Replace("\r", " ").Replace("\n", " "));
            sb.AppendLine("cur=" + Cur);
            foreach (var b in Buffs) sb.AppendLine("buff=" + BuffLine(b));
            for (int i = 0; i < chars.Count; i++)
                if (i != Cur) foreach (var b in chars[i].Buffs) sb.AppendLine("cbuff=" + i + "\t" + BuffLine(b));
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }

    static string BuffLine(Buff b)
    {
        return b.Name.Replace("\t", " ") + "\t" + b.Seconds + "\t" + b.Key + "\t" + b.Warn + "\t" + (b.Share ? "1" : "0") + "\t" + b.Icon + "\t" + b.Cooldown + "\t" + (b.Mute ? "1" : "0") + "\t" + b.Hold;
    }
}

class RunningBuff
{
    public Buff Buff;
    public DateTime End;          // 지속 시간 끝
    public DateTime CoolEnd;      // 쿨타임 끝 (쿨타임 없으면 MinValue)
    public bool Warned, Ended, Ready;
    public int Kind;              // 0 = 내 버프, 1 = 사이트 파티 타이머, 2 = 다른 파티원 버프 (1.5.2: 사이트에서 받아 작은 창에 같이 보여 줌)
    public string Say;            // 1.5.7: 다른 파티원 버프 알림에 읽을 이름 (닉 빼고 버프 이름만)
    public bool Repeat;           // 파티 타이머 반복 (다음 확인 전 0초가 되면 한 바퀴 더)
    public double Left(DateTime now)
    {
        double l = (End - now).TotalSeconds;
        if (Repeat && Buff.Seconds > 0) while (l <= 0) l += Buff.Seconds;
        return l;
    }
    public double CoolLeft(DateTime now) { return CoolEnd == DateTime.MinValue ? 0 : (CoolEnd - now).TotalSeconds; }
    public bool HasCool { get { return CoolEnd != DateTime.MinValue; } }
    // 화면에서 사라질 시각: 지속 끝 + 5초, 쿨타임이 있으면 ‘사용 가능’ 5초 보여 준 뒤
    public bool Gone(DateTime now) { return HasCool ? CoolLeft(now) < -5 && Left(now) < -5 : Left(now) < -5; }
}

// ====================================================================== 1.6.3 게임 위 알림 창 (사이트 알림: 내 파티 신청 · 자리 알림)
//   버프 타이머 창과 따로 위치 (트레이 ‘알림 창 위치 옮기기’), 클릭 통과·포커스 안 뺏음. 알림 하나 = 카드 하나, 20초 뒤 사라짐, 최대 3개
class AlertItem { public string Text, Kind, Link; public DateTime At; }

class AlertOverlay : Form
{
    public readonly List<AlertItem> Items = new List<AlertItem>();
    public BuffConfig Cfg;
    public bool MoveMode;
    public Action OnMoved;
    public const int ShowSec = 20;
    static readonly Color KEY = Color.FromArgb(1, 2, 3);
    readonly Font big = new Font("Malgun Gothic", 10.5f, FontStyle.Bold), small = new Font("Malgun Gothic", 8.5f, FontStyle.Bold);
    const int W = 320, RowH = 66;

    public AlertOverlay(BuffConfig cfg)
    {
        Cfg = cfg;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual; BackColor = KEY; TransparencyKey = KEY;
        DoubleBuffered = true; Text = "메랜99 알림"; Opacity = 0.95;
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ExStyle |= Win.WS_EX_LAYERED | Win.WS_EX_TRANSPARENT | Win.WS_EX_TOOLWINDOW | Win.WS_EX_NOACTIVATE | Win.WS_EX_TOPMOST; return cp; }
    }

    public void SetMoveMode(bool on)
    {
        MoveMode = on;
        if (IsHandleCreated)
        {
            int ex = Win.GetWindowLong(Handle, Win.GWL_EXSTYLE);
            Win.SetWindowLong(Handle, Win.GWL_EXSTYLE, on ? (ex & ~Win.WS_EX_TRANSPARENT) : (ex | Win.WS_EX_TRANSPARENT));
        }
        Cursor = on ? Cursors.SizeAll : Cursors.Default;
        Refresh2();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!MoveMode || e.Button != MouseButtons.Left) return;
        Win.ReleaseCapture();
        Win.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        Cfg.AX = Left; Cfg.AY = Top;
        if (OnMoved != null) OnMoved();
    }

    public void Add(AlertItem a)
    {
        Items.Add(a);
        while (Items.Count > 3) Items.RemoveAt(0);
        Refresh2();
    }

    /// 지난 알림 빼고 크기·위치 맞추고 보이기/숨기기 (UI 스레드, 1초마다 불림)
    public void Refresh2()
    {
        DateTime now = DateTime.Now;
        Items.RemoveAll(delegate(AlertItem a) { return (now - a.At).TotalSeconds > ShowSec; });
        int rows = MoveMode && Items.Count == 0 ? 1 : Items.Count;
        if (rows == 0) { if (Visible) Hide(); return; }
        var wa = Screen.PrimaryScreen.WorkingArea;
        int x = Cfg.AX >= 0 ? Cfg.AX : wa.Left + (wa.Width - W) / 2, y = Cfg.AY >= 0 ? Cfg.AY : wa.Top + 60;
        bool on = false;
        foreach (var sc in Screen.AllScreens) if (sc.WorkingArea.Contains(x + 10, y + 10)) on = true;
        if (!on) { x = wa.Left + (wa.Width - W) / 2; y = wa.Top + 60; }
        int h = rows * RowH + 2;
        if (!Visible) { Show(); SetMoveMode2(); }
        if (Left != x || Top != y || Width != W || Height != h) SetBounds(x, y, W, h);
        Win.SetWindowPos(Handle, Win.HWND_TOPMOST, 0, 0, 0, 0, Win.SWP_NOMOVE | Win.SWP_NOSIZE | Win.SWP_NOACTIVATE);
        Invalidate();
    }

    void SetMoveMode2()
    {
        int ex = Win.GetWindowLong(Handle, Win.GWL_EXSTYLE);
        Win.SetWindowLong(Handle, Win.GWL_EXSTYLE, MoveMode ? (ex & ~Win.WS_EX_TRANSPARENT) : (ex | Win.WS_EX_TRANSPARENT));
    }

    static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(KEY);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var list = new List<AlertItem>(Items);
        if (MoveMode && list.Count == 0) list.Add(new AlertItem { Kind = "applied", Text = "끌어서 옮기세요 — 파티 신청·자리 알림이 여기 떠요", At = DateTime.Now });
        float y = 1;
        var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
        foreach (var a in list)
        {
            bool mine = a.Kind == "applied" || a.Kind == "accepted" || a.Kind == "invited" || a.Kind == "invite_ok" || a.Kind == "left" || a.Kind == "withdrawn";
            bool bad = a.Kind == "rejected" || a.Kind == "kicked" || a.Kind == "disbanded" || a.Kind == "invite_no";
            Color edge = bad ? Color.FromArgb(255, 110, 90) : mine ? Color.FromArgb(111, 230, 150) : Color.FromArgb(90, 170, 255);
            var card = new RectangleF(1, y, W - 3, RowH - 6);
            using (var path = Round(card, 10))
            using (var b = new SolidBrush(Color.FromArgb(23, 29, 38)))
            using (var pen = new Pen(edge, 2)) { g.FillPath(b, path); g.DrawPath(pen, path); }
            string head = a.Kind.StartsWith("watch") ? "메랜99 자리 알림" : a.Kind == "pool" || a.Kind.StartsWith("invite") ? "메랜99 인력소" : "메랜99 내 파티";
            using (var hb = new SolidBrush(edge)) g.DrawString(head, small, hb, card.X + 12, card.Y + 6);
            using (var wb = new SolidBrush(Color.FromArgb(242, 244, 247)))
                g.DrawString(a.Text, big, wb, new RectangleF(card.X + 12, card.Y + 22, card.Width - 24, card.Height - 26), fmt);
            y += RowH;
        }
        if (MoveMode) using (var p = new Pen(Color.FromArgb(90, 170, 255), 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
    }
}

// ====================================================================== 게임 위 오버레이 (클릭 통과, 포커스 안 뺏음)
class BuffOverlay : Form
{
    public List<RunningBuff> Items = new List<RunningBuff>();
    public BuffConfig Cfg;
    public bool MoveMode;          // 위치 조정 중: 클릭 통과를 끄고 끌어서 옮김
    public Action OnMoved;

    static readonly Color KEY = Color.FromArgb(1, 2, 3);

    public BuffOverlay(BuffConfig cfg)
    {
        Cfg = cfg;
        // TopMost = true 를 쓰면 WinForms가 Show() 때 이 창을 활성화해 게임 포커스를 뺏는다(채팅 치다 키가 먹힘) → CreateParams 의 WS_EX_TOPMOST 와 SetWindowPos(NOACTIVATE)로만 맨 위 유지
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual; BackColor = KEY; TransparencyKey = KEY;   // 카드 사이는 투명
        DoubleBuffered = true; Text = "메랜99 버프 타이머";
        ApplyLook();
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Win.WS_EX_LAYERED | Win.WS_EX_TRANSPARENT | Win.WS_EX_TOOLWINDOW | Win.WS_EX_NOACTIVATE | Win.WS_EX_TOPMOST;
            return cp;
        }
    }

    public void ApplyLook()
    {
        Opacity = Math.Min(0.99, Cfg.Opacity / 100.0);   // 1.0 이면 WinForms가 투명도 설정을 빼서 창이 안 보일 수 있음
        Font = new Font("Malgun Gothic", 11f * BuffConfig.Scale / 100f, FontStyle.Bold);
        TimeFont = new Font("Segoe UI", 17f * BuffConfig.Scale / 100f, FontStyle.Bold);
        SmallFont = new Font("Malgun Gothic", 8.5f * BuffConfig.Scale / 100f, FontStyle.Bold);
        if (IsHandleCreated) SetMoveMode(MoveMode);       // 투명도 바꾸며 창이 다시 만들어져도 클릭 통과 상태 유지
    }

    public void SetMoveMode(bool on)
    {
        MoveMode = on;
        if (IsHandleCreated)
        {
            int ex = Win.GetWindowLong(Handle, Win.GWL_EXSTYLE);
            ex = on ? (ex & ~Win.WS_EX_TRANSPARENT) : (ex | Win.WS_EX_TRANSPARENT);
            Win.SetWindowLong(Handle, Win.GWL_EXSTYLE, ex);
        }
        Cursor = on ? Cursors.SizeAll : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!MoveMode || e.Button != MouseButtons.Left) return;
        Win.ReleaseCapture();
        Win.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);   // WM_NCLBUTTONDOWN, HTCAPTION → 창 끌기
        Cfg.X = Left; Cfg.Y = Top;
        if (OnMoved != null) OnMoved();
    }

    Font TimeFont = new Font("Segoe UI", 17f, FontStyle.Bold);
    Font SmallFont = new Font("Malgun Gothic", 8.5f, FontStyle.Bold);   // 지속 중 쿨타임 줄
    int RowH { get { return (int)(50 * BuffConfig.Scale / 100f); } }   // 카드 높이 + 간격
    int W { get { return (int)(250 * BuffConfig.Scale / 100f); } }

    // 보여 줄 줄 수에 맞춰 크기·위치 맞추고, 다른 창(게임)이 항상 위를 가져가도 다시 위로
    public void Place(int rows)
    {
        int h = Math.Max(1, rows) * RowH + 2;
        var wa = Screen.PrimaryScreen.WorkingArea;
        int x = Cfg.X >= 0 ? Cfg.X : wa.Right - W - 20;
        int y = Cfg.Y >= 0 ? Cfg.Y : wa.Top + 120;
        // 화면 밖으로 나가 있으면 안으로
        bool on = false;
        foreach (var s in Screen.AllScreens) if (s.WorkingArea.Contains(x + 10, y + 10)) on = true;
        if (!on) { x = wa.Right - W - 20; y = wa.Top + 120; }
        if (Left != x || Top != y || Width != W || Height != h) SetBounds(x, y, W, h);
        if (Visible) Win.SetWindowPos(Handle, Win.HWND_TOPMOST, 0, 0, 0, 0, Win.SWP_NOMOVE | Win.SWP_NOSIZE | Win.SWP_NOACTIVATE);
    }

    static string Fmt(double s)
    {
        if (s <= 0) return "끝";
        int t = (int)Math.Ceiling(s);
        return t >= 60 ? (t / 60) + ":" + (t % 60).ToString("00") : t + "초";
    }

    static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    // 사이트 PIP 와 같은 카드 모양: 진한 배경 + 색 테두리, 왼쪽 버프 이름, 오른쪽 큰 남은 시간, 아래 진행 막대
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(KEY);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        DateTime now = DateTime.Now;
        float sc = BuffConfig.Scale / 100f, gap = 6 * sc, pad = 12 * sc;
        var rows = new List<RunningBuff>(Items);
        if (MoveMode && rows.Count == 0)
            rows.Add(new RunningBuff { Buff = new Buff { Name = "끌어서 옮기세요", Seconds = 100 }, End = now.AddSeconds(75) });
        float y = 1;
        var nameFmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
        foreach (var r in rows)
        {
            double left = r.Left(now), cool = r.CoolLeft(now);
            // 상태: 지속 중 / 쿨타임 중(회색) / 사용 가능(초록, 쿨타임 다 돎) / 끝(쿨타임 없음, 빨강 깜빡)
            bool active = left > 0, cooling = !active && r.HasCool && cool > 0, ready = !active && r.HasCool && cool <= 0;
            bool warn = active && left <= Math.Max(r.Buff.Warn, 0);
            bool blink = (!active && !cooling) && (now.Millisecond / 250) % 2 == 0;
            var card = new RectangleF(1, y, W - 3, RowH - gap);
            Color bg = cooling ? Color.FromArgb(30, 32, 38) : ready ? Color.FromArgb(18, 58, 34) : (warn || !active) ? Color.FromArgb(58, 24, 24) : Color.FromArgb(23, 29, 38);
            Color edge = cooling ? Color.FromArgb(105, 112, 125) : ready ? Color.FromArgb(111, 230, 150)
                       : (warn || !active) ? Color.FromArgb(255, 110, 90) : r.Kind == 1 ? Color.FromArgb(90, 170, 255)
                       : (r.Buff.Share ? Color.FromArgb(180, 140, 255) : Color.FromArgb(111, 211, 142));
            using (var path = Round(card, 10 * sc))
            using (var b = new SolidBrush(bg))
            using (var pen = new Pen(edge, 2 * sc)) { g.FillPath(b, path); g.DrawPath(pen, path); }
            string t = active ? Fmt2(left) : cooling ? Fmt2(cool) : ready ? "ON" : "끝";
            var ts = g.MeasureString(t, TimeFont);
            float ix = card.X + pad;
            var icon = BuffCatalog.IconOf(r.Buff.Icon);
            if (icon != null)
            {
                float isz = Math.Min(28 * sc, card.Height - 14 * sc);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;   // 도트 그림이라 또렷하게
                var dst = new RectangleF(ix, card.Y + (card.Height - 6 * sc - isz) / 2, isz, isz);
                if (cooling)
                {
                    var cm = new System.Drawing.Imaging.ColorMatrix(new float[][] {
                        new float[] { .3f, .3f, .3f, 0, 0 }, new float[] { .59f, .59f, .59f, 0, 0 }, new float[] { .11f, .11f, .11f, 0, 0 },
                        new float[] { 0, 0, 0, .7f, 0 }, new float[] { 0, 0, 0, 0, 1 } });
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    { ia.SetColorMatrix(cm); g.DrawImage(icon, Rectangle.Round(dst), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, ia); }
                }
                else g.DrawImage(icon, dst);
                ix += isz + 8 * sc;
            }
            var nameRect = new RectangleF(ix, card.Y, card.Right - ts.Width - pad - ix, card.Height - 6 * sc);
            // 지속 중인데 쿨타임도 있는 스킬(연막탄 등): 이름 아래에 ‘쿨타임 5:31’ 작은 줄 (유저 2026-11-30 ‘쿨타임 관련도 오버레이에’)
            bool coolLine = active && r.HasCool && cool > 0;
            if (coolLine)
            {
                var sub = new RectangleF(nameRect.X, nameRect.Y + nameRect.Height * 0.52f, nameRect.Width, nameRect.Height * 0.44f);
                nameRect = new RectangleF(nameRect.X, nameRect.Y + nameRect.Height * 0.06f, nameRect.Width, nameRect.Height * 0.48f);
                using (var cb = new SolidBrush(Color.FromArgb(170, 178, 190)))
                    g.DrawString("쿨타임 " + Fmt2(cool), SmallFont, cb, sub, nameFmt);
            }
            using (var wb = new SolidBrush(Color.FromArgb(242, 244, 247)))
                g.DrawString((r.Kind == 1 ? "⏱ " : r.Buff.Share && icon == null ? "✨ " : "") + r.Buff.Name + (cooling ? "  쿨타임" : ready ? "  사용 가능" : ""), Font, wb, nameRect, nameFmt);
            if (!blink)
                using (var tb = new SolidBrush(warn || (!active && !cooling && !ready) ? Color.FromArgb(255, 138, 128) : cooling ? Color.FromArgb(170, 178, 190) : ready ? Color.FromArgb(140, 240, 170) : Color.White))
                    g.DrawString(t, TimeFont, tb, card.Right - ts.Width - pad + 4 * sc, card.Y + (card.Height - 6 * sc - ts.Height) / 2);
            // 진행 막대 (카드 아래쪽 안)
            float bx = card.X + pad, bw = card.Width - pad * 2, bh = Math.Max(3, 4 * sc), by = card.Bottom - bh - 6 * sc;
            double frac = cooling ? Math.Max(0, Math.Min(1, cool / Math.Max(1, r.Buff.Cooldown))) : ready ? 1 : Math.Max(0, Math.Min(1, left / Math.Max(1, r.Buff.Seconds)));
            using (var bb = new SolidBrush(Color.FromArgb(55, 62, 75))) g.FillRectangle(bb, bx, by, bw, bh);
            using (var fb = new SolidBrush(edge)) g.FillRectangle(fb, bx, by, (float)(bw * frac), bh);
            y += RowH;
        }
        if (MoveMode) using (var p = new Pen(Color.FromArgb(90, 170, 255), 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
    }

    static string Fmt2(double s)
    {
        int t = (int)Math.Ceiling(s);
        return t >= 60 ? (t / 60) + ":" + (t % 60).ToString("00") : t.ToString();
    }
}

// ====================================================================== 버프 타이머 설정 창
class BuffSettingsForm : Form
{
    readonly BuffConfig cfg;
    readonly DataGridView grid = new DataGridView();
    readonly CheckBox enabled = new CheckBox(), gameOnly = new CheckBox(), partyView = new CheckBox();
    readonly TrackBar opacity = new TrackBar();
    readonly Button moveBtn = new Button();
    readonly TextBox chatKeys = new TextBox();   // 1.6.2 채팅 여는 키
    readonly ComboBox charBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };   // 1.6.0 캐릭터 프리셋
    readonly Button charDel = new Button();
    bool charLoading;
    public Action<BuffConfig> OnSaved;
    public Action<bool> OnMoveMode;
    public Action OnTest;
    public Action OnLook;
    public Action<bool> OnCapture;      // 키 고르는 중에는 버프 키 감지를 멈춤
    public Action OnLink;               // 사이트와 연결(파티 공유용)
    const string SHARE_ME = "나만 보기", SHARE_PARTY = "파티원과 같이";
    DataGridViewRow capRow;             // 지금 키를 고르는 줄
    Keys capMod = Keys.None;            // 수식키만 눌린 상태 (Shift 하나만 쓰는 경우)

    public BuffSettingsForm(BuffConfig c, Icon icon)
    {
        cfg = c;
        Text = "버프 타이머 설정 - 메랜99 단축키";
        Icon = icon; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        ClientSize = new Size(760, 624); Font = new Font("Malgun Gothic", 9.5f); KeyPreview = true;   // 1.6.0: ‘다시 눌러도 유지’ 칸 때문에 680 → 760

        var help = new Label
        {
            AutoSize = false, Location = new Point(14, 8), Size = new Size(732, 62), ForeColor = Color.DimGray,
            Text = "게임에서 버프 키를 누르면 그 버프의 남은 시간이 게임 위 작은 창에 떠요. 다시 누르면 처음부터 셉니다.\n" +
                   "‘단축키’ 칸을 누르고 게임 버프 키(A, Shift, 1 …)를 그대로 누르세요. ‘보기’로 나만 / 파티원과 같이, ‘소리’ 체크를 빼면 음성 없이 보기만.\n" +
                   "키는 감지만 하고 그대로 게임에 전달돼요(막거나 보내지 않음). F7·F8·F9은 파티 타이머용."
        };

        enabled.Text = "버프 타이머 켜기 (켜 두면 사이트를 닫아도 프로그램이 계속 켜져 있어요)";
        enabled.AutoSize = true; enabled.Location = new Point(16, 74); enabled.Checked = cfg.Enabled;
        gameOnly.Text = "게임 창이 앞에 있을 때만 반응 (다른 프로그램·게임 채팅 중(Enter)엔 무시)";
        gameOnly.AutoSize = true; gameOnly.Location = new Point(16, 98); gameOnly.Checked = cfg.GameOnly;

        // 1.6.0 캐릭터 프리셋: 본캐·부캐마다 버프 목록을 따로 (트레이 메뉴 ‘캐릭터’에서도 바꿀 수 있음). 바꾸면 바로 저장·적용
        var charLbl = new Label { Text = "캐릭터", AutoSize = true, Location = new Point(16, 130), Font = new Font("Malgun Gothic", 9.5f, FontStyle.Bold) };
        charBox.Location = new Point(70, 126); charBox.Size = new Size(190, 26);
        var charAdd = new Button { Text = "+ 캐릭터 추가", Location = new Point(268, 125), Size = new Size(110, 27) };
        var charRen = new Button { Text = "이름 바꾸기", Location = new Point(384, 125), Size = new Size(90, 27) };
        charDel.Text = "삭제"; charDel.Location = new Point(480, 125); charDel.Size = new Size(60, 27);
        charBox.SelectedIndexChanged += delegate
        {
            if (charLoading) return;
            int i = charBox.SelectedIndex;
            if (i < 0 || i == cfg.Cur) return;
            if (!Collect()) { FillChars(); return; }
            cfg.SwitchChar(i); ReloadGrid(); Apply();
        };
        charAdd.Click += delegate
        {
            if (!Collect()) return;
            bool copy;
            string name = AskName("캐릭터 추가", "", true, out copy);
            if (name == null) return;
            cfg.AddChar(name, copy); ReloadGrid(); Apply();
        };
        charRen.Click += delegate
        {
            bool copy;
            string name = AskName("캐릭터 이름 바꾸기", cfg.CharName, false, out copy);
            if (name == null) return;
            cfg.RenameChar(name); FillChars(); if (Collect()) Apply();
        };
        charDel.Click += delegate
        {
            if (cfg.CharList.Count <= 1) return;
            if (MessageBox.Show(this, "‘" + cfg.CharName + "’ 캐릭터를 지울까요?\n이 캐릭터의 버프 목록(" + grid.Rows.Count + "개)도 같이 지워져요.", Program.NAME,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            EndCapture(false);
            cfg.RemoveChar(); ReloadGrid();   // 지울 캐릭터의 표는 검사하지 않음
            cfg.Enabled = enabled.Checked; cfg.GameOnly = gameOnly.Checked; cfg.PartyView = partyView.Checked; cfg.Opacity = opacity.Value;
            if (OnSaved != null) OnSaved(cfg);
        };

        grid.Location = new Point(14, 158); grid.Size = new Size(732, 196);
        grid.AllowUserToAddRows = false; grid.AllowUserToResizeRows = false; grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect; grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = SystemColors.Window;
        grid.RowTemplate.Height = 30;
        grid.Columns.Add(new DataGridViewImageColumn { Name = "icon", HeaderText = "", FillWeight = 7, ImageLayout = DataGridViewImageCellLayout.Zoom, DefaultCellStyle = { NullValue = null } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "iconid", Visible = false });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", HeaderText = "버프 이름", FillWeight = 22, MaxInputLength = 30 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "sec", HeaderText = "지속(초)", FillWeight = 12 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cool", HeaderText = "쿨타임(초)", FillWeight = 13 });
        grid.Columns.Add(new DataGridViewButtonColumn { Name = "key", HeaderText = "단축키 (눌러서 정하기)", FillWeight = 24, FlatStyle = FlatStyle.Flat });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "keyraw", Visible = false });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "warn", HeaderText = "미리 알림", FillWeight = 11 });
        // 1.6.0 (유저 2026-12-17 ‘홀리심볼 못 받은 사람한테 다시 주면 시간이 초기화됨’): 다시 눌러도 이만큼 넘게 남았으면 시간 그대로 (0 = 늘 처음부터)
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "hold", HeaderText = "다시 눌러도 유지(초)", FillWeight = 15,
            ToolTipText = "버프가 이 시간보다 많이 남았을 때 다시 누르면 시간을 그대로 둬요 (예: 홀리심볼 보충). 0 = 다시 누르면 늘 처음부터" });
        // 버프마다 나만 볼지 / 파티원과 같이 볼지 (같이 보기 = 사이트 파티 타이머 ‘파티 버프’에도 뜸)
        var shareCol = new DataGridViewComboBoxColumn { Name = "share", HeaderText = "보기", FillWeight = 17, FlatStyle = FlatStyle.Flat };
        shareCol.Items.AddRange(SHARE_ME, SHARE_PARTY);
        grid.Columns.Add(shareCol);
        // 1.5.8 (유저 2026-12-07 ‘특정 버프는 소리 끄고 보기만’): 체크 해제 = 작은 창에만 보이고 음성 알림 없음
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "sound", HeaderText = "소리", FillWeight = 8 });
        grid.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        grid.CellContentClick += delegate(object s, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex].Name == "key") StartCapture(grid.Rows[e.RowIndex]);
        };
        foreach (var b in cfg.Buffs) AddRow(b);

        var pick = new Button { Text = "버프 목록에서 추가", Location = new Point(14, 360), Size = new Size(140, 28) };
        var add = new Button { Text = "직접 추가", Location = new Point(160, 360), Size = new Size(80, 28) };
        var del = new Button { Text = "선택 삭제", Location = new Point(246, 360), Size = new Size(80, 28) };
        pick.Click += delegate
        {
            BuffCatalog.Refresh(Program.SITE);   // 다음에 열 때 쓸 최신 목록을 뒤에서 받아 둠
            using (var f = new BuffPickerForm(Icon))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                DataGridViewRow last = null;
                foreach (var e in f.Picked) last = AddRow(new Buff { Name = Regex.Replace(e.Name, @" \((쿨타임|\d+레벨)\)$", "") /* ‘용사의 의지 (3레벨)’ → ‘용사의 의지’ */, Seconds = e.Seconds, Cooldown = e.Cooldown, Key = "", Warn = e.Seconds > 0 ? 10 : 0, Share = true, Icon = e.Id });
                if (last != null) { grid.CurrentCell = last.Cells["name"]; StartCapture(last); }   // 바로 키 정하기
            }
        };
        var link = new Button { Text = "사이트와 연결 (파티 공유용)", Location = new Point(546, 360), Size = new Size(200, 28) };
        add.Click += delegate
        {
            var r = AddRow(new Buff { Name = "새 버프", Seconds = 200, Key = "", Warn = 10, Share = true });
            grid.CurrentCell = r.Cells["name"]; grid.BeginEdit(true);
        };
        del.Click += delegate { if (grid.CurrentCell != null) grid.Rows.RemoveAt(grid.CurrentCell.RowIndex); };
        link.Click += delegate { if (OnLink != null) OnLink(); };

        var look = new GroupBox { Text = "작은 창(오버레이)", Location = new Point(14, 398), Size = new Size(732, 112) };
        var lo = new Label { Text = "투명도", AutoSize = true, Location = new Point(12, 30) };
        opacity.Minimum = 30; opacity.Maximum = 100; opacity.TickFrequency = 10; opacity.Value = cfg.Opacity;
        opacity.Location = new Point(60, 22); opacity.Size = new Size(150, 40);
        // 크기는 90% 고정, 알림은 사이트와 같은 음성만 (유저 2026-11-30: 크기 칸·소리 알림·음성 체크 없앰)
        var ls = new Label { Text = "알림: 버프 이름을 음성으로 읽어 줘요 (사이트와 같은 목소리)", AutoSize = true, Location = new Point(222, 30), ForeColor = Color.DimGray };
        moveBtn.Text = "위치 옮기기"; moveBtn.Location = new Point(12, 68); moveBtn.Size = new Size(110, 30);
        var test = new Button { Text = "미리 보기 (10초)", Location = new Point(128, 68), Size = new Size(130, 30) };
        var hint = new Label { Text = "게임을 ‘창 모드’(또는 창 모드 전체화면)로 켜야\n작은 창이 게임 위에 보여요.", AutoSize = true, Location = new Point(270, 66), ForeColor = Color.DimGray };
        opacity.ValueChanged += delegate { cfg.Opacity = opacity.Value; if (OnLook != null) OnLook(); };
        moveBtn.Click += delegate
        {
            bool on = moveBtn.Text == "위치 옮기기";
            moveBtn.Text = on ? "옮기기 끝" : "위치 옮기기";
            if (OnMoveMode != null) OnMoveMode(on);
        };
        test.Click += delegate { if (OnTest != null) OnTest(); };
        look.Controls.AddRange(new Control[] { lo, opacity, ls, moveBtn, test, hint });

        partyView.Text = "사이트 파티 타이머 · 다른 파티원 버프도 작은 창에 같이 보기 (사이트와 연결 필요)";
        partyView.AutoSize = true; partyView.Location = new Point(16, 518); partyView.Checked = cfg.PartyView;
        // 1.6.2 (유저 2026-12-18 ‘모두·파티·친구·길드·원정대에게 채팅은 설정한 키로 바로 채팅에 들어가서 우리가 모름’ — 끝내는 건 Enter)
        var chatLbl = new Label { Text = "채팅 여는 키", AutoSize = true, Location = new Point(16, 551) };
        chatKeys.Location = new Point(100, 547); chatKeys.Size = new Size(140, 24); chatKeys.Text = cfg.ChatKeys ?? "";
        var chatHint = new Label { AutoSize = true, Location = new Point(248, 551), ForeColor = Color.DimGray,
            Text = "모두·파티·친구·길드·원정대에게 채팅 키 (예: F1, F2 · 쉼표로 여러 개). 그 키 ~ Enter 사이엔 버프 키 무시" };
        var save = new Button { Text = "저장", Location = new Point(556, 584), Size = new Size(90, 30) };
        var close = new Button { Text = "닫기", Location = new Point(656, 584), Size = new Size(90, 30) };
        save.Click += delegate { if (Collect()) { if (OnSaved != null) OnSaved(cfg); MessageBox.Show(this, "저장했어요.", Program.NAME); } };
        close.Click += delegate { Close(); };

        Controls.AddRange(new Control[] { help, enabled, gameOnly, charLbl, charBox, charAdd, charRen, charDel, grid, pick, add, del, link, look, partyView, chatLbl, chatKeys, chatHint, save, close });
        FillChars();
    }

    // ---- 1.6.0 캐릭터 프리셋 ----
    void FillChars()
    {
        charLoading = true;
        charBox.Items.Clear();
        var l = cfg.CharList;
        for (int i = 0; i < l.Count; i++) charBox.Items.Add(l[i].Name + "  (버프 " + (i == cfg.Cur ? grid.Rows.Count : l[i].Buffs.Count) + ")");
        charBox.SelectedIndex = cfg.Cur;
        charDel.Enabled = l.Count > 1;
        charLoading = false;
    }
    void ReloadGrid()
    {
        EndCapture(false);
        grid.Rows.Clear();
        foreach (var b in cfg.Buffs) AddRow(b);
        FillChars();
    }
    void Apply() { if (OnSaved != null) OnSaved(cfg); }
    /// 트레이 메뉴에서 캐릭터를 골랐을 때 (설정 창이 열려 있으면 이 창을 거쳐 바꿈 — 고치던 표를 먼저 반영)
    public void SwitchFromTray(int i) { if (i >= 0 && i < charBox.Items.Count) charBox.SelectedIndex = i; }

    string AskName(string title, string value, bool copyOption, out bool copy)
    {
        copy = false;
        using (var f = new Form { Text = title + " - " + Program.NAME, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                                  StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(340, copyOption ? 140 : 112), Font = Font, Icon = Icon, ShowInTaskbar = false })
        {
            var lb = new Label { Text = "본캐·부캐 이름 (예: 본캐 비숍, 부캐 보마)", AutoSize = true, Location = new Point(12, 12) };
            var tb = new TextBox { Text = value, Location = new Point(14, 36), Size = new Size(310, 26), MaxLength = 20 };
            var cb = new CheckBox { Text = "지금 캐릭터의 버프를 복사해서 시작", AutoSize = true, Location = new Point(14, 70), Visible = copyOption };
            var ok = new Button { Text = "확인", DialogResult = DialogResult.OK, Location = new Point(154, f.ClientSize.Height - 38), Size = new Size(80, 28) };
            var no = new Button { Text = "취소", DialogResult = DialogResult.Cancel, Location = new Point(244, f.ClientSize.Height - 38), Size = new Size(80, 28) };
            f.Controls.AddRange(new Control[] { lb, tb, cb, ok, no });
            f.AcceptButton = ok; f.CancelButton = no;
            if (f.ShowDialog(this) != DialogResult.OK) return null;
            string s = tb.Text.Replace("\t", " ").Trim();
            if (s == "") return null;
            copy = cb.Checked;
            return s;
        }
    }

    DataGridViewRow AddRow(Buff b)
    {
        int i = grid.Rows.Add();
        var r = grid.Rows[i];
        r.Cells["icon"].Value = BuffCatalog.IconOf(b.Icon);
        r.Cells["iconid"].Value = b.Icon.ToString();
        r.Cells["name"].Value = b.Name;
        r.Cells["sec"].Value = b.Seconds.ToString();
        r.Cells["cool"].Value = b.Cooldown.ToString();
        SetKey(r, b.Key);
        r.Cells["warn"].Value = b.Warn.ToString();
        r.Cells["hold"].Value = b.Hold.ToString();
        r.Cells["share"].Value = b.Share ? SHARE_PARTY : SHARE_ME;
        r.Cells["sound"].Value = !b.Mute;
        return r;
    }

    void SetKey(DataGridViewRow r, string key)
    {
        r.Cells["keyraw"].Value = key ?? "";
        r.Cells["key"].Value = string.IsNullOrEmpty(key) ? "눌러서 키 정하기" : BuffKeys.Pretty(key);
    }

    void StartCapture(DataGridViewRow r)
    {
        EndCapture(false);
        capRow = r; capMod = Keys.None;
        r.Cells["key"].Value = "키를 누르세요… (Esc 취소)";
        r.Cells["key"].Style.BackColor = Color.LightYellow;
        if (OnCapture != null) OnCapture(true);
        Focus();
    }

    void EndCapture(bool keep)
    {
        if (capRow == null) return;
        var r = capRow; capRow = null;
        r.Cells["key"].Style.BackColor = Color.Empty;
        if (!keep) SetKey(r, r.Cells["keyraw"].Value as string);
        if (OnCapture != null) OnCapture(false);
    }

    void Finish(string name)
    {
        if (capRow == null) return;
        bool c, a, sh; int vk;
        if (!BuffKeys.Parse(name, out c, out a, out sh, out vk))
        {
            MessageBox.Show(this, BuffKeys.Pretty(name) + " 키는 버프 키로 쓸 수 없어요. (F7·F8·F9은 파티 타이머용)", Program.NAME);
            EndCapture(false); return;
        }
        // 같은 키를 여러 버프에 정해도 됨 (유저 2026-11-30: 용사의 의지 + 유혹을 한 키로) — 누르면 그 키의 버프가 모두 시작 (KeyWatcher.Match)
        var r = capRow;
        SetKey(r, name);
        EndCapture(true);
    }

    static bool IsMod(Keys k)
    {
        return k == Keys.ShiftKey || k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.ControlKey || k == Keys.LControlKey
            || k == Keys.RControlKey || k == Keys.Menu || k == Keys.LMenu || k == Keys.RMenu;
    }

    // 키 고르는 중: Tab·화살표·Enter 같은 키도 여기서 먼저 받는다
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (capRow != null && (msg.Msg == 0x100 || msg.Msg == 0x104))
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.ProcessKey)   // 한글 입력 상태: ㄴ → S (스캔 코드로 원래 키)
                k = (Keys)BuffKeys.FromScan(0xE5, (int)((msg.LParam.ToInt64() >> 16) & 0xFF));
            if (k == Keys.Escape) { EndCapture(false); return true; }
            if (IsMod(k)) { capMod = k; return true; }   // 수식키만 누른 경우: 뗄 때 정함 (Shift 하나만 쓰는 버프)
            capMod = Keys.None;
            Finish(BuffKeys.NameOf(k, (keyData & Keys.Control) != 0, (keyData & Keys.Alt) != 0, (keyData & Keys.Shift) != 0));
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // 키 고르는 중에 다른 창(게임)으로 가면 고르기를 끝낸다 — 안 그러면 버프 키 감지가 멈춘 채로 남음
    protected override void OnDeactivate(EventArgs e) { EndCapture(false); base.OnDeactivate(e); }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (capRow != null && capMod != Keys.None && IsMod(e.KeyCode))
        {
            Keys m = capMod; capMod = Keys.None;
            Finish(BuffKeys.NameOf(m, false, false, false));
            e.Handled = true; return;
        }
        base.OnKeyUp(e);
    }

    // 화면 값 → cfg (잘못된 값이 있으면 알려 주고 false)
    bool Collect()
    {
        EndCapture(false);
        grid.EndEdit();
        var list = new List<Buff>();
        foreach (DataGridViewRow r in grid.Rows)
        {
            string name = ((r.Cells["name"].Value as string) ?? "").Trim();
            string key = (r.Cells["keyraw"].Value as string) ?? "";
            int sec, warn, cool;
            if (name == "") { Warn(r, "버프 이름을 적어 주세요."); return false; }
            if (!int.TryParse(((r.Cells["sec"].Value as string) ?? "0").Trim(), out sec) || sec < 0 || sec > 7200) { Warn(r, name + ": 지속 시간은 0~7200초로 적어 주세요."); return false; }
            if (!int.TryParse(((r.Cells["cool"].Value as string) ?? "0").Trim(), out cool) || cool < 0 || cool > 7200) { Warn(r, name + ": 쿨타임은 0~7200초로 적어 주세요 (없으면 0)."); return false; }
            if (sec == 0 && cool == 0) { Warn(r, name + ": 지속 시간이나 쿨타임 중 하나는 적어 주세요."); return false; }
            if (!int.TryParse(((r.Cells["warn"].Value as string) ?? "0").Trim(), out warn) || warn < 0 || (sec > 0 && warn >= sec)) { Warn(r, name + ": 미리 알림은 0초 이상, 지속 시간보다 짧게 적어 주세요."); return false; }
            int hold;
            if (!int.TryParse(((r.Cells["hold"].Value as string) ?? "0").Trim(), out hold) || hold < 0 || hold > 7200) { Warn(r, name + ": ‘다시 눌러도 유지’는 0~7200초로 적어 주세요 (안 쓰면 0)."); return false; }
            bool c, a, sh; int vk;
            if (!BuffKeys.Parse(key, out c, out a, out sh, out vk)) { Warn(r, name + ": ‘단축키’ 칸을 누르고 버프 키를 눌러 정해 주세요."); return false; }
            bool share = (r.Cells["share"].Value as string) == SHARE_PARTY;
            int icon; int.TryParse((r.Cells["iconid"].Value as string) ?? "0", out icon);
            bool mute = !(r.Cells["sound"].Value is bool && (bool)r.Cells["sound"].Value);
            list.Add(new Buff { Name = name, Seconds = sec, Cooldown = cool, Key = key, Warn = sec > 0 ? warn : 0, Share = share, Icon = icon, Mute = mute, Hold = sec > 0 ? hold : 0 });
        }
        var badChat = new List<string>();
        BuffConfig.ChatVks(chatKeys.Text, badChat);
        if (badChat.Count > 0) { chatKeys.Focus(); MessageBox.Show(this, "‘채팅 여는 키’에 쓸 수 없는 키: " + string.Join(", ", badChat.ToArray()) + "\n키 이름(F1, F2, Tab …)을 쉼표로 적어 주세요. Enter·Esc·F7·F8·F9 는 안 돼요.", Program.NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        cfg.ChatKeys = chatKeys.Text.Trim();
        cfg.Buffs = list; cfg.Enabled = enabled.Checked; cfg.GameOnly = gameOnly.Checked; cfg.PartyView = partyView.Checked;
        cfg.Opacity = opacity.Value;
        return true;
    }

    void Warn(DataGridViewRow r, string msg) { grid.CurrentCell = r.Cells[0]; MessageBox.Show(this, msg, Program.NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        EndCapture(false);
        if (OnMoveMode != null && moveBtn.Text != "위치 옮기기") OnMoveMode(false);
        base.OnFormClosed(e);
    }
}

// 버프 고르기: 직업별 버프 목록(아이콘·이름·기본 시간)에서 여러 개 골라 추가
class BuffPickerForm : Form
{
    readonly ListView list = new ListView();
    public readonly List<BuffCatalog.Entry> Picked = new List<BuffCatalog.Entry>();
    static string Len(int s) { return s >= 60 ? (s / 60) + "분" + (s % 60 > 0 ? " " + s % 60 + "초" : "") : s + "초"; }
    public BuffPickerForm(Icon icon)
    {
        Text = "버프 고르기"; Icon = icon; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false; ClientSize = new Size(520, 520); Font = new Font("Malgun Gothic", 9.5f);
        var help = new Label { Text = "추가할 버프를 고르세요 (Ctrl·Shift로 여러 개). 시간은 마스터 레벨 기준이라 다르면 설정 창에서 고치면 돼요.",
            AutoSize = false, Size = new Size(496, 36), Location = new Point(12, 8), ForeColor = Color.DimGray };
        var imgs = new ImageList { ImageSize = new Size(32, 32), ColorDepth = ColorDepth.Depth32Bit };
        list.Location = new Point(12, 48); list.Size = new Size(496, 420); list.View = View.Details; list.FullRowSelect = true;
        list.HeaderStyle = ColumnHeaderStyle.Nonclickable; list.SmallImageList = imgs; list.MultiSelect = true;
        list.Columns.Add("버프", 280); list.Columns.Add("지속 · 쿨타임", 190);
        var groups = new Dictionary<string, ListViewGroup>();
        foreach (var e in BuffCatalog.Current)   // 사이트에서 받은 목록 (없으면 프로그램에 든 기본 목록)
        {
            ListViewGroup g;
            if (!groups.TryGetValue(e.Group, out g)) { g = new ListViewGroup(e.Group); groups[e.Group] = g; list.Groups.Add(g); }
            var img = BuffCatalog.IconOf(e.Id);
            if (img != null) imgs.Images.Add(e.Id.ToString(), img);
            string dur = e.Seconds <= 0 ? "-" : Len(e.Seconds);
            var it = new ListViewItem(new[] { e.Name, dur + (e.Cooldown > 0 ? " · 쿨 " + Len(e.Cooldown) : "") }, e.Id.ToString(), g);
            it.Tag = e; list.Items.Add(it);
        }
        var ok = new Button { Text = "추가", Location = new Point(316, 478), Size = new Size(90, 30), DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Location = new Point(418, 478), Size = new Size(90, 30), DialogResult = DialogResult.Cancel };
        list.DoubleClick += delegate { DialogResult = DialogResult.OK; Close(); };
        FormClosing += delegate { if (DialogResult == DialogResult.OK) foreach (ListViewItem it in list.SelectedItems) Picked.Add((BuffCatalog.Entry)it.Tag); };
        AcceptButton = ok; CancelButton = cancel;
        Controls.AddRange(new Control[] { help, list, ok, cancel });
    }
}

// 트레이 아이콘을 누르면 열리는 작은 상태 창 (켜질 때는 안 뜨고 트레이로 바로 숨음). X를 누르면 트레이로 숨는다.
class StatusForm : Form
{
    public readonly Label State = new Label();
    public readonly Label BuffState = new Label();
    public readonly Label Last = new Label();
    public readonly Label GameState = new Label();
    public bool Quitting;
    public Action OnQuit, OnBuffSettings;
    public StatusForm(Icon icon)
    {
        Text = "메랜99 타이머 단축키";
        Icon = icon; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(460, 324);
        Font = new Font("Malgun Gothic", 9.5f);
        var title = new Label { Text = "단축키 프로그램이 켜져 있어요", Font = new Font("Malgun Gothic", 12f, FontStyle.Bold), AutoSize = true, Location = new Point(16, 14) };
        var keys = new Label { Text = "파티 타이머:  F9 전체 시작   F8 전체 정지   F7 전체 초기화", AutoSize = true, Location = new Point(18, 48) };
        State.AutoSize = false; State.Location = new Point(18, 72); State.Size = new Size(428, 40);
        BuffState.AutoSize = false; BuffState.Location = new Point(18, 114); BuffState.Size = new Size(428, 40);
        GameState.AutoSize = false; GameState.Location = new Point(18, 156); GameState.Size = new Size(428, 22); GameState.ForeColor = Color.DimGray;
        Last.AutoSize = false; Last.Location = new Point(18, 180); Last.Size = new Size(428, 22); Last.ForeColor = Color.DimGray;
        var help = new Label { Text = "F7·F8·F9은 사이트의 파티 타이머 화면이 열려 있을 때만 잡아요.\n버프 타이머를 꺼 두면 사이트를 닫을 때 이 프로그램도 잠시 뒤 저절로 꺼져요.", AutoSize = false, Size = new Size(428, 44), Location = new Point(18, 208), ForeColor = Color.DimGray };
        var buffs = new Button { Text = "버프 타이머 설정", Location = new Point(18, 280), Size = new Size(130, 30) };
        var hide = new Button { Text = "창 숨기기", Location = new Point(256, 280), Size = new Size(90, 30) };
        var quit = new Button { Text = "종료", Location = new Point(354, 280), Size = new Size(90, 30) };
        buffs.Click += delegate { if (OnBuffSettings != null) OnBuffSettings(); };
        hide.Click += delegate { Hide(); };
        quit.Click += delegate { if (OnQuit != null) OnQuit(); };
        Controls.AddRange(new Control[] { title, keys, State, BuffState, GameState, Last, help, buffs, hide, quit });
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!Quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        base.OnFormClosing(e);
    }
    public void ShowFront() { Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
}

class KeysApp : ApplicationContext
{
    const double LEFT_SEC = 20;       // 파티 타이머 화면이 닫힌 뒤 이만큼 지나면 꺼짐 (버프 타이머가 꺼져 있을 때만)
    const double FIRST_WAIT_SEC = 300; // 켠 뒤 이 시간 안에 파티 타이머 화면이 한 번도 안 열리면 꺼짐 (버프 타이머가 꺼져 있을 때만)
    static readonly uint[] VKS = { 0x78, 0x77, 0x76 };        // F9, F8, F7
    static readonly string[] KEYS = { "F9", "F8", "F7" };
    static readonly string[] CMDS = { "start", "stop", "reset" };   // F9 전체 시작, F8 전체 정지, F7 전체 초기화

    static readonly string LogPath = Environment.GetEnvironmentVariable("MSK_LOG");   // 문제 확인용 기록 (환경 변수로 켬)
    static void Log(string s) { if (string.IsNullOrEmpty(LogPath)) return; try { File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\r\n"); } catch { } }

    readonly HotkeyWindow win = new HotkeyWindow();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer buffTick = new System.Windows.Forms.Timer();
    readonly ToolStripMenuItem stateItem = new ToolStripMenuItem("서버 연결 중");
    readonly DateTime startedAt = DateTime.Now;
    readonly StatusForm form;
    readonly SynchronizationContext ui;

    // 버프 타이머
    BuffConfig buffCfg = BuffConfig.Load();
    readonly BuffOverlay overlay;
    readonly AlertOverlay alerts;                                  // 1.6.3 게임 위 알림 창
    readonly List<AlertItem> recentAlerts = new List<AlertItem>();  // 트레이 ‘최근 알림’ (눌러서 사이트 열기)
    long alertLast = -1;                                           // 받은 마지막 알림 번호 (-1 = 아직 처음)
    readonly List<RunningBuff> running = new List<RunningBuff>();
    List<RunningBuff> party = new List<RunningBuff>();   // 사이트에서 받은 파티 타이머·다른 파티원 버프 (3초마다 새로)
    BuffSettingsForm settings;
    string buffFailed = "";
    readonly KeyWatcher watcher = new KeyWatcher();
    DateTime lastShareWarn = DateTime.MinValue;

    // 작업 스레드가 쓰고 화면 스레드가 읽는 상태
    volatile bool armed, authFail, netFail;
    volatile string lastMsg = ""; volatile int timerCount;
    DateTime lastArmed = DateTime.MinValue;
    bool everArmed, registered, exiting; string failed = "";

    public KeysApp()
    {
        try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { tray.Icon = SystemIcons.Application; }
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("F9 전체 시작 · F8 전체 정지 · F7 전체 초기화") { Enabled = false });
        stateItem.Enabled = false; menu.Items.Add(stateItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("상태 창 열기", null, delegate { form.ShowFront(); });
        // 1.6.0 캐릭터 프리셋: 트레이에서 본캐·부캐 버프 목록 바꾸기 (메뉴를 열 때마다 새로 그림)
        var charMenu = new ToolStripMenuItem("캐릭터");
        menu.Items.Add(charMenu);
        menu.Opening += delegate
        {
            var l = buffCfg.CharList;
            charMenu.Text = "캐릭터: " + l[buffCfg.Cur].Name;
            charMenu.DropDownItems.Clear();
            for (int i = 0; i < l.Count; i++)
            {
                int idx = i;
                var it = new ToolStripMenuItem(l[i].Name + "  (버프 " + l[i].Buffs.Count + ")") { Checked = i == buffCfg.Cur };
                it.Click += delegate { PickChar(idx); };
                charMenu.DropDownItems.Add(it);
            }
            charMenu.DropDownItems.Add(new ToolStripSeparator());
            charMenu.DropDownItems.Add("캐릭터 추가·이름 바꾸기…", null, delegate { OpenSettings(); });
        };
        // 1.6.3 게임 위 알림 (유저 2026-12-28 ‘내 파티 신청 알림 · 조건 맞는 파티 글 알림’): 위치 옮기기 · 최근 알림 열기
        //   ‘파티 기능 켜기’ (유저 2026-12-30): 켠 사람에게만 ‘게임 위 알림’ 메뉴가 보이고 알림을 받음. 기본은 켜짐 (설정 파일 alerts=)
        var partyItem = new ToolStripMenuItem("파티 기능 켜기 (게임 위 알림)");
        partyItem.Click += delegate
        {
            buffCfg.AlertOn = !buffCfg.AlertOn; buffCfg.Save();
            if (!buffCfg.AlertOn) { if (alerts.MoveMode) alerts.SetMoveMode(false); alerts.Items.Clear(); alerts.Refresh2(); }
            else alertLast = -1;   // 다시 켜면 처음처럼 마지막 번호만 받음 (꺼 둔 동안 쌓인 알림을 한꺼번에 띄우지 않게)
        };
        menu.Items.Add(partyItem);
        var alertMenu = new ToolStripMenuItem("게임 위 알림");
        menu.Items.Add(alertMenu);
        menu.Opening += delegate
        {
            partyItem.Checked = buffCfg.AlertOn;
            alertMenu.Visible = buffCfg.AlertOn;
            alertMenu.DropDownItems.Clear();
            var mv = new ToolStripMenuItem(alerts.MoveMode ? "알림 창 위치 다 옮김" : "알림 창 위치 옮기기");
            mv.Click += delegate { alerts.SetMoveMode(!alerts.MoveMode); if (!alerts.MoveMode) buffCfg.Save(); };
            alertMenu.DropDownItems.Add(mv);
            alertMenu.DropDownItems.Add("알림 받을 사냥터·자리 고르기 (사이트)…", null, delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#watch"); } catch { } });
            alertMenu.DropDownItems.Add(new ToolStripSeparator());
            if (recentAlerts.Count == 0) alertMenu.DropDownItems.Add(new ToolStripMenuItem("최근 알림 없음") { Enabled = false });
            for (int i = recentAlerts.Count - 1; i >= 0; i--)
            {
                var a = recentAlerts[i];
                string label = a.At.ToString("HH:mm") + "  " + (a.Text.Length > 40 ? a.Text.Substring(0, 40) + "…" : a.Text);
                alertMenu.DropDownItems.Add(label, null, delegate { try { System.Diagnostics.Process.Start(a.Link); } catch { } });
            }
        };
        menu.Items.Add("버프 타이머 설정", null, delegate { OpenSettings(); });
        menu.Items.Add("버프 타이머 모두 지우기", null, delegate { running.Clear(); UpdateOverlay(); ClearShared(); });
        menu.Items.Add("메랜99 열기", null, delegate { try { System.Diagnostics.Process.Start(Program.SITE); } catch { } });
        menu.Items.Add("종료", null, delegate { ExitThread(); });
        tray.ContextMenuStrip = menu; tray.Visible = true;
        tray.DoubleClick += delegate { form.ShowFront(); };
        tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) form.ShowFront(); };
        win.OnHotkey = OnHotkey;
        form = new StatusForm(tray.Icon);
        form.OnQuit = delegate { ExitThread(); };
        form.OnBuffSettings = OpenSettings;
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        overlay = new BuffOverlay(buffCfg);
        alerts = new AlertOverlay(buffCfg);
        alerts.OnMoved = delegate { buffCfg.AX = alerts.Cfg.AX; buffCfg.AY = alerts.Cfg.AY; buffCfg.Save(); };
        var alertTick = new System.Windows.Forms.Timer { Interval = 1000 };
        alertTick.Tick += delegate { if (alerts.Items.Count > 0 || alerts.Visible) alerts.Refresh2(); };
        alertTick.Start();
        SiteSound.Prefetch(buffCfg);   // 버프 이름 음성을 미리 받아 둠 (알림 때 기다리거나 못 받는 일 없게)
        BuffCatalog.Refresh(Program.SITE);   // 버프 목록·아이콘을 사이트에서 받아 둠 (목록이 바뀌어도 프로그램을 다시 받을 필요 없게)
        overlay.OnMoved = delegate { buffCfg.Save(); };
        watcher.OnKey = delegate(int i) { ui.Post(delegate { StartBuff(i); }, null); };
        RegisterBuffKeys();

        // 이미 켜진 상태에서 시작 메뉴로 또 실행하면 상태 창을 앞으로
        var t0 = new Thread(WaitShow); t0.IsBackground = true; t0.Start();

        var t = new Thread(PollLoop); t.IsBackground = true; t.Start();
        var tu = new Thread(UpdateLoop); tu.IsBackground = true; tu.Start();
        tray.BalloonTipClicked += delegate { if (balloonIsUpdate) OpenUpdate(); };
        tray.BalloonTipClosed += delegate { balloonIsUpdate = false; };
        menu.Items.Insert(menu.Items.Count - 1, updateItem);
        updateItem.Visible = false; updateItem.Click += delegate { OpenUpdate(); };
        tick.Interval = 300; tick.Tick += delegate { Refresh(); }; tick.Start();
        buffTick.Interval = 200; buffTick.Tick += delegate { BuffTick(); }; buffTick.Start();
        Refresh();
        string hello = buffCfg.Active
            ? "켜졌어요. 버프 " + buffCfg.Buffs.Count + "개 준비됨 · 파티 타이머는 F9·F8·F7"
            : "켜졌어요. F9 전체 시작 · F8 전체 정지 · F7 전체 초기화";
        try { tray.ShowBalloonTip(3000, Program.NAME, hello, ToolTipIcon.Info); } catch { }
        // 시작 메뉴에서 직접 켰는데 버프 설정이 하나도 없으면 설정 창부터
        if (!Program.FromSite && buffCfg.Buffs.Count == 0) OpenSettings();
    }

    // ---- 새 버전 알림 (1.5.8, 유저 2026-12-07) ----
    // 사이트 /data/keys_version.txt (첫 줄 = 최신 버전, 스토어 심사 통과 뒤 사이트에서 올림)를 켤 때 30초 뒤 + 6시간마다 확인.
    // 지금보다 높으면 트레이 풍선(버전마다 한 번) + 메뉴 ‘새 버전 받기’ → 스토어 페이지(패키지판) / 사이트 단축키 탭(그 밖)
    readonly ToolStripMenuItem updateItem = new ToolStripMenuItem("⬆ 새 버전 받기");
    volatile bool balloonIsUpdate;
    string notifiedVer = "";

    void UpdateLoop()
    {
        Thread.Sleep(30000);
        while (!exiting)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(Program.SITE + "/data/keys_version.txt");
                req.Timeout = 8000; req.ReadWriteTimeout = 8000; req.UserAgent = "MapleSquadKeys/1.6.3";
                string txt;
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(res.GetResponseStream(), Encoding.UTF8)) txt = rd.ReadToEnd();
                string ver = (txt ?? "").Trim().Split('\n')[0].Trim();
                Version latest, mine = typeof(KeysApp).Assembly.GetName().Version;
                if (Version.TryParse(ver, out latest) && latest > mine && ver != notifiedVer)
                {
                    notifiedVer = ver;
                    ui.Post(delegate
                    {
                        updateItem.Text = "⬆ 새 버전 받기 (" + ver + ")"; updateItem.Visible = true;
                        balloonIsUpdate = true;
                        try { tray.ShowBalloonTip(10000, Program.NAME, "새 버전 " + ver + "이(가) 나왔어요. 여기를 눌러 업데이트하세요.", ToolTipIcon.Info); } catch { }
                    }, null);
                }
            }
            catch { }
            for (int i = 0; i < 6 * 3600 && !exiting; i++) Thread.Sleep(1000);
        }
    }

    void OpenUpdate()
    {
        balloonIsUpdate = false;
        string url = Program.IsPackaged() ? "ms-windows-store://pdp/?productid=9NL2Z3RLSKM3" : Program.SITE + "/#notice/keys";
        try { System.Diagnostics.Process.Start(url); }
        catch { try { System.Diagnostics.Process.Start("https://apps.microsoft.com/detail/9NL2Z3RLSKM3"); } catch { } }
    }

    void WaitShow()
    {
        try
        {
            using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset, Program.SHOW_EVENT))
                while (!exiting) if (ev.WaitOne(1000)) ui.Post(delegate { form.ShowFront(); }, null);
        }
        catch { }
    }

    // ---- 버프 타이머 ----
    // 버프 키 감지 시작/갱신 (저수준 키보드 훅 — 보기만 하고 키는 그대로 게임에)
    void RegisterBuffKeys()
    {
        buffFailed = "";
        watcher.Buffs = buffCfg.Buffs; watcher.GameOnly = buffCfg.GameOnly; watcher.ChatVks = BuffConfig.ChatVks(buffCfg.ChatKeys, null);
        if (!buffCfg.Active) { watcher.Stop(); return; }
        if (!watcher.Start()) buffFailed = "키 감지를 시작하지 못했어요";
    }

    void OpenSettings()
    {
        if (settings != null && !settings.IsDisposed) { settings.Show(); settings.Activate(); return; }
        // 편집은 사본에 하고, 저장할 때만 바꾼다
        var copy = BuffConfig.Load();
        copy.X = buffCfg.X; copy.Y = buffCfg.Y;
        settings = new BuffSettingsForm(copy, tray.Icon);
        settings.OnSaved = delegate(BuffConfig c)
        {
            buffCfg = c; overlay.Cfg = c; overlay.ApplyLook();
            c.Save(); SiteSound.Prefetch(c);
            running.RemoveAll(delegate(RunningBuff r) { return !c.Buffs.Exists(delegate(Buff b) { return b.Name == r.Buff.Name; }); });
            RegisterBuffKeys(); UpdateOverlay();
            if (buffFailed != "") MessageBox.Show(settings, buffFailed + ". 프로그램을 다시 켜 주세요.", Program.NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        settings.OnLook = delegate { overlay.Cfg = copy; overlay.ApplyLook(); UpdateOverlay(); };
        settings.OnMoveMode = delegate(bool on)
        {
            overlay.Cfg = copy; overlay.SetMoveMode(on); UpdateOverlay();
            if (!on) { buffCfg.X = copy.X; buffCfg.Y = copy.Y; buffCfg.Save(); }
        };
        settings.OnCapture = delegate(bool on) { watcher.Paused = on; };
        settings.OnLink = delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#keys-link"); } catch { } };
        settings.OnTest = delegate
        {
            running.Add(new RunningBuff { Buff = new Buff { Name = "미리 보기", Seconds = 10, Warn = 5 }, End = DateTime.Now.AddSeconds(10) });
            UpdateOverlay();
        };
        settings.FormClosed += delegate { overlay.Cfg = buffCfg; overlay.ApplyLook(); overlay.SetMoveMode(false); UpdateOverlay(); settings = null; };
        settings.Show(); settings.Activate();
    }

    // 1.6.0: 트레이에서 캐릭터 고르기 → 그 캐릭터의 버프 키로 바로 바꿈
    void PickChar(int i)
    {
        if (settings != null && !settings.IsDisposed) { settings.SwitchFromTray(i); return; }   // 설정 창이 열려 있으면 그 창이 고치던 표까지 반영해서 바꿈
        buffCfg.SwitchChar(i); buffCfg.Save(); SiteSound.Prefetch(buffCfg);
        var c = buffCfg;
        running.RemoveAll(delegate(RunningBuff r) { return r.Kind == 0 && !c.Buffs.Exists(delegate(Buff b) { return b.Name == r.Buff.Name; }); });
        RegisterBuffKeys(); UpdateOverlay();
        lastMsg = "캐릭터: " + buffCfg.CharName;
    }

    void StartBuff(int i)
    {
        if (i < 0 || i >= buffCfg.Buffs.Count) return;
        var b = buffCfg.Buffs[i];
        DateTime now = DateTime.Now;
        // 쿨타임이 있는 스킬은 쿨타임이 다 돌기 전엔 다시 눌러도 무시 (게임에서도 안 나감)
        var cur = running.Find(delegate(RunningBuff r) { return r.Buff.Name == b.Name; });
        if (cur != null && cur.HasCool && cur.CoolLeft(now) > 0) return;
        if (cur != null && b.Hold > 0 && cur.Left(now) > b.Hold) { Log("buff hold " + b.Name); return; }   // 1.6.0: 아직 많이 남았으면 보충으로 보고 시간 그대로 (공유도 안 함)
        running.RemoveAll(delegate(RunningBuff r) { return r.Buff.Name == b.Name; });   // 다시 누르면 처음부터
        running.Add(new RunningBuff { Buff = b, End = now.AddSeconds(b.Seconds), CoolEnd = b.Cooldown > 0 ? now.AddSeconds(b.Cooldown) : DateTime.MinValue,
                                      Ended = b.Seconds <= 0 });
        SortRunning();
        Log("buff " + b.Name);
        UpdateOverlay();
        if (b.Share) ShareBuff(b);
    }

    // 파티에 공유: 사이트 파티 타이머 화면이 열려 있으면 파티원 화면의 ‘파티 버프’에 뜬다
    void ShareBuff(Buff b)
    {
        string tok = Program.LoadToken();
        if (string.IsNullOrEmpty(tok)) { lastMsg = "버프 공유 안 됨: 버프 설정 창의 ‘사이트와 연결’을 한 번 눌러 주세요."; ShareWarn(lastMsg); return; }
        string body = "{\"name\":\"" + JsonEsc(b.Name) + "\",\"seconds\":" + b.Seconds + ",\"pre\":" + b.Warn + ",\"icon\":" + b.Icon + ",\"cool\":" + b.Cooldown + "}";
        ThreadPool.QueueUserWorkItem(delegate
        {
            int code; string res = Call("POST", "/api/keys/buff", body, tok, out code);
            lastMsg = code == 200 ? DateTime.Now.ToString("HH:mm:ss") + "  파티에 공유: " + b.Name
                    : "버프 공유 안 됨: " + (JsonStr(res, "detail") ?? ("서버 응답 " + code));
            if (code != 200) ShareWarn(lastMsg);
            Log("buff share code=" + code + " " + res);
        });
    }

    void ShareWarn(string msg)
    {
        if ((DateTime.Now - lastShareWarn).TotalSeconds < 60) return;
        lastShareWarn = DateTime.Now;
        ui.Post(delegate { try { tray.ShowBalloonTip(4000, Program.NAME, msg, ToolTipIcon.Warning); } catch { } }, null);
    }

    void ClearShared()
    {
        string tok = Program.LoadToken();
        if (string.IsNullOrEmpty(tok)) return;
        ThreadPool.QueueUserWorkItem(delegate { int code; Call("POST", "/api/keys/buff/clear", "{}", tok, out code); });
    }

    static string JsonEsc(string s)
    {
        var sb = new StringBuilder();
        foreach (char ch in s)
        {
            if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch);
            else if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    void SortRunning()
    {
        DateTime now = DateTime.Now;
        // 지속 중인 버프(남은 시간 순) → 쿨타임 중(남은 쿨 순)
        running.Sort(delegate(RunningBuff x, RunningBuff y)
        {
            double ax = x.Left(now) > 0 ? x.Left(now) : 100000 + x.CoolLeft(now), ay = y.Left(now) > 0 ? y.Left(now) : 100000 + y.CoolLeft(now);
            return ax.CompareTo(ay);
        });
    }

    // 알림 소리·음성 (1.5.5~): 사이트 파티 타이머와 똑같이 — 알림음 ‘띠-띠-띠익’ + 메랜99 서버 음성(/api/tts)
    //   1.5.5 최종: 알림음 없이 음성만 — 미리 알림·끝 = ‘이름’만 (‘N초 전’·‘끝’ 말하지 않음) / 쿨타임 끝 = ‘이름 사용 가능’
    //   서버 음성만 씀 (Windows 음성 SAPI 는 목소리가 달라서 안 씀) — 버프 이름 음성은 미리 받아 둠(SiteSound.Prefetch)
    void Alert(bool shortBeep, int voiceDelayMs, params string[] parts)
    {
        Log("alert " + string.Join(" ", parts));
        SiteSound.Play(false, shortBeep, true, 0, parts);   // 알림음 없이 음성만 (유저 2026-11-30)
    }

    void BuffTick()
    {
        DateTime now = DateTime.Now;
        if (running.Count == 0 && !overlay.MoveMode && party.Count == 0) { if (overlay.Visible) overlay.Hide(); return; }
        bool resort = false;
        foreach (var r in running)
        {
            double left = r.Left(now);
            bool loud = !r.Buff.Mute;   // 1.5.8: 소리 끈 버프는 표시만 (상태는 그대로 넘김)
            if (!r.Warned && r.Buff.Warn > 0 && left <= r.Buff.Warn && left > 0)
            {
                r.Warned = true;
                if (loud) Alert(false, 800, r.Buff.Name);                 // 이름만 (‘N초 전’ 말하지 않음, 유저 2026-11-30) — 사이트 파티 버프 미리 알림과 같음
            }
            if (!r.Ended && left <= 0)
            {
                r.Ended = true; resort = true;
                if (loud) Alert(false, 800, r.Buff.Name);                 // 사이트 alarm 과 같음 (이름만)
            }
            if (r.HasCool && !r.Ready && r.CoolLeft(now) <= 0)
            {
                r.Ready = true;   // 쿨타임 다 돎 → ‘사용 가능’
                if (loud) Alert(false, 800, r.Buff.Name + " 사용 가능");   // 사이트 readyAlarm 과 같음
            }
        }
        if (resort) SortRunning();
        // 1.5.7: 다른 파티원 버프 알림. 1.5.9: 사이트 화면이 열려 있어도 프로그램이 울림 — 대신 서버(pv=1)가 같은 계정 사이트 화면을 조용히 시킴 (소리는 한쪽만)
        {
            foreach (var p in party)
            {
                if (p.Kind == 1)
                {   // 1.5.9: 사이트 파티 타이머도 소리 (유저 2026-12-12 ‘프로그램 타이머 파티원한테 소리 안 들림’ — 사이트 안 켠 파티원은 작은 창에만 보였음)
                    double tl = p.Left(now);
                    if (!p.Warned && p.Buff.Warn > 0 && tl <= p.Buff.Warn && tl > 0) { p.Warned = true; Alert(false, 800, p.Buff.Name); }
                    if (!p.Ended && tl <= 0) { p.Ended = true; p.Warned = true; Alert(false, 800, p.Buff.Name); }
                    continue;
                }
                if (p.Kind != 2) continue;
                double left = p.Left(now);
                string say = p.Say ?? p.Buff.Name;   // 이름 뒤 ‘ (닉)’은 읽지 않음 (사이트처럼 버프 이름만)
                if (!p.Warned && p.Buff.Warn > 0 && p.Buff.Seconds > 0 && left <= p.Buff.Warn && left > 0) { p.Warned = true; Alert(false, 800, say); }
                if (!p.Ended && p.Buff.Seconds > 0 && left <= 0) { p.Ended = true; p.Warned = true; Alert(false, 800, say); }
                if (p.HasCool && !p.Ready && p.CoolLeft(now) <= 0) { p.Ready = true; Alert(false, 800, say + " 사용 가능"); }
            }
        }
        running.RemoveAll(delegate(RunningBuff r) { return r.Gone(now); });   // 끝나고 5초(쿨타임 있으면 ‘사용 가능’ 5초) 뒤 사라짐
        UpdateOverlay();
    }

    void UpdateOverlay()
    {
        // 내 버프 → 다른 파티원 버프 → 파티 타이머 순서
        DateTime now = DateTime.Now;
        var all = new List<RunningBuff>(running);
        foreach (var p in party) if (p.Kind == 2 && !p.Gone(now)) all.Add(p);
        foreach (var p in party) if (p.Kind == 1) all.Add(p);
        overlay.Items = all;
        bool show = all.Count > 0 || overlay.MoveMode;
        if (show)
        {
            overlay.Place(all.Count);
            if (!overlay.Visible) { overlay.Show(); overlay.SetMoveMode(overlay.MoveMode); overlay.Place(all.Count); }
            overlay.Invalidate();
        }
        else if (overlay.Visible) overlay.Hide();
    }

    void OnHotkey(int id)
    {
        Fire(id);
    }

    // ---- 서버와 이야기 ----
    static string Call(string method, string path, string body, string token, out int code)
    {
        code = 0;
        try
        {
            var req = (HttpWebRequest)WebRequest.Create(Program.SITE + path);
            req.Method = method; req.Timeout = 6000; req.ReadWriteTimeout = 6000;
            req.UserAgent = "MapleSquadKeys/1.6.3"; req.Headers["X-Keys-Token"] = token ?? "";
            if (body != null)
            {
                byte[] b = Encoding.UTF8.GetBytes(body);
                req.ContentType = "application/json"; req.ContentLength = b.Length;
                using (var s = req.GetRequestStream()) s.Write(b, 0, b.Length);
            }
            using (var res = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
            { code = (int)res.StatusCode; return sr.ReadToEnd(); }
        }
        catch (WebException e)
        {
            var r = e.Response as HttpWebResponse;
            if (r != null) { code = (int)r.StatusCode; try { using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd(); } catch { return ""; } }
            return null;
        }
        catch { return null; }
    }

    static string JsonStr(string json, string key)
    {
        if (json == null) return null;
        var m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        if (!m.Success) return null;
        try { return Regex.Unescape(m.Groups[1].Value); } catch { return m.Groups[1].Value; }
    }

    void PollLoop()
    {
        while (!exiting)
        {
            string tok = Program.LoadToken();
            if (string.IsNullOrEmpty(tok)) { authFail = true; armed = false; Thread.Sleep(1500); continue; }
            // 1.5.9: pv=1 = 이 프로그램이 파티 타이머·버프 소리를 냄 → 같은 계정 사이트 화면은 조용히 (소리는 한쪽만, 프로그램은 클릭 없이 들림)
            int code; string res = Call("GET", "/api/keys/status" + (buffCfg.PartyView ? "?pv=1" : ""), null, tok, out code);
            if (code == 200 && res != null)
            {
                authFail = false; netFail = false;
                armed = Regex.IsMatch(res, "\"armed\"\\s*:\\s*true");
                var cm = Regex.Match(res, "\"count\"\\s*:\\s*(\\d+)"); timerCount = cm.Success ? int.Parse(cm.Groups[1].Value) : 0;
            }
            else if (code == 401) { authFail = true; armed = false; }
            else { netFail = true; }   // 잠깐 끊김: 잡고 있던 상태는 그대로 (다음 확인까지)
            Log("status code=" + code + " armed=" + armed + " count=" + timerCount);
            if (code == 200 && (++partyN % 2) == 0) PollParty(tok);
            if (code == 200 && buffCfg.AlertOn && (partyN % 5) == 0) PollAlerts(tok);   // 1.6.3: 7.5초마다 사이트 알림
            Thread.Sleep(1500);
        }
    }

    int partyN;
    // 1.6.3: 사이트 알림(/api/keys/alerts) → 게임 위 알림 창 + 소리. 처음엔 마지막 번호만 받아 예전 알림은 안 띄움
    void PollAlerts(string tok)
    {
        int code; string res = Call("GET", "/api/keys/alerts?after=" + Math.Max(0, alertLast), null, tok, out code);
        if (code != 200 || res == null) return;
        var got = new List<AlertItem>();
        long last = alertLast;
        foreach (string raw in res.Split('\n'))
        {
            var p = raw.TrimEnd('\r').Split('\t');
            long n;
            if (p[0] == "LAST" && p.Length >= 2 && long.TryParse(p[1], out n)) { if (alertLast < 0) last = n; }
            else if (p[0] == "A" && p.Length >= 5 && long.TryParse(p[1], out n) && alertLast >= 0)
            {
                got.Add(new AlertItem { Kind = p[2], Text = p[3], Link = p[4], At = DateTime.Now });
                if (n > last) last = n;
            }
        }
        alertLast = Math.Max(last, 0);
        if (got.Count == 0) return;
        Log("alerts " + got.Count);
        ui.Post(delegate
        {
            foreach (var a in got) { alerts.Add(a); recentAlerts.Add(a); }
            while (recentAlerts.Count > 10) recentAlerts.RemoveAt(0);
            if (buffCfg.Sound) try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
        }, null);
    }
    // 사이트 파티 타이머(도는 것) + 다른 파티원이 공유한 버프 → 작은 창에 같이 (설정 ‘같이 보기’를 끄면 안 받음)
    void PollParty(string tok)
    {
        var list = new List<RunningBuff>();
        if (buffCfg.PartyView)
        {
            int code; string res = Call("GET", "/api/keys/party", null, tok, out code);
            if (code != 200 || res == null) return;   // 잠깐 끊김: 보던 것 그대로
            DateTime now = DateTime.Now;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (string raw in res.Split('\n'))
            {
                var p = raw.TrimEnd('\r').Split('\t');
                double l, cl; int n1, n2, n3, n4;
                try
                {
                    if (p[0] == "T" && p.Length >= 6 && double.TryParse(p[1], System.Globalization.NumberStyles.Float, ci, out l) && int.TryParse(p[2], out n1) && int.TryParse(p[3], out n2))
                        list.Add(new RunningBuff { Kind = 1, Repeat = p[4] == "1", End = now.AddSeconds(l), CoolEnd = DateTime.MinValue,
                                                   Buff = new Buff { Name = p[5], Seconds = n1, Warn = n2 } });
                    else if (p[0] == "B" && p.Length >= 9 && double.TryParse(p[1], System.Globalization.NumberStyles.Float, ci, out l)
                             && double.TryParse(p[2], System.Globalization.NumberStyles.Float, ci, out cl)
                             && int.TryParse(p[3], out n1) && int.TryParse(p[4], out n2) && int.TryParse(p[5], out n3) && int.TryParse(p[6], out n4))
                        list.Add(new RunningBuff { Kind = 2, Say = p[8], End = now.AddSeconds(l), CoolEnd = n2 > 0 ? now.AddSeconds(cl) : DateTime.MinValue,
                                                   Buff = new Buff { Name = p[8] + (p[7] != "" ? " (" + p[7] + ")" : ""), Seconds = n1, Cooldown = n2, Icon = n3, Warn = n4, Share = true } });
                }
                catch { }
            }
        }
        Log("party view=" + buffCfg.PartyView + " items=" + list.Count + " " + string.Join(" | ", list.ConvertAll(delegate(RunningBuff x) { return x.Kind + ":" + x.Buff.Name + ":" + Math.Round((x.End - DateTime.Now).TotalSeconds) + "s warn" + x.Buff.Warn; }).ToArray()));
        ui.Post(delegate { CarryPartyFlags(party, list); party = list; UpdateOverlay(); }, null);
    }

    // 1.5.7: 다른 파티원 버프도 소리로 알림 — 3초마다 새 목록이 오므로 ‘이미 울림’ 표시를 이어 받는다.
    //   같은 버프(이름+닉)이고 끝 시각이 3초 안쪽이면 같은 것, 아니면 새로 누른 것.
    //   처음 본 버프는 이미 지난 알림을 울리지 않게 표시해 둔다 (사이트 setBuffs 와 같음)
    static void CarryPartyFlags(List<RunningBuff> old, List<RunningBuff> now)
    {
        DateTime t = DateTime.Now;
        foreach (var n in now)
        {
            if (n.Kind != 2 && n.Kind != 1) continue;   // 1.5.9: 파티 타이머(1)도 같은 방식
            RunningBuff o = old.Find(delegate(RunningBuff x) { return x.Kind == n.Kind && x.Buff.Name == n.Buff.Name && Math.Abs((x.End - n.End).TotalSeconds) < 3; });
            if (o != null) { n.Warned = o.Warned; n.Ended = o.Ended; n.Ready = o.Ready; continue; }
            double left = n.Left(t);
            n.Warned = left <= n.Buff.Warn; n.Ended = left <= 0; n.Ready = n.HasCool && n.CoolLeft(t) <= 0;
        }
    }

    void Fire(int id)
    {
        if (id < 1 || id > CMDS.Length) return;
        string cmd = CMDS[id - 1];
        Log("hotkey " + cmd);
        ThreadPool.QueueUserWorkItem(delegate
        {
            int code; string res = Call("POST", "/api/keys/press", "{\"cmd\":\"" + cmd + "\"}", Program.LoadToken(), out code);
            var ch = Regex.Match(res ?? "", "\"changed\"\\s*:\\s*(\\d+)");
            string what = cmd == "start" ? "전체 시작" : cmd == "stop" ? "전체 정지" : "전체 초기화";
            lastMsg = code == 200 ? DateTime.Now.ToString("HH:mm:ss") + "  " + what + " (타이머 " + (ch.Success ? ch.Groups[1].Value : "0") + "개)"
                    : "키를 보냈지만 실패했어요: " + (JsonStr(res, "detail") ?? ("서버 응답 " + code));
            Log("press " + cmd + " code=" + code + " " + res);
        });
    }

    // ---- 화면 스레드: 키 잡기/놓기, 꺼지기, 상태 표시 ----
    void Refresh()
    {
        if (exiting) return;
        DateTime now = DateTime.Now;
        bool a = armed;
        if (a) { lastArmed = now; everArmed = true; }
        // 버프 타이머를 쓰거나 설정 창이 열려 있으면 사이트와 상관없이 계속 켜 둔다
        bool stay = buffCfg.Active || (settings != null && !settings.IsDisposed);
        if (!stay && ((everArmed && !a && (now - lastArmed).TotalSeconds > LEFT_SEC) || (!everArmed && (now - startedAt).TotalSeconds > FIRST_WAIT_SEC)))
        { Log("exit everArmed=" + everArmed); exiting = true; ExitThread(); return; }

        if (a && !registered)
        {
            failed = "";
            for (int i = 0; i < VKS.Length; i++)
                if (!Win.RegisterHotKey(win.Handle, i + 1, Win.MOD_NOREPEAT, VKS[i])) failed += (failed == "" ? "" : ", ") + KEYS[i];
            registered = true;
        }
        else if (!a && registered)
        {
            for (int i = 0; i < VKS.Length; i++) Win.UnregisterHotKey(win.Handle, i + 1);
            registered = false; failed = "";
        }

        string fs; Color col;
        if (authFail) { fs = "파티 타이머: 사이트와 아직 연결되지 않았어요. 파티 타이머 화면에서 ‘단축키 프로그램 켜기’를 한 번 눌러 주세요."; col = Color.DarkOrange; }
        else if (netFail && !registered) { fs = "파티 타이머: 메랜99 서버에 연결하지 못했어요. 인터넷 연결을 확인해 주세요."; col = Color.DarkOrange; }
        else if (!registered) { fs = "파티 타이머: 연결됐어요. 사이트에서 파티 타이머 화면을 열면 F7·F8·F9이 켜져요."; col = Color.SteelBlue; }
        else if (failed != "") { fs = "파티 타이머: F7·F8·F9 사용 중이지만 " + failed + "는 다른 프로그램이 쓰고 있어서 못 잡았어요."; col = Color.DarkOrange; }
        else { fs = "파티 타이머: F7·F8·F9 사용 중" + (timerCount > 0 ? " · 내 타이머 " + timerCount + "개" : " · 다룰 타이머가 없어요"); col = Color.ForestGreen; }
        if (form.State.Text != fs) { form.State.Text = fs; form.State.ForeColor = col; }

        string bs; Color bc;
        if (!buffCfg.Enabled) { bs = "버프 타이머: 꺼져 있어요."; bc = Color.DimGray; }
        else if (buffCfg.Buffs.Count == 0) { bs = "버프 타이머: 아직 버프가 없어요. ‘버프 타이머 설정’에서 추가해 주세요."; bc = Color.SteelBlue; }
        else if (buffFailed != "") { bs = "버프 타이머: " + buffFailed + "."; bc = Color.DarkOrange; }
        else
        {
            var sb = new StringBuilder("버프 타이머: ");
            for (int i = 0; i < buffCfg.Buffs.Count && i < 4; i++) sb.Append((i > 0 ? " · " : "") + BuffKeys.Pretty(buffCfg.Buffs[i].Key) + " " + buffCfg.Buffs[i].Name);
            if (buffCfg.Buffs.Count > 4) sb.Append(" 외 " + (buffCfg.Buffs.Count - 4) + "개");
            bs = sb.ToString(); bc = Color.ForestGreen;
        }
        if (form.BuffState.Text != bs) { form.BuffState.Text = bs; form.BuffState.ForeColor = bc; }
        if (form.Last.Text != lastMsg) form.Last.Text = lastMsg;

        // 게임 창 인식: 처음 msw.exe(메이플스토리 월드)가 앞에 오면 알려 주고, 트레이에 마우스를 올리면 마지막 인식 시각이 보임
        string exe; bool game = KeyWatcher.FrontIsGame(out exe);
        if (game)
        {
            lastGameAt = DateTime.Now; lastGameExe = exe;
            if (!adminWarned && buffCfg.Active && KeyWatcher.FrontNeedsAdmin())
            {
                adminWarned = true; needAdmin = true;
                try { tray.ShowBalloonTip(8000, Program.NAME, "게임(" + exe + ")이 관리자 권한으로 켜져 있는 것 같아요. 버프 키가 안 먹으면 이 프로그램을 종료하고 " + Path.GetFileName(Application.ExecutablePath) + "를 오른쪽 클릭 → ‘관리자 권한으로 실행’ 해 주세요.", ToolTipIcon.Warning); } catch { }
            }
            if (!gameSeen && !needAdmin && buffCfg.Active)
            {
                gameSeen = true;
                try { tray.ShowBalloonTip(4000, Program.NAME, "게임 창(" + exe + ")을 찾았어요. 이제 이 창에서 누르는 버프 키에 반응해요.", ToolTipIcon.Info); } catch { }
            }
        }
        string gs = needAdmin ? "⚠ 게임이 관리자 권한 같아요 → 버프 키가 안 먹으면 ‘관리자 권한으로 실행’"
                  : game ? "게임 창 인식 중(" + exe + ")"
                  : lastGameAt != DateTime.MinValue ? "게임 창 " + Ago(lastGameAt) + " 전 인식(" + lastGameExe + ")" : "게임 창 아직 못 찾음";
        if (form.GameState.Text != gs) { form.GameState.Text = gs; form.GameState.ForeColor = needAdmin ? Color.Firebrick : game ? Color.ForestGreen : Color.DimGray; }

        string s = registered ? "F7·F8·F9 사용 중" : authFail ? "사이트 연결 필요" : "대기 중";
        if (buffCfg.Active) s += " · 버프 " + buffCfg.Buffs.Count + "개" + (buffCfg.GameOnly ? (lastGameAt != DateTime.MinValue ? " · 게임 인식됨" : " · 게임 창 대기") : "");
        if (stateItem.Text != s) stateItem.Text = s;
        string tip = "메랜99 단축키 - " + s;
        if (tip.Length > 63) tip = tip.Substring(0, 63);   // NotifyIcon.Text 최대 63자
        if (tray.Text != tip) tray.Text = tip;
    }

    bool gameSeen, adminWarned, needAdmin; DateTime lastGameAt = DateTime.MinValue; string lastGameExe = "";
    static string Ago(DateTime t)
    {
        double s = (DateTime.Now - t).TotalSeconds;
        return s < 60 ? (int)s + "초" : s < 3600 ? (int)(s / 60) + "분" : (int)(s / 3600) + "시간";
    }

    protected override void ExitThreadCore()
    {
        exiting = true;
        tick.Stop(); buffTick.Stop();
        if (registered) for (int i = 0; i < VKS.Length; i++) Win.UnregisterHotKey(win.Handle, i + 1);
        watcher.Dispose();
        tray.Visible = false; tray.Dispose();
        if (settings != null && !settings.IsDisposed) settings.Close();
        overlay.Close();
        if (form != null) { form.Quitting = true; form.Close(); }
        win.DestroyHandle();
        base.ExitThreadCore();
    }
}
// 사이트(index.html beep·speakParts)와 같은 알림 소리를 낸다.
// - 알림음: 사각파 880Hz 0.2초 · 880Hz 0.2초 · 1320Hz 0.45초(‘띠-띠-띠익’), 짧은 것은 660Hz 0.15초 — 사이트 beep() 과 같은 높이·길이·크기
// - 음성: 사이트와 같은 서버 음성 GET /api/tts?t=… (24kHz 16bit 모노 WAV). 받은 음성은 %APPDATA%\MapleSquad\tts 에 두고 다시 씀
// - 알림음과 음성을 WAV 하나로 이어 붙여 한 번에 재생(사이트처럼 알림음 시작 후 voiceDelay 뒤 음성, 조각 사이 0.05초)
// - 여러 알림이 겹치면 차례로 재생 (전용 스레드 하나)
static class SiteSound
{
    const int RATE = 24000;
    static readonly object gate = new object();
    static readonly Queue<Action> jobs = new Queue<Action>();
    static Thread worker;
    static readonly Dictionary<string, byte[]> mem = new Dictionary<string, byte[]>();

    public static void Play(bool beepOn, bool shortBeep, bool voiceOn, int voiceDelayMs, string[] parts)
    {
        if (!beepOn && !voiceOn) return;
        Enqueue(delegate { Run(beepOn, shortBeep, voiceOn, voiceDelayMs, parts); });
    }

    static void Enqueue(Action a)
    {
        lock (gate)
        {
            jobs.Enqueue(a);
            if (worker == null)
            {
                worker = new Thread(Loop); worker.IsBackground = true; worker.Name = "SiteSound"; worker.Start();
            }
            Monitor.Pulse(gate);
        }
    }

    static void Loop()
    {
        while (true)
        {
            Action a;
            lock (gate) { while (jobs.Count == 0) Monitor.Wait(gate); a = jobs.Dequeue(); }
            try { a(); } catch { }
        }
    }

    static void Run(bool beepOn, bool shortBeep, bool voiceOn, int voiceDelayMs, string[] parts)
    {
        var pcm = new List<short>();
        if (beepOn) AddBeep(pcm, shortBeep);
        bool spoke = true;
        if (voiceOn && parts != null && parts.Length > 0)
        {
            var voices = new List<short[]>();
            foreach (var p in parts)
            {
                if (string.IsNullOrEmpty(p)) continue;
                var s = Tts(p.Trim());
                if (s == null) { voices = null; break; }
                voices.Add(s);
            }
            if (voices != null && voices.Count > 0)
            {
                int start = beepOn ? RATE * voiceDelayMs / 1000 : 0;
                while (pcm.Count < start) pcm.Add(0);
                for (int i = 0; i < voices.Count; i++)
                {
                    if (i > 0) for (int k = 0; k < RATE / 20; k++) pcm.Add(0);   // 조각 사이 0.05초
                    foreach (var v in voices[i]) pcm.Add((short)Math.Max(-32768, Math.Min(32767, v * 1.12)));   // 사이트 음성 크기(0.8 × 1.4)
                }
            }
            else spoke = false;
        }
        // 서버 음성을 끝내 못 받으면 아무것도 안 냄 — Windows 음성(SAPI)은 목소리가 달라서 안 씀 (유저 2026-11-30 ‘TTS 사이트와 완전히 똑같이’)
        if (pcm.Count > 0) PlayPcm(pcm.ToArray());
    }

    // 설정에 있는 버프 이름(쿨타임 버프는 ‘이름 사용 가능’도) 음성을 미리 받아 둔다
    public static void Prefetch(BuffConfig cfg)
    {
        if (cfg == null || cfg.Buffs == null) return;
        var list = new List<string>();
        foreach (var b in cfg.Buffs)
        {
            if (string.IsNullOrEmpty(b.Name)) continue;
            list.Add(b.Name.Trim());
            if (b.Cooldown > 0) list.Add(b.Name.Trim() + " 사용 가능");
        }
        ThreadPool.QueueUserWorkItem(delegate { foreach (var s in list) { try { Tts(s); } catch { } Thread.Sleep(300); } });
    }

    // 사이트 beep(): 사각파, 0.02초에 0.25×0.8 까지 올라갔다가 길이 끝에서 거의 0으로 (지수 곡선)
    static void AddBeep(List<short> pcm, bool shortBeep)
    {
        double[][] notes = shortBeep ? new[] { new[] { 0, 660, 0.15 } }
                                     : new[] { new[] { 0, 880, 0.2 }, new[] { 0.28, 880, 0.2 }, new[] { 0.56, 1320, 0.45 } };
        double total = 0;
        foreach (var n in notes) total = Math.Max(total, n[0] + n[2] + 0.05);
        int len = (int)(total * RATE), at = pcm.Count;
        var buf = new double[len];
        const double peak = 0.25 * 0.8, low = 0.0001;
        foreach (var n in notes)
        {
            double d = n[0], f = n[1], L = n[2];
            // 브라우저(Web Audio) 사각파와 같은 소리: 칼같은 사각파(+-1)가 아니라 들리는 범위의 홀수 배음만 더하고 가장 큰 값이 1이 되게 맞춘 파형
            // (칼같은 사각파는 24kHz 에서 높은 배음이 접혀 ‘지지직’ 거친 소리가 나서 사이트와 다르게 들렸음, 2026-11-30)
            int per = (int)Math.Round(RATE / f * 8);   // 한 주기 표 (8주기 길이로 만들어 반올림 오차 줄임)
            var wave = new double[per]; double mxv = 0;
            for (int i = 0; i < per; i++)
            {
                double x = 2 * Math.PI * f * i / RATE, v = 0;
                for (int k = 1; k * f < RATE / 2.0; k += 2) v += Math.Sin(k * x) / k;
                wave[i] = v; mxv = Math.Max(mxv, Math.Abs(v));
            }
            int s0 = (int)(d * RATE), s1 = Math.Min(len, (int)((d + L + 0.05) * RATE));
            for (int i = s0; i < s1; i++)
            {
                double t = (double)i / RATE - d, g;
                if (t < 0.02) g = low * Math.Pow(peak / low, t / 0.02);
                else if (t < L) g = peak * Math.Pow(low / peak, (t - 0.02) / (L - 0.02));
                else g = 0;
                buf[i] += wave[(i - s0) % per] / mxv * g;
            }
        }
        foreach (var v in buf) pcm.Add((short)(Math.Max(-1, Math.Min(1, v)) * 32767));
    }

    // 서버 음성 → 16bit 샘플 (24kHz 모노가 아니면 쓰지 않음)
    static short[] Tts(string text)
    {
        byte[] wav = null;
        lock (mem) { if (mem.ContainsKey(text)) wav = mem[text]; }
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MapleSquad\\tts");
        string file = null;
        try
        {
            using (var sha = SHA1.Create())
                file = Path.Combine(dir, BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant() + ".wav");
            if (wav == null && File.Exists(file)) wav = File.ReadAllBytes(file);
        }
        catch { }
        bool fresh = false;
        for (int tryNo = 0; wav == null && tryNo < 3; tryNo++)   // 잠깐 끊겨도 다시 받아 봄 (3번)
        {
            if (tryNo > 0) Thread.Sleep(700);
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(Program.SITE + "/api/tts?t=" + Uri.EscapeDataString(text));
                req.Timeout = 5000; req.ReadWriteTimeout = 5000; req.UserAgent = "MapleSquadKeys/1.6.3";
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var s = res.GetResponseStream())
                using (var ms = new MemoryStream()) { s.CopyTo(ms); wav = ms.ToArray(); }
                fresh = true;
            }
            catch { wav = null; }
        }
        if (wav == null) return null;
        var pcm = WavPcm(wav);
        if (pcm != null && fresh) { try { Directory.CreateDirectory(dir); if (file != null) File.WriteAllBytes(file, wav); } catch { } }   // 제대로 된 음성만 저장
        if (pcm != null) lock (mem) { mem[text] = wav; }
        return pcm;
    }

    static short[] WavPcm(byte[] w)
    {
        try
        {
            if (w == null || w.Length < 44 || Encoding.ASCII.GetString(w, 0, 4) != "RIFF" || Encoding.ASCII.GetString(w, 8, 4) != "WAVE") return null;
            int pos = 12, ch = 0, rate = 0, bits = 0;
            while (pos + 8 <= w.Length)
            {
                string id = Encoding.ASCII.GetString(w, pos, 4); int size = BitConverter.ToInt32(w, pos + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(w, pos + 10); rate = BitConverter.ToInt32(w, pos + 12); bits = BitConverter.ToInt16(w, pos + 22); }
                else if (id == "data")
                {
                    if (ch != 1 || rate != RATE || bits != 16) return null;
                    int n = Math.Min(size, w.Length - pos - 8) / 2;
                    var r = new short[n];
                    Buffer.BlockCopy(w, pos + 8, r, 0, n * 2);
                    return r;
                }
                pos += 8 + size + (size & 1);
            }
        }
        catch { }
        return null;
    }

    static void PlayPcm(short[] pcm)
    {
        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        int bytes = pcm.Length * 2;
        bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + bytes); bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(RATE); bw.Write(RATE * 2); bw.Write((short)2); bw.Write((short)16);
        bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(bytes);
        foreach (var s in pcm) bw.Write(s);
        bw.Flush(); ms.Position = 0;
        using (var sp = new System.Media.SoundPlayer(ms)) sp.PlaySync();
    }
}
