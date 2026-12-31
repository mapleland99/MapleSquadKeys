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
[assembly: System.Reflection.AssemblyVersion("1.6.4.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.6.4.0")]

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
            // 1.6.3: 켜지다 죽으면 아무것도 안 보이던 것 → 오류 내용을 창으로 보여 줌 (유저 2026-12-30 ‘왜 안 켜지지’)
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { ShowCrash(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { ShowCrash(e.ExceptionObject as Exception); };
            try { Application.Run(new KeysApp()); }
            catch (Exception ex) { ShowCrash(ex); }
        }
    }

    public static void About(IWin32Window owner)
    {
        MessageBox.Show(owner, NAME + "  " + Application.ProductVersion + "\r\n\r\n" +
            "게임 키는 감지만 하고 그대로 게임에 전달합니다 (막거나 대신 보내지 않음).\r\n" +
            "소스 공개: github.com/mapleland99/MapleSquadKeys", NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    static void ShowCrash(Exception ex)
    {
        string msg = ex == null ? "알 수 없는 오류" : ex.GetType().Name + ": " + ex.Message + "\r\n\r\n" + ex.StackTrace;
        try { Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "crash.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + msg); } catch { }
        try { MessageBox.Show("프로그램에 오류가 생겼습니다. 이 내용을 알려 주시기 바랍니다.\r\n(" + Path.Combine(Dir, "crash.txt") + " 에도 저장됨)\r\n\r\n" + msg, NAME, MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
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

    // 1.6.3 커맨드 키 (아란 ↓↓+공격 등, 유저 2026-12-31): 키 이름을 ">" 로 이어 저장 — 예: "Down>Down>Ctrl"
    //   키 사이 ComboGap(ms) 안에 차례대로 누르면 그 버프가 시작. 맥판과 같은 형식
    public const int ComboGap = 600;
    public static bool IsCombo(string name) { return name != null && name.IndexOf('>') >= 0; }
    public static string[] Steps(string name) { return (name ?? "").Split(new[] { '>' }, StringSplitOptions.RemoveEmptyEntries); }
    /// 버프 키로 쓸 수 있는지 (커맨드면 키 하나하나)
    public static bool Valid(string name)
    {
        bool c, a, sh; int vk;
        if (!IsCombo(name)) return Parse(name, out c, out a, out sh, out vk);
        var st = Steps(name);
        if (st.Length < 2) return false;
        foreach (var x in st) if (!Parse(x, out c, out a, out sh, out vk)) return false;
        return true;
    }

    // 화면에 보일 이름 (저장 이름과 거의 같고, 몇 개만 알아보기 쉽게)
    public static string Pretty(string name)
    {
        if (string.IsNullOrEmpty(name)) return "(없음)";
        if (IsCombo(name)) { var st = Steps(name); var o = new string[st.Length]; for (int i = 0; i < st.Length; i++) o[i] = Pretty(st[i]); return string.Join(" + ", o); }
        if (name == "Down") return "↓"; if (name == "Up") return "↑"; if (name == "Left") return "←"; if (name == "Right") return "→";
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
    public bool Off;                   // 1.6.3 상태 창 ON/OFF 를 끈 동안 (유저 2026-12-31)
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
    [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public int l, t, r, b; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    /// 이 프로그램 창이 앞에 있고 글자 칸(버프 이름·초 등)을 고치는 중이 아닐 때 — 시험용으로 버프 키가 먹게 (유저 2026-12-31)
    static bool SelfFrontNotTyping(IntPtr fg)
    {
        uint pid; uint tid = GetWindowThreadProcessId(fg, out pid);
        if (pid != (uint)SelfPid) return false;
        var gi = new GUITHREADINFO { cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)) };
        if (!GetGUIThreadInfo(tid, ref gi) || gi.hwndFocus == IntPtr.Zero) return true;
        var cn = new StringBuilder(128); GetClassName(gi.hwndFocus, cn, 128);
        return cn.ToString().ToUpperInvariant().IndexOf("EDIT") < 0;
    }

    bool GameInFront()
    {
        IntPtr fg = GetForegroundWindow();
        if (SelfFrontNotTyping(fg)) { lastFg = IntPtr.Zero; return true; }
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

    static readonly int SelfPid = System.Diagnostics.Process.GetCurrentProcess().Id;
    static bool IsGame(IntPtr fg, out string pn)
    {
        pn = "";
        try
        {
            uint pid; GetWindowThreadProcessId(fg, out pid);
            if (pid == (uint)SelfPid) return false;   // 이 프로그램 창(설정 등)은 게임이 아님 — 이름에 maple 이 들어가서 잘못 잡히던 것 (유저 2026-12-31)
            IntPtr ph = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION (Process.GetProcessById 보다 훨씬 빠름 — 훅 안에서 부름)
            if (ph != IntPtr.Zero) { var pb = new StringBuilder(520); int len = pb.Capacity; if (QueryFullProcessImageName(ph, 0, pb, ref len)) pn = Path.GetFileName(pb.ToString()).ToLowerInvariant(); CloseHandle(ph); }
            var sb = new StringBuilder(256); GetWindowText(fg, sb, 256);
            string title = sb.ToString().ToLowerInvariant();
            // 프로그램 이름으로만 봄 (유저 2026-12-31 ‘claude.exe 도 잡힘’): 창 제목에 ‘메이플’이 들어간 브라우저·채팅 창이 게임으로 잡히던 것
            //   메이플스토리 월드 = msw.exe (MapleStoryWorlds…), 원격 플레이 Parsec 창(parsecd.exe)은 그대로 게임으로 봄 (유저 2026-11-30)
            if (pn != "") return pn == "msw.exe" || pn.StartsWith("msw") || pn.Contains("maplestoryworlds") || pn == "parsecd.exe" || pn.StartsWith("parsec");
            // 프로그램 이름을 못 읽었을 때만(보호된 프로세스) 창 제목으로 — 게임 창 제목 그대로일 때
            return title.StartsWith("maplestory worlds") || title.StartsWith("메이플스토리 월드") || title.StartsWith("mapleland") || title.StartsWith("메이플랜드");
        }
        catch { return false; }
    }

    IntPtr Hook(int code, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (code >= 0 && !Paused && !Off)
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
                        if (vk == 0x0D) { if (!injected && here && !SelfFrontNotTyping(GetForegroundWindow())) EnterKey(); }   // 이 프로그램 창의 Enter 는 채팅으로 안 셈   // Enter: 게임 채팅창 열기/보내기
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

    // 1.6.3 커맨드 키용: 최근 누른 키와 시각
    readonly int[] histVk = new int[8], histAt = new int[8]; int histN;
    void Match(int vk)
    {
        int now = Environment.TickCount;
        if (histN == 8) { Array.Copy(histVk, 1, histVk, 0, 7); Array.Copy(histAt, 1, histAt, 0, 7); histN = 7; }
        histVk[histN] = vk; histAt[histN] = now; histN++;
        bool c = (GetAsyncKeyState(0x11) & 0x8000) != 0, a = (GetAsyncKeyState(0x12) & 0x8000) != 0, sh = (GetAsyncKeyState(0x10) & 0x8000) != 0;
        for (int i = 0; i < Buffs.Count; i++)
        {
            if (!BuffKeys.IsCombo(Buffs[i].Key)) continue;
            var st = BuffKeys.Steps(Buffs[i].Key);
            if (st.Length < 2 || st.Length > histN) continue;
            bool ok = true;
            for (int j = 0; j < st.Length && ok; j++)
            {
                int h = histN - st.Length + j;
                bool xc, xa, xs; int xvk;
                if (!BuffKeys.Parse(st[j], out xc, out xa, out xs, out xvk) || xvk != histVk[h]) ok = false;
                else if (j > 0 && unchecked(histAt[h] - histAt[h - 1]) > BuffKeys.ComboGap) ok = false;
            }
            if (ok) { histN = 0; OnKey(i); }
        }
        for (int i = 0; i < Buffs.Count; i++)
        {
            bool bc, ba, bs; int bvk;
            if (BuffKeys.IsCombo(Buffs[i].Key)) continue;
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
    public int X = -1, Y = -1;    // 오버레이 위치 (둘 다 -1 = 화면 오른쪽 위 · 다른 모니터는 음수일 수 있음)
    public bool Dark;   // 1.6.3: 설정·상태 창을 어두운 화면으로 (기본은 사이트처럼 밝게)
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
                else if (k == "dark") c.Dark = v == "1";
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
            sb.AppendLine("# 메랜99 단축키 - 버프 타이머 설정 (프로그램에서 고치시기 바랍니다)");
            sb.AppendLine("enabled=" + (Enabled ? "1" : "0"));
            sb.AppendLine("sound=" + (Sound ? "1" : "0"));
            sb.AppendLine("gameonly=" + (GameOnly ? "1" : "0"));
            sb.AppendLine("voice=" + (Voice ? "1" : "0"));
            sb.AppendLine("partyview=" + (PartyView ? "1" : "0"));
            sb.AppendLine("opacity=" + Opacity);
            sb.AppendLine("pos=" + X + "," + Y);
            sb.AppendLine("chatkeys=" + (ChatKeys ?? "").Replace("\r", "").Replace("\n", ""));
            sb.AppendLine("alerts=" + (AlertOn ? "1" : "0"));
            sb.AppendLine("dark=" + (Dark ? "1" : "0"));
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
class AlertItem
{
    public string Text, Kind, Link; public DateTime At;
    public string Dm, Apply;   // 자리 알림: 작성자 디스코드 번호 · 내 지원 문구 (Ctrl+Shift+D 로 DM 창 열기)
    public int Life;   // 떠 있는 초 (0 = 기본 AlertOverlay.ShowSec) — 미리 보기는 짧게 (유저 2026-12-31 ‘너무 오래 떠 있어’)
    public int Sec { get { return Life > 0 ? Life : AlertOverlay.ShowSec; } }
    public int Left { get { return Math.Max(0, (int)Math.Ceiling(Sec - (DateTime.Now - At).TotalSeconds)); } }
}

class AlertOverlay : Form
{
    public readonly List<AlertItem> Items = new List<AlertItem>();
    public BuffConfig Cfg;
    public bool MoveMode;
    public Action OnMoved;
    public const int ShowSec = 20;
    static readonly Color KEY = Color.FromArgb(1, 2, 3);
    readonly Font big = new Font("Malgun Gothic", 10.5f, FontStyle.Bold), small = new Font("Malgun Gothic", 8.5f, FontStyle.Bold);
    const int W = 340, Gap = 6;
    /// 카드 높이: 글자 크기(배율)에 맞춰 잼 — 화면 배율이 크면 글자가 잘리던 것
    int CardH(Graphics g, AlertItem a)
    {
        int head = TextRenderer.MeasureText(g, "메", small).Height;
        int body = TextRenderer.MeasureText(g, a.Text, big, new Size(W - 3 - 24, 1000), TextFormatFlags.WordBreak).Height;
        return 10 + head + 4 + Math.Min(body, TextRenderer.MeasureText(g, "메\n메", big).Height) + 10;
    }
    List<AlertItem> Shown()
    {
        var list = new List<AlertItem>(Items);
        list.Reverse();   // 새 알림이 맨 위
        if (MoveMode && list.Count == 0) list.Add(new AlertItem { Kind = "applied", Text = "끌어서 옮기시기 바랍니다 — 파티 신청·자리 알림이 여기 뜹니다", At = DateTime.Now });
        return list;
    }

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
        Cfg.AX = Left; Cfg.AY = Top; if (Cfg.AX == -1 && Cfg.AY == -1) Cfg.AX = 0;   // (-1,-1)은 ‘안 정함’ 표시라 피함
        if (OnMoved != null) OnMoved();
    }

    // 최대 2장 · 새 카드가 위에서 들어오며 아래 카드를 밀어냄 (유저 2026-12-31 ‘실시간으로 하나씩 밀어가면서 · 최대 2개’)
    public const int MaxCards = 2;
    DateTime animAt = DateTime.MinValue; int animShift;
    readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer { Interval = 15 };
    public const int OldKeepSec = 3;   // 새 알림이 오면 먼저 와 있던 알림은 3초 뒤 사라짐 (유저 2026-12-31 ‘뒤 알림이 오면 첫 알림은 자동으로 사라지게’)
    public void Add(AlertItem a)
    {
        DateTime now = DateTime.Now;
        foreach (var o in Items)
            if ((o.Sec - (now - o.At).TotalSeconds) > OldKeepSec) o.At = now.AddSeconds(OldKeepSec - o.Sec);
        Items.Add(a);
        while (Items.Count > MaxCards) Items.RemoveAt(0);
        using (var g = CreateGraphics()) animShift = CardH(g, a) + Gap;
        animAt = DateTime.Now;
        anim.Tick -= AnimTick; anim.Tick += AnimTick; anim.Start();
        Refresh2();
    }
    void AnimTick(object s, EventArgs e) { if ((DateTime.Now - animAt).TotalMilliseconds > 320) anim.Stop(); Invalidate(); }
    float AnimOffset()
    {
        double t = (DateTime.Now - animAt).TotalMilliseconds / 300.0;
        if (t >= 1) return 0;
        double ease = 1 - Math.Pow(1 - t, 3);   // 처음엔 빠르게, 끝은 천천히
        return (float)(-(1 - ease) * animShift);
    }

    /// 지난 알림 빼고 크기·위치 맞추고 보이기/숨기기 (UI 스레드, 1초마다 불림)
    public void Refresh2()
    {
        DateTime now = DateTime.Now;
        Items.RemoveAll(delegate(AlertItem a) { return (now - a.At).TotalSeconds > a.Sec; });
        int rows = MoveMode && Items.Count == 0 ? 1 : Items.Count;
        if (rows == 0) { if (Visible) Hide(); return; }
        var wa = Screen.PrimaryScreen.WorkingArea;
        // 다른 모니터(주 모니터 왼쪽·위쪽은 좌표가 음수)로 옮겨도 그대로 — 예전엔 음수를 ‘안 정함’으로 봐서 주 모니터로 돌아갔음 (유저 2026-12-31)
        bool set = !(Cfg.AX == -1 && Cfg.AY == -1);
        int x = set ? Cfg.AX : wa.Left + (wa.Width - W) / 2, y = set ? Cfg.AY : wa.Top + 60;
        bool on = false;
        foreach (var sc in Screen.AllScreens) if (sc.WorkingArea.Contains(x + 10, y + 10)) on = true;
        if (!on) { x = wa.Left + (wa.Width - W) / 2; y = wa.Top + 60; }
        int h = 2;
        using (var g = CreateGraphics()) foreach (var a in Shown()) h += CardH(g, a) + Gap;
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
        var list = Shown();
        float y = 1 + (MoveMode ? 0 : AnimOffset());
        var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
        foreach (var a in list)
        {
            bool mine = a.Kind == "applied" || a.Kind == "accepted" || a.Kind == "invited" || a.Kind == "invite_ok" || a.Kind == "left" || a.Kind == "withdrawn";
            bool bad = a.Kind == "rejected" || a.Kind == "kicked" || a.Kind == "disbanded" || a.Kind == "invite_no";
            Color edge = bad ? Color.FromArgb(255, 110, 90) : mine ? Color.FromArgb(111, 230, 150) : Color.FromArgb(90, 170, 255);
            int ch = CardH(g, a);
            var card = new RectangleF(1, y, W - 3, ch);
            using (var path = Round(card, 10))
            using (var b = new SolidBrush(Color.FromArgb(23, 29, 38)))
            using (var pen = new Pen(edge, 2)) { g.FillPath(b, path); g.DrawPath(pen, path); }
            string head = a.Kind.StartsWith("watch") ? "메랜99 자리 알림" : a.Kind == "pool" || a.Kind.StartsWith("invite") ? "메랜99 인력소" : "메랜99 내 파티";
            if (a.Dm != null) head += "  ·  Ctrl+Shift+D 작성자 DM";
            int hh = TextRenderer.MeasureText(g, "메", small).Height;
            TextRenderer.DrawText(g, head, small, new Point((int)card.X + 12, (int)card.Y + 9), edge, TextFormatFlags.NoPadding);
            if (!MoveMode)   // 남은 초 (오른쪽 위)
                TextRenderer.DrawText(g, a.Left + "초", small, new Rectangle((int)card.X, (int)card.Y + 9, (int)card.Width - 12, hh), Color.FromArgb(150, 160, 175), TextFormatFlags.Right | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, a.Text, big, new Rectangle((int)card.X + 12, (int)card.Y + 9 + hh + 4, (int)card.Width - 24, ch - hh - 22),
                Color.FromArgb(242, 244, 247), TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            y += ch + Gap;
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
        Cfg.X = Left; Cfg.Y = Top; if (Cfg.X == -1 && Cfg.Y == -1) Cfg.X = 0;   // (-1,-1)은 ‘안 정함’ 표시라 피함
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
        // 다른 모니터(주 모니터 왼쪽·위쪽은 좌표가 음수)로 옮겨도 그대로 (유저 2026-12-31 ‘주 모니터로 자꾸 고정됨’)
        bool set = !(Cfg.X == -1 && Cfg.Y == -1);
        int x = set ? Cfg.X : wa.Right - W - 20;
        int y = set ? Cfg.Y : wa.Top + 120;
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
            rows.Add(new RunningBuff { Buff = new Buff { Name = "끌어서 옮기시기 바랍니다", Seconds = 100 }, End = now.AddSeconds(75) });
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
// ====================================================================== 1.6.3 새 디자인 (유저 2026-12-30 ‘UI 세련되게’): 어두운 화면 · 초록 포인트 (메랜99 사이트와 같은 색)
static class Theme
{
    // 1.6.3 (유저 2026-12-31 ‘너무 클로드 같다’): 메랜99 사이트 색 — 밝은 화면 + 주황 포인트 (설정에서 어두운 화면으로 바꿀 수 있음)
    public static bool IsDark;
    public static Color Bg, Side, Card, Card2, Line, Text, Sub, Dim, Accent, AccentInk, AccentSoft, AccentText, Good, GoodSoft, Quiet,
        Warn, Bad, Info, Field, KeyEdge, Sel;
    static Color H(int rgb) { return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
    static Theme() { Init(false); }
    public static void Init(bool dark)
    {
        IsDark = dark;
        if (!dark)
        {
            Bg = H(0xFFFFFF); Side = H(0xF2F4F7); Card = H(0xF6F7F9); Card2 = H(0xFFFFFF); Line = H(0xDCE1E8);
            Text = H(0x18202C); Sub = H(0x566070); Dim = H(0x8A93A0);
            Accent = H(0xB4500A); AccentInk = H(0xFFFFFF); AccentSoft = H(0xFDEFE3); AccentText = H(0x9A4408);
            Good = H(0x22774A); GoodSoft = H(0xE3F3EA); Quiet = H(0xECEFF3);
            Warn = H(0x8A5A00); Bad = H(0xA3322A); Info = H(0x1A5E98); Field = H(0xFFFFFF); KeyEdge = H(0xC3CAD4); Sel = H(0xFDF6F0);
        }
        else
        {
            Bg = H(0x1A2029); Side = H(0x12161D); Card = H(0x222A35); Card2 = H(0x222A35); Line = H(0x333D4B);
            Text = H(0xE7ECF2); Sub = H(0x8C97A6); Dim = H(0x6B7686);
            Accent = H(0xE0762A); AccentInk = H(0xFFFFFF); AccentSoft = H(0x3A2516); AccentText = H(0xF5A46A);
            Good = H(0x6FD39A); GoodSoft = H(0x173326); Quiet = H(0x2A323E);
            Warn = H(0xF5B85C); Bad = H(0xFF7B6B); Info = H(0x6FB2FF); Field = H(0x12161D); KeyEdge = H(0x3A4453); Sel = H(0x2A2620);
        }
    }
    /// 지금 색 목록 (테마를 바꿀 때 예전 색 → 새 색으로 바꾸려고)
    public static Color[] Palette()
    {
        return new[] { Bg, Side, Card, Card2, Line, Text, Sub, Dim, Accent, AccentInk, AccentSoft, AccentText, Good, GoodSoft, Quiet, Warn, Bad, Info, Field, KeyEdge, Sel };
    }
    /// 이미 만든 창의 색을 새 테마로 (예전 테마 색이던 곳만 바꿈)
    public static void Recolor(Control c, Color[] from)
    {
        var to = Palette();
        Func<Color, Color> map = delegate(Color x)
        {
            for (int i = 0; i < from.Length; i++) if (from[i].ToArgb() == x.ToArgb()) return to[i];
            return x;
        };
        c.BackColor = c.BackColor.A == 0 ? c.BackColor : map(c.BackColor); c.ForeColor = map(c.ForeColor);
        foreach (Control k in c.Controls) Recolor(k, from);
        c.Invalidate(true);
    }
    static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }
    /// 이미 열린 창의 제목 줄 색도 바로
    public static void TitleNow(Form f)
    {
        if (!f.IsHandleCreated) return;
        try { int on = IsDark ? 1 : 0; if (DwmSetWindowAttribute(f.Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref on, 4); } catch { }
        // 윈도우 11: 제목 줄 바탕·글자·테두리를 테마 색으로 (유저 2026-12-31 ‘제목표시줄도 ui 변경’) — 윈도우 10은 밝게/어둡게만 바뀜
        try
        {
            int cap = ColorRef(Side), txt = ColorRef(Text), brd = ColorRef(Line);
            DwmSetWindowAttribute(f.Handle, 35, ref cap, 4);   // DWMWA_CAPTION_COLOR
            DwmSetWindowAttribute(f.Handle, 36, ref txt, 4);   // DWMWA_TEXT_COLOR
            DwmSetWindowAttribute(f.Handle, 34, ref brd, 4);   // DWMWA_BORDER_COLOR
        }
        catch { }
    }
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    /// 같은 글꼴은 하나만 만들어 같이 씀 (그릴 때마다 새로 만들지 않게)
    public static Font F(float size, bool bold = false)
    {
        string k = size + (bold ? "b" : "");
        Font f; if (!fonts.TryGetValue(k, out f)) { f = new Font("Malgun Gothic", size, bold ? FontStyle.Bold : FontStyle.Regular); fonts[k] = f; }
        return f;
    }
    public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    public static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = Math.Max(1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    /// 예전 상태 글자색(진한 초록·주황 …)을 어두운 화면에서 잘 보이는 색으로
    public static Color Lift(Color c)
    {
        int v = c.ToArgb();
        if (v == Color.ForestGreen.ToArgb() || v == Color.Green.ToArgb() || v == Color.SeaGreen.ToArgb()) return Good;
        if (v == Color.DarkOrange.ToArgb() || v == Color.Orange.ToArgb() || v == Color.Chocolate.ToArgb()) return Warn;
        if (v == Color.SteelBlue.ToArgb() || v == Color.RoyalBlue.ToArgb() || v == Color.DodgerBlue.ToArgb()) return Info;
        if (v == Color.Firebrick.ToArgb() || v == Color.Red.ToArgb() || v == Color.Crimson.ToArgb() || v == Color.DarkRed.ToArgb()) return Bad;
        if (v == Color.DimGray.ToArgb() || v == Color.Gray.ToArgb() || v == Color.DarkGray.ToArgb()) return Sub;
        if (v == Color.Black.ToArgb() || v == SystemColors.ControlText.ToArgb()) return Text;
        return c;
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    /// 윈도우 10·11 제목 줄도 어둡게
    public static void DarkTitle(Form f)
    {
        f.HandleCreated += delegate { TitleNow(f); };
    }
    // 로고: ‘메랜99 단축키’를 주아(Jua, © Woowahan Brothers, SIL Open Font License 1.1) 글꼴로 미리 그린 그림 (사이트 제목과 같은 글꼴)
    //   글꼴을 넣는 대신 그림으로 — 어느 PC에서나 똑같이 보이게. 밝게/어둡게 두 장
    const string LOGO_LIGHT = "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";
    const string LOGO_DARK = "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";
    public static Image LogoImage()
    {
        try { using (var ms = new MemoryStream(Convert.FromBase64String(IsDark ? LOGO_DARK : LOGO_LIGHT))) return new Bitmap(ms); }
        catch { return null; }
    }

    public static Label L(string text, float size, bool bold, Color color)
    {
        return new Label { Text = text, AutoSize = true, Font = F(size, bold), ForeColor = color };
    }
    public static Label Title(string text, int x, int y) { var l = L(text, 16f, true, Text); l.Location = new Point(x, y); return l; }
    public static Label Desc(string text, int x, int y, int w, int h)
    {
        return new Label { Text = text, AutoSize = false, Location = new Point(x, y), Size = new Size(w, h), Font = F(9.5f), ForeColor = Sub };
    }
    /// 설정 한 줄 = 둥근 카드 (제목 · 설명 · 오른쪽 버튼/스위치)
    public static Card Option(Control page, int y, string title, string sub, params Control[] right)
    {
        var card = new Card { Location = new Point(28, y), Size = new Size(784, 68) };
        var t = L(title, 10.5f, true, Text); t.Location = new Point(18, sub == null ? 23 : 13); card.Controls.Add(t);
        if (sub != null) { var s = L(sub, 9f, false, Sub); s.Location = new Point(18, 38); card.Controls.Add(s); }
        int x = card.Width - 16;
        for (int i = right.Length - 1; i >= 0; i--) { var c = right[i]; x -= c.Width; c.Location = new Point(x, (card.Height - c.Height) / 2); card.Controls.Add(c); x -= 8; }
        page.Controls.Add(card); return card;
    }
    /// 기본 버튼(대화 상자용)을 어두운 색으로
    public static void Style(Button b, bool primary)
    {
        b.FlatStyle = FlatStyle.Flat; b.Cursor = Cursors.Hand;
        b.BackColor = primary ? Accent : Card2; b.ForeColor = primary ? AccentInk : Text;
        b.FlatAppearance.BorderColor = primary ? Accent : Line;
        b.FlatAppearance.MouseOverBackColor = Mix(b.BackColor, Color.White, .08f);
        b.FlatAppearance.MouseDownBackColor = Mix(b.BackColor, Color.Black, .1f);
    }
    public static void Style(Form f)
    {
        f.BackColor = Bg; f.ForeColor = Text; DarkTitle(f);
    }
}

/// 둥근 카드 배경
/// 창 오른쪽 위 버튼 (최소화 · 닫기) — 테마 색 (유저 2026-12-31 ‘제목 표시줄도 세련되게’)
class WinBtns : Control
{
    readonly bool min; int hover = -1;
    public Action OnClose;
    public const int BW = 46, BH = 34;
    public WinBtns(bool min)
    {
        this.min = min;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent; Size = new Size(BW * (min ? 2 : 1), BH);
    }
    int Hit(int x) { int i = x / BW; return min ? i : (i == 0 ? 1 : -1); }   // 0 = 최소화, 1 = 닫기
    protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.X); if (h != hover) { hover = h; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        var f = FindForm(); if (f == null) return;
        int h = Hit(e.X);
        if (h == 0) f.WindowState = FormWindowState.Minimized;
        else if (h == 1) { if (OnClose != null) OnClose(); else f.Close(); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        int n = min ? 2 : 1;
        for (int i = 0; i < n; i++)
        {
            int kind = min ? i : 1; var r = new Rectangle(i * BW, 0, BW, BH);
            bool hv = hover == kind;
            if (hv) using (var b = new SolidBrush(kind == 1 ? Color.FromArgb(196, 43, 28) : Theme.Quiet)) g.FillRectangle(b, r);
            Color c = hv && kind == 1 ? Color.White : Theme.Sub;
            int cx = r.X + BW / 2, cy = BH / 2;
            using (var pen = new Pen(c, 1.3f))
            {
                if (kind == 0) g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
                else { g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5); g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5); }
            }
        }
    }
}

/// 테두리 없는 창 꾸미기: 제목 줄 없이 테마 색 머리 + 오른쪽 위 버튼, 머리를 끌면 창이 움직임, 윈도우 11은 둥근 모서리
static class Chrome
{
    const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    /// 끌어서 창 옮기기 (머리 · 그 안의 글자 · 로고)
    public static void Drag(Control c)
    {
        c.MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var f = c.FindForm(); if (f == null) return;
            Win.ReleaseCapture(); Win.SendMessage(f.Handle, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
        };
    }
    /// 제목 줄 왼쪽: 프로그램 아이콘 + 창 제목 (유저 2026-12-31 ‘제목은 보여야지’)
    public static Control[] Title(Icon icon, string text, int y)
    {
        var pb = new PictureBox { Location = new Point(14, y + 1), Size = new Size(18, 18), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        try { if (icon != null) pb.Image = new Icon(icon, 32, 32).ToBitmap(); } catch { }
        var t = new Label { Text = text, AutoSize = true, Location = new Point(38, y + 1), Font = Theme.F(9.5f), ForeColor = Theme.Text, BackColor = Color.Transparent };
        Drag(pb); Drag(t);
        return new Control[] { pb, t };
    }
    public static void Round(Form f)
    {
        f.HandleCreated += delegate { try { int v = 2; DwmSetWindowAttribute(f.Handle, 33, ref v, 4); } catch { } };   // DWMWA_WINDOW_CORNER_PREFERENCE = ROUND
    }
    /// 대화 상자용: 위에 제목 줄(제목 글자 + 닫기)을 붙이고 원래 내용은 그만큼 아래로
    public static Panel Apply(Form f, string title, bool min)
    {
        const int H = 40;
        f.FormBorderStyle = FormBorderStyle.None;
        foreach (Control c in f.Controls) if (c.Dock == DockStyle.None) c.Top += H;
        f.ClientSize = new Size(f.ClientSize.Width, f.ClientSize.Height + H);
        var bar = new Panel { Location = new Point(0, 0), Size = new Size(f.ClientSize.Width, H), BackColor = Theme.Side };
        var wb = new WinBtns(min) { Location = new Point(f.ClientSize.Width - (min ? 2 : 1) * WinBtns.BW, 3) };
        bar.Controls.AddRange(Title(f.Icon, title + " - " + Program.NAME, 9)); bar.Controls.Add(wb);
        bar.Controls.Add(new Label { Location = new Point(0, H - 1), Size = new Size(f.ClientSize.Width, 1), BackColor = Theme.Line });
        Drag(bar);
        f.Controls.Add(bar); bar.BringToFront();
        Round(f);
        return bar;
    }
}

/// 캐릭터 고르기: 이름 알약을 나란히 (드롭다운 대신 — 유저 2026-12-31 ‘캐릭터 선택 UI 구림’)
class CharStrip : Control
{
    public readonly List<string> Names = new List<string>();
    public int Sel; public Action<int> OnPick;
    readonly List<Rectangle> rects = new List<Rectangle>(); int hover = -1;
    public CharStrip()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent; Cursor = Cursors.Hand;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        rects.Clear(); int x = 0;
        int maxw = Names.Count > 0 ? Math.Max(70, (Width - 6 * (Names.Count - 1)) / Names.Count) : Width;
        for (int i = 0; i < Names.Count; i++)
        {
            bool on = i == Sel; var f = Theme.F(9.5f, on);
            int w = Math.Min(maxw, Math.Min(170, TextRenderer.MeasureText(g, Names[i], f).Width + 28));
            var r = new Rectangle(x, 0, w, Height - 1); rects.Add(r); x += w + 6;
            Color bg = on ? Theme.AccentSoft : hover == i ? Theme.Mix(Theme.Quiet, Theme.Line, 0.5f) : Theme.Quiet;
            using (var p = Theme.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), (r.Height - 1) / 2f))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                if (on) using (var pen = new Pen(Theme.Accent, 1.5f)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Names[i], f, r, on ? Theme.AccentText : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
    int Hit(Point pt) { for (int i = 0; i < rects.Count; i++) if (rects[i].Contains(pt)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0 && h != Sel && OnPick != null) OnPick(h); }
}

/// 테마 색 슬라이더 (윈도우 기본 TrackBar 대신 — 유저 2026-12-31 ‘투명도 UI 변경’)
class Slider : Control
{
    public int Minimum = 0, Maximum = 100;
    int val; bool drag, hover;
    public event EventHandler ValueChanged, Scroll;
    public int Value
    {
        get { return val; }
        set { int v = Math.Max(Minimum, Math.Min(Maximum, value)); if (v == val) return; val = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
    }
    public Slider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.Transparent; Cursor = Cursors.Hand; TabStop = true;
    }
    const int K = 18;   // 손잡이 지름
    float X(int v) { return K / 2f + (Width - K) * (v - Minimum) / (float)Math.Max(1, Maximum - Minimum); }
    void SetFrom(int x) { Value = Minimum + (int)Math.Round((x - K / 2f) * (Maximum - Minimum) / Math.Max(1f, Width - K)); if (Scroll != null) Scroll(this, EventArgs.Empty); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        float cy = Height / 2f, x = X(val);
        using (var p = Theme.Round(new RectangleF(K / 2f, cy - 3, Width - K, 6), 3)) using (var b = new SolidBrush(Theme.Quiet)) g.FillPath(b, p);
        using (var p = Theme.Round(new RectangleF(K / 2f, cy - 3, Math.Max(6, x - K / 2f), 6), 3)) using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
        float k = drag || hover ? K + 2 : K;
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x - k / 2, cy - k / 2, k, k);
        using (var pen = new Pen(Theme.Accent, 2.5f)) g.DrawEllipse(pen, x - k / 2 + 1, cy - k / 2 + 1, k - 2, k - 2);
    }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); drag = true; Capture = true; SetFrom(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { if (drag) SetFrom(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { drag = false; Capture = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Value += e.Delta > 0 ? 5 : -5; if (Scroll != null) Scroll(this, EventArgs.Empty); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) { Value -= 1; if (Scroll != null) Scroll(this, EventArgs.Empty); }
        else if (e.KeyCode == Keys.Right) { Value += 1; if (Scroll != null) Scroll(this, EventArgs.Empty); }
        base.OnKeyDown(e);
    }
}

/// 글자 입력 칸 (유저 2026-12-31 ‘입력칸 UI 구림’): 둥근 테두리, 누르고 있으면 주황 테두리, 비었을 때 회색 안내 글
class FieldBox : Panel
{
    public readonly TextBox Box;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
    public FieldBox(TextBox tb, string hint)
    {
        Box = tb;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Location = tb.Location; Size = new Size(tb.Width, Math.Max(32, tb.Height + 4)); BackColor = Theme.Field; Cursor = Cursors.IBeam;
        tb.BorderStyle = BorderStyle.None; tb.BackColor = Theme.Field; tb.ForeColor = Theme.Text;
        tb.Location = new Point(10, (Height - tb.PreferredHeight) / 2); tb.Width = Width - 20; tb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(tb);
        tb.GotFocus += delegate { Invalidate(); }; tb.LostFocus += delegate { Invalidate(); };
        Click += delegate { tb.Focus(); };
        if (!string.IsNullOrEmpty(hint)) tb.HandleCreated += delegate { try { SendMessage(tb.Handle, 0x1501, new IntPtr(1), hint); } catch { } };   // EM_SETCUEBANNER
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias;
        bool f = Box.Focused;
        using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8))
        {
            using (var b = new SolidBrush(Theme.Field)) g.FillPath(b, p);
            using (var pen = new Pen(f ? Theme.Accent : Theme.Line, f ? 1.6f : 1f)) g.DrawPath(pen, p);
        }
    }
}

/// 고르기 버튼 (드롭다운 대신): 누르면 테마 색 메뉴가 열림
class PickBtn : FlatBtn
{
    public readonly List<string> Items = new List<string>();
    int sel; public Action OnChanged;
    public int SelectedIndex { get { return sel; } set { sel = value; Text = (sel >= 0 && sel < Items.Count ? Items[sel] : "") + "  ▾"; Invalidate(); } }
    public string SelectedItem { get { return sel >= 0 && sel < Items.Count ? Items[sel] : null; } }
    public PickBtn() : base("", false) { }
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        var m = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), Font = Theme.F(9.5f), BackColor = Theme.Card, ForeColor = Theme.Text, MaximumSize = new Size(260, 520) };
        for (int i = 0; i < Items.Count; i++)
        {
            int k = i; var it = new ToolStripMenuItem(Items[i]) { Checked = i == sel, ForeColor = Theme.Text };
            it.Click += delegate { SelectedIndex = k; if (OnChanged != null) OnChanged(); };
            m.Items.Add(it);
        }
        m.Show(this, new Point(0, Height + 2));
    }
}

/// 테두리 없는 창 + 그림자 (대화 상자에 씀)
class ChromeForm : Form
{
    protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } }   // CS_DROPSHADOW
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Theme.Line)) e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);   // 윈도우 10 용 얇은 테두리
    }
}

class Card : Panel
{
    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), 10)) using (var b = new SolidBrush(BackColor)) g.FillPath(b, p);
    }
}

/// 둥근 버튼 (초록 = 주 버튼)
/// 얇은 세로 스크롤 막대 (테마 색) — Content 전체 높이, View 보이는 높이, Value 위에서부터 내린 만큼
class ThinScroll : Control
{
    public int Content = 1, View = 1;
    int val; public int Value { get { return val; } set { val = Math.Max(0, Math.Min(Math.Max(0, Content - View), value)); Invalidate(); } }
    public Action Scrolled;
    int dragY = -1, dragVal;
    public ThinScroll()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent; Cursor = Cursors.Hand;
    }
    Rectangle Thumb()
    {
        if (Content <= View) return Rectangle.Empty;
        int h = Math.Max(24, Height * View / Content), y = (Height - h) * Value / Math.Max(1, Content - View);
        return new Rectangle(1, y, Width - 2, h);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Theme.Round(new RectangleF(1, 0, Width - 2, Height - 1), (Width - 2) / 2f)) using (var b = new SolidBrush(Theme.Quiet)) g.FillPath(b, p);
        var t = Thumb(); if (t.IsEmpty) return;
        using (var p = Theme.Round(t, (Width - 2) / 2f)) using (var b = new SolidBrush(dragY >= 0 ? Theme.Accent : Theme.Dim)) g.FillPath(b, p);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        var t = Thumb(); if (t.IsEmpty) return;
        if (!t.Contains(e.Location)) { Value += e.Y < t.Top ? -View : View; if (Scrolled != null) Scrolled(); }
        dragY = e.Y; dragVal = Value; Capture = true; Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragY < 0) return;
        var t = Thumb(); int track = Math.Max(1, Height - t.Height);
        Value = dragVal + (e.Y - dragY) * (Content - View) / track; if (Scrolled != null) Scrolled();
    }
    protected override void OnMouseUp(MouseEventArgs e) { dragY = -1; Capture = false; Invalidate(); }
}

class FlatBtn : Control
{
    public bool Primary;
    bool hover, down;
    public FlatBtn(string text, bool primary)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Text = text; Primary = primary; Cursor = Cursors.Hand; BackColor = Color.Transparent; Size = new Size(110, 34);
        Font = Theme.F(9.5f, primary);
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        Color bg = Primary ? Theme.Accent : Theme.Card2, fg = Primary ? Theme.AccentInk : Theme.Text;
        if (!Enabled) { bg = Theme.Card; fg = Theme.Dim; }
        else if (down) bg = Theme.Mix(bg, Color.Black, .12f);
        else if (hover) bg = Theme.Mix(bg, Theme.IsDark || Primary ? Color.White : Color.Black, Primary ? .1f : .04f);
        using (var p = Theme.Round(new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f), 8))
        {
            using (var b = new SolidBrush(bg)) g.FillPath(b, p);
            if (!Primary) using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

/// 켜고 끄는 스위치 (CheckBox 그대로 — Checked · CheckedChanged 같음)
class Toggle : CheckBox
{
    public Toggle()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AutoSize = false; Size = new Size(46, 26); Cursor = Cursors.Hand; Text = "";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(1, 1, Width - 3, Height - 3);
        Color track = !Enabled ? Theme.Quiet : Checked ? Theme.Accent : (Theme.IsDark ? Color.FromArgb(60, 69, 84) : Color.FromArgb(203, 210, 219));
        using (var p = Theme.Round(r, r.Height / 2)) using (var b = new SolidBrush(track)) g.FillPath(b, p);
        float d = r.Height - 6, x = Checked ? r.Right - d - 3 : r.X + 3;
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + 3, d, d);
    }
}

/// 위쪽 탭 한 칸 (1.6.3: 왼쪽 메뉴 → 위쪽 탭, 사이트처럼)
class NavItem : Control
{
    bool sel, hover;
    public bool Selected { get { return sel; } set { sel = value; Invalidate(); } }
    public NavItem(string text)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Text = text; Cursor = Cursors.Hand;
    }
    public void Fire() { OnClick(EventArgs.Empty); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Theme.Side); g.SmoothingMode = SmoothingMode.AntiAlias;
        if (sel)
        {
            using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height + 12), 10)) using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p);
            using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, 0, Height - 3, Width, 3);
        }
        TextRenderer.DrawText(g, Text, Theme.F(10.5f, true), new Rectangle(0, 0, Width, Height - 2), sel ? Theme.Accent : hover ? Theme.Text : Theme.Sub,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

/// 탭 줄 전체를 컨트롤 하나로 그림 (탭마다 따로 그리면 탭 밑에 줄·자국이 남던 것 — 유저 2026-12-31 ‘줄 문제’ 여러 번)
class TabStrip : Control
{
    public readonly List<NavItem> Items = new List<NavItem>();
    readonly List<Rectangle> rects = new List<Rectangle>();
    int hover = -1;
    public TabStrip()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }
    void Measure(Graphics g)
    {
        rects.Clear(); int x = 18;
        foreach (var n in Items) { int w = TextRenderer.MeasureText(g, n.Text, Theme.F(10.5f, true)).Width + 34; rects.Add(new Rectangle(x, 0, w, Height)); x += w + 2; }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Theme.Side); g.SmoothingMode = SmoothingMode.AntiAlias;
        Measure(g);
        using (var b = new SolidBrush(Theme.Line)) g.FillRectangle(b, 0, Height - 1, Width, 1);   // 아래 줄 (탭 화면과 나눔)
        for (int i = 0; i < Items.Count; i++)
        {
            var r = rects[i]; bool sel = Items[i].Selected;
            if (sel)
            {
                using (var p = Theme.Round(new RectangleF(r.X, 4, r.Width, Height + 8), 10)) using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p);
                using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, r.X, Height - 3, r.Width, 3);
            }
            TextRenderer.DrawText(g, Items[i].Text, Theme.F(10.5f, true), new Rectangle(r.X, 4, r.Width, Height - 6), sel ? Theme.Accent : hover == i ? Theme.Text : Theme.Sub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
    int Hit(Point pt) { for (int i = 0; i < rects.Count; i++) if (rects[i].Contains(pt)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0) { Items[h].Fire(); Invalidate(); } base.OnMouseClick(e); }
    public void Select(int i) { if (i >= 0 && i < Items.Count) { Items[i].Fire(); Invalidate(); } }
}

/// 로고 (미리 그린 주아 글꼴 그림 · 없으면 굵은 글자)
class LogoText : Control
{
    readonly Image img;
    public LogoText(string text, float size)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Text = text; BackColor = Color.Transparent; img = Theme.LogoImage();
        int h = (int)(size * 1.45f);
        Size = img != null ? new Size(img.Width * h / img.Height + 2, h + 2) : new Size(260, h + 2);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (img != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(img, 0, 1, Width - 2, Height - 2); }
        else TextRenderer.DrawText(g, Text, Theme.F(16f, true), ClientRectangle, Theme.Accent, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}

/// 상태 점
class Dot : Control
{
    public Dot() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(Color.FromArgb(60, Theme.Good))) e.Graphics.FillEllipse(b, 0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Theme.Good)) e.Graphics.FillEllipse(b, 3, 3, Width - 7, Height - 7);
    }
}

/// 예전 코드가 넣는 글자색(ForestGreen 등)을 어두운 화면용으로 바꿔 보여 주는 Label
class LiftLabel : Label
{
    public override Color ForeColor { get { return base.ForeColor; } set { base.ForeColor = Theme.Lift(value); } }
}

/// 메뉴(상태 창 · 트레이)도 어둡게
class DarkMenuColors : ProfessionalColorTable
{
    public override Color MenuStripGradientBegin { get { return Theme.Side; } }
    public override Color MenuStripGradientEnd { get { return Theme.Side; } }
    public override Color MenuItemSelected { get { return Theme.Card2; } }
    public override Color MenuItemSelectedGradientBegin { get { return Theme.Card2; } }
    public override Color MenuItemSelectedGradientEnd { get { return Theme.Card2; } }
    public override Color MenuItemPressedGradientBegin { get { return Theme.Card; } }
    public override Color MenuItemPressedGradientMiddle { get { return Theme.Card; } }
    public override Color MenuItemPressedGradientEnd { get { return Theme.Card; } }
    public override Color MenuItemBorder { get { return Theme.Line; } }
    public override Color MenuBorder { get { return Theme.Line; } }
    public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
    public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
    public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
    public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
    public override Color SeparatorDark { get { return Theme.Line; } }
    public override Color SeparatorLight { get { return Theme.Card; } }
    public override Color CheckBackground { get { return Theme.Card2; } }
    public override Color CheckSelectedBackground { get { return Theme.Card2; } }
    public override Color CheckPressedBackground { get { return Theme.Card2; } }
}
class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkMenuColors()) { RoundedEdges = false; }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Dim; base.OnRenderItemText(e); }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Theme.Sub; base.OnRenderArrow(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, "✓", Theme.F(10f, true), e.ImageRectangle, Theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

class BuffSettingsForm : ChromeForm
{
    readonly BuffConfig cfg;
    readonly DataGridView grid = new DataGridView();
    readonly CheckBox enabled = new Toggle(), gameOnly = new Toggle(), partyView = new Toggle();   // 1.6.3 스위치 모양
    readonly Slider opacity = new Slider();
    readonly FlatBtn moveBtn = new FlatBtn("위치 옮기기", false);
    readonly TextBox chatKeys = new TextBox();   // 1.6.2 채팅 여는 키
    public Action<bool> OnAlertMove;    // 1.6.3 알림 창 위치 옮기기
    public Action<bool> OnParty;        // 1.6.3 파티 기능 켜기 (바로 적용 · 트레이 메뉴와 같은 설정)
    public Action OnAlertTest;          // 1.6.3 알림 창 미리 보기 (유저 2026-12-31)
    public Action<bool> OnDark;         // 1.6.3 테마 화이트/블랙 (바로 저장, 설정 창은 새 색으로 다시 열림)
    // 1.6.3 사냥터 자리 알림 (유저 2026-12-31): 사이트와 같은 설정을 프로그램에서 보고 고침
    readonly Panel watchList = new Panel();
    readonly ThinScroll watchBar = new ThinScroll();
    const int WATCH_ROW = 38;
    void WatchWheel(object s, MouseEventArgs e) { watchBar.Value -= e.Delta / 120 * WATCH_ROW; LayoutWatch(); }
    void LayoutWatch()
    {
        int i = 0;
        foreach (Control c in watchList.Controls) { c.Top = i * WATCH_ROW - watchBar.Value; i++; }
        watchBar.Invalidate();
    }
    // 사냥터 추가 칸: 설정 창을 오른쪽으로 늘려서 붙임 (유저 2026-12-31)
    WatchAddPanel addPanel;
    void OpenAddPanel()
    {
        if (addPanel != null) { addPanel.FocusSearch(); return; }
        var f = new WatchAddPanel(watchAreas, watchSeats, ClientSize.Height) { Location = new Point(ClientSize.Width, 0) };
        addPanel = f;
        f.OnOk = delegate
        {
            string body = "{\"area\":" + J(f.Area) + ",\"seats\":[" + string.Join(",", f.Seats.ConvertAll(J).ToArray()) + "],\"sizes\":[" + string.Join(",", f.Sizes.ConvertAll(J).ToArray()) + "],\"kinds\":[" + string.Join(",", f.Kinds.ConvertAll(J).ToArray()) + "]}";
            CloseAddPanel();
            WatchCall("/api/keys/watch/add", body, "‘" + f.Area + "’ 알림을 켰습니다");
        };
        f.OnCancel = CloseAddPanel;
        SuspendLayout();
        ClientSize = new Size(ClientSize.Width + WatchAddPanel.W, ClientSize.Height);
        Controls.Add(f); f.BringToFront();
        ResumeLayout();
        // 화면 밖으로 나가면 왼쪽으로 당김
        var wa = Screen.FromControl(this).WorkingArea;
        if (Right > wa.Right) Left = Math.Max(wa.Left, wa.Right - Width);
        f.FocusSearch();
    }
    void CloseAddPanel()
    {
        if (addPanel == null) return;
        var f = addPanel; addPanel = null;
        SuspendLayout();
        Controls.Remove(f);
        ClientSize = new Size(ClientSize.Width - WatchAddPanel.W, ClientSize.Height);
        ResumeLayout();
        f.Dispose();
    }
    void HookWheel(Control c) { c.MouseWheel += WatchWheel; foreach (Control k in c.Controls) HookWheel(k); }
    readonly Toggle watchOn = new Toggle();
    readonly Label watchMsg = new Label();
    readonly List<string[]> watchAreas = new List<string[]>();
    readonly List<string> watchSeats = new List<string>();
    bool watchLoading, watchLoaded;
    bool alertMoving;
    readonly ComboBox charBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };   // 1.6.0 캐릭터 프리셋 (화면에는 안 붙이고 고른 번호만 씀)
    readonly CharStrip charStrip = new CharStrip();
    readonly FlatBtn charDel = new FlatBtn("삭제", false);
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
    readonly List<string> capSeq = new List<string>();   // 1.6.3 커맨드 키: 0.7초 안에 이어서 누른 키들 (아란 ↓↓+공격)
    System.Windows.Forms.Timer capTimer;

    public BuffSettingsForm(BuffConfig c, Icon icon)
    {
        cfg = c;
        Text = "설정 - 메랜99 단축키";
        Icon = icon; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.None; MaximizeBox = false;
        Chrome.Round(this);
        // 1.6.3 사이트 디자인 (유저 2026-12-31): 위 = 로고 · 화면 색 · 탭, 가운데 = 탭 화면, 아래 = 저장/닫기
        const int TOP = 84, PAGE_H = 544;   // 위 = 테마 · 창 버튼 한 줄(36) + 탭(48) — 로고 글자는 뺌 (유저 2026-12-31)
        ClientSize = new Size(840, TOP + PAGE_H + 72); Font = Theme.F(9.5f); KeyPreview = true;
        Theme.Style(this);
        var head = new Panel { Location = new Point(0, 0), Size = new Size(840, TOP), BackColor = Theme.Side };
        // 테마 선택 (유저 2026-12-31 ‘테마 선택 블랙 화이트’) — 누르면 바로 저장하고 모든 창에 적용
        var wbtn = new WinBtns(true) { Location = new Point(840 - 2 * WinBtns.BW, 0) };
        var white = new FlatBtn("화이트", !cfg.Dark) { Location = new Point(840 - 2 * WinBtns.BW - 12 - 132, 4), Size = new Size(64, 28) };
        var black = new FlatBtn("블랙", cfg.Dark) { Location = new Point(840 - 2 * WinBtns.BW - 12 - 64, 4), Size = new Size(64, 28) };
        var themeLbl = Theme.L("테마", 9f, true, Theme.Sub); themeLbl.Location = new Point(white.Left - 8 - themeLbl.PreferredWidth, 10);
        var capt = Chrome.Title(icon, "설정 - 메랜99 단축키", 8);
        white.Click += delegate { if (cfg.Dark) { cfg.Dark = false; if (OnDark != null) OnDark(false); } };
        black.Click += delegate { if (!cfg.Dark) { cfg.Dark = true; if (OnDark != null) OnDark(true); } };
        head.Controls.AddRange(capt); head.Controls.AddRange(new Control[] { themeLbl, white, black, wbtn });
        Chrome.Drag(head); Chrome.Drag(themeLbl);
        var pages = new List<Panel>(); var navs = new List<NavItem>();
        string[] names = { "버프 타이머", "버프 창 설정", "파티 · 알림", "채팅 키", "도움말" };   // 유저 2026-12-31 ‘작은 창 → 버프 창 설정’
        var strip = new TabStrip { Location = new Point(0, TOP - 48), Size = new Size(840, 48), BackColor = Theme.Side };
        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            pages.Add(new Panel { Location = new Point(0, TOP), Size = new Size(840, PAGE_H), BackColor = Theme.Bg, Visible = i == 0 });
            var n = new NavItem(names[i]) { Selected = i == 0 };   // 그리기는 TabStrip 이 함 (클릭만 받음)
            n.Click += delegate
            {
                SuspendLayout();
                for (int k = 0; k < pages.Count; k++) { pages[k].Visible = k == idx; navs[k].Selected = k == idx; }
                ResumeLayout();
                // 탭을 오가면 표 위·탭 밑에 예전 화면 자국이 남던 것 (유저 2026-12-31, 두 번) → 창 전체를 새로 그림
                Invalidate(true); Update();
            };
            navs.Add(n); strip.Items.Add(n);
        }
        head.Controls.Add(strip);
        var tip = new ToolTip();

        // ---------------------------------------------------------------- 버프 타이머
        var pb = pages[0];
        pb.Controls.Add(Theme.Desc("‘단축키’ 칸을 누르고 게임 버프 키(A, Shift, 1 …)를 그대로 누르시기 바랍니다. ‘보기’·‘소리’ 칸은 누를 때마다 바뀝니다.\n" +
            "‘유지(초)’: 이 시간보다 많이 남았을 때 다시 누르면 시간을 그대로 둡니다 (예: 홀리심볼 다시 줄 때) · 0이면 늘 처음부터.", 28, 62, 784, 46));
        charStrip.Location = new Point(28, 125); charStrip.Size = new Size(352, 32);
        charStrip.OnPick = delegate(int i) { charBox.SelectedIndex = i; };
        var charAdd = new FlatBtn("+ 캐릭터", false) { Location = new Point(388, 124), Size = new Size(84, 34) };
        var charRen = new FlatBtn("이름", false) { Location = new Point(478, 124), Size = new Size(60, 34) };
        charDel.Location = new Point(544, 124); charDel.Size = new Size(56, 34);
        tip.SetToolTip(charRen, "지금 캐릭터 이름 바꾸기"); tip.SetToolTip(charDel, "지금 캐릭터 지우기");
        enabled.Location = new Point(766, 128); enabled.Checked = cfg.Enabled;
        var enLbl = Theme.L("버프 타이머 켜기", 10f, true, Theme.Text); enLbl.Location = new Point(756 - enLbl.PreferredWidth, 131);
        tip.SetToolTip(enabled, "켜 두면 사이트를 닫아도 프로그램이 계속 켜져 있습니다"); tip.SetToolTip(enLbl, "켜 두면 사이트를 닫아도 프로그램이 계속 켜져 있습니다");
        gameOnly.Location = new Point(28, 168); gameOnly.Checked = cfg.GameOnly;
        var goLbl = Theme.L("게임 창이 앞에 있을 때만 반응 (다른 프로그램·게임 채팅 중(Enter)엔 무시)", 9.5f, false, Theme.Sub); goLbl.Location = new Point(84, 171);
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
            if (MessageBox.Show(this, "‘" + cfg.CharName + "’ 캐릭터를 지우시겠습니까?\n이 캐릭터의 버프 목록(" + grid.Rows.Count + "개)도 같이 지워집니다.", Program.NAME,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            EndCapture(false);
            cfg.RemoveChar(); ReloadGrid();   // 지울 캐릭터의 표는 검사하지 않음
            cfg.Enabled = enabled.Checked; cfg.GameOnly = gameOnly.Checked; cfg.PartyView = partyView.Checked; cfg.Opacity = opacity.Value;
            if (OnSaved != null) OnSaved(cfg);
        };

        grid.Location = new Point(28, 208); grid.Size = new Size(784, 308);
        grid.AllowUserToAddRows = false; grid.AllowUserToResizeRows = false; grid.AllowUserToResizeColumns = false; grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect; grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BorderStyle = BorderStyle.None; grid.BackgroundColor = Theme.Bg; grid.GridColor = Theme.Line;
        try { typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(grid, true, null); } catch { }   // 깜빡임·자국 줄이기
        grid.VisibleChanged += delegate { if (grid.Visible) grid.Invalidate(); };
        grid.CellBorderStyle = DataGridViewCellBorderStyle.None;   // 줄은 PaintCell 에서 직접 (윈도우에서 세로줄이 보이던 것)
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; grid.ColumnHeadersHeight = 34;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Bg; grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Dim;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Bg; grid.ColumnHeadersDefaultCellStyle.Font = Theme.F(9f);
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle.BackColor = Theme.Card; grid.DefaultCellStyle.ForeColor = Theme.Text; grid.DefaultCellStyle.Font = Theme.F(10f);
        grid.DefaultCellStyle.SelectionBackColor = Theme.Sel; grid.DefaultCellStyle.SelectionForeColor = Theme.Text;
        grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.RowTemplate.Height = 50;
        grid.Columns.Add(new DataGridViewImageColumn { Name = "icon", HeaderText = "", Width = 56, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom,
            DefaultCellStyle = { NullValue = null, Padding = new Padding(10, 7, 6, 7) } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "iconid", Visible = false });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", HeaderText = "버프 이름", FillWeight = 24, MaxInputLength = 30,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft, Font = Theme.F(10.5f, true) } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "sec", HeaderText = "지속(초)", FillWeight = 10 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cool", HeaderText = "쿨타임(초)", FillWeight = 11 });
        grid.Columns.Add(new DataGridViewButtonColumn { Name = "key", HeaderText = "단축키", FillWeight = 17, FlatStyle = FlatStyle.Flat,
            DefaultCellStyle = { BackColor = Theme.Card, SelectionBackColor = Theme.Sel, ForeColor = Theme.Text, SelectionForeColor = Theme.Text } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "keyraw", Visible = false });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "warn", HeaderText = "미리 알림", FillWeight = 10 });
        // 1.6.0 (유저 2026-12-17 ‘홀리심볼 못 받은 사람한테 다시 주면 시간이 초기화됨’): 다시 눌러도 이만큼 넘게 남았으면 시간 그대로 (0 = 늘 처음부터)
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "hold", HeaderText = "유지(초)", FillWeight = 11,
            ToolTipText = "버프가 이 시간(초)보다 많이 남았을 때 다시 누르면 시간을 그대로 둡니다 (예: 홀리심볼 보충). 0 = 다시 누르면 늘 처음부터" });
        // 버프마다 나만 볼지 / 파티원과 같이 볼지 (같이 보기 = 사이트 파티 타이머 ‘파티 버프’에도 뜸) — 1.6.3: 누를 때마다 바뀜
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "share", HeaderText = "보기", FillWeight = 15, ReadOnly = true });
        // 1.5.8 (유저 2026-12-07 ‘특정 버프는 소리 끄고 보기만’): 끄면 작은 창에만 보이고 음성 알림 없음
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "sound", HeaderText = "소리", FillWeight = 9, ReadOnly = true });
        foreach (DataGridViewColumn col in grid.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
        grid.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        grid.CellClick += delegate(object s, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string cn = grid.Columns[e.ColumnIndex].Name; var r = grid.Rows[e.RowIndex];
            if (cn == "key") StartCapture(r);
            else if (cn == "share") r.Cells["share"].Value = (r.Cells["share"].Value as string) == SHARE_PARTY ? SHARE_ME : SHARE_PARTY;
            else if (cn == "sound") r.Cells["sound"].Value = !(r.Cells["sound"].Value is bool && (bool)r.Cells["sound"].Value);
        };
        grid.CellPainting += PaintCell;
        grid.RowPrePaint += delegate(object s2, DataGridViewRowPrePaintEventArgs re)
        {
            var rb = new Rectangle(0, re.RowBounds.Top, grid.ClientSize.Width, re.RowBounds.Height);
            using (var bg = new SolidBrush(Theme.Card)) re.Graphics.FillRectangle(bg, rb);
            using (var ln = new Pen(Theme.Line)) re.Graphics.DrawLine(ln, rb.Left, rb.Bottom - 1, rb.Right, rb.Bottom - 1);
            re.PaintParts &= ~(DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Focus);
        };
        grid.CurrentCellChanged += delegate { grid.Invalidate(); };
        grid.GotFocus += delegate { grid.Invalidate(); }; grid.LostFocus += delegate { grid.Invalidate(); };
        foreach (var b in cfg.Buffs) AddRow(b);

        var pick = new FlatBtn("+ 버프 목록에서 추가", true) { Location = new Point(28, 530), Size = new Size(176, 36) };
        var add = new FlatBtn("직접 추가", false) { Location = new Point(212, 530), Size = new Size(100, 36) };
        var del = new FlatBtn("선택 삭제", false) { Location = new Point(318, 530), Size = new Size(100, 36) };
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
        add.Click += delegate
        {
            var r = AddRow(new Buff { Name = "새 버프", Seconds = 200, Key = "", Warn = 10, Share = true });
            grid.CurrentCell = r.Cells["name"]; grid.BeginEdit(true);
        };
        del.Click += delegate { if (grid.CurrentCell != null) grid.Rows.RemoveAt(grid.CurrentCell.RowIndex); };
        pb.Controls.AddRange(new Control[] { charStrip, charAdd, charRen, charDel, enLbl, enabled, gameOnly, goLbl, grid, pick, add, del });

        // ---------------------------------------------------------------- 작은 창
        var pl = pages[1];
        pl.Controls.Add(Theme.Desc("게임을 ‘창 모드’(또는 창 모드 전체화면)로 켜야 버프 창이 게임 위에 보입니다.", 28, 70, 784, 24));
        opacity.Minimum = 30; opacity.Maximum = 100; opacity.Value = cfg.Opacity;
        opacity.Size = new Size(260, 30);
        // % 직접 입력 (유저 2026-12-31): 30~100, Enter 또는 칸을 벗어나면 적용 · 막대와 서로 맞춰짐
        var opTxt = new TextBox { Text = cfg.Opacity.ToString(), Size = new Size(58, 28), TextAlign = HorizontalAlignment.Right, MaxLength = 3, Font = Theme.F(10.5f) };
        var opPct = new Label { Text = "%", AutoSize = false, Size = new Size(18, 26), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Sub, Font = Theme.F(10f), BackColor = Color.Transparent };
        Action opApply = delegate
        {
            int n; if (!int.TryParse(opTxt.Text.Trim().TrimEnd('%'), out n)) { opTxt.Text = opacity.Value.ToString(); return; }
            n = Math.Max(30, Math.Min(100, n)); opTxt.Text = n.ToString();
            if (opacity.Value != n) opacity.Value = n;
        };
        opTxt.KeyPress += delegate(object s2, KeyPressEventArgs ke) { if (ke.KeyChar == '\r') { opApply(); ke.Handled = true; } else if (!char.IsDigit(ke.KeyChar) && ke.KeyChar != '\b') ke.Handled = true; };
        opTxt.Leave += delegate { opApply(); };
        opacity.ValueChanged += delegate { cfg.Opacity = opacity.Value; if (opTxt.Text != opacity.Value.ToString() && !opTxt.Focused) opTxt.Text = opacity.Value.ToString(); if (OnLook != null) OnLook(); };
        opacity.Scroll += delegate { opTxt.Text = opacity.Value.ToString(); };
        Theme.Option(pl, 110, "투명도", null, opacity, new FieldBox(opTxt, null), opPct);
        moveBtn.Text = "위치 옮기기"; moveBtn.Size = new Size(110, 34);
        var test = new FlatBtn("미리 보기 (10초)", false) { Size = new Size(130, 34) };
        moveBtn.Click += delegate
        {
            bool on = moveBtn.Text == "위치 옮기기";
            moveBtn.Text = on ? "옮기기 끝" : "위치 옮기기";
            if (OnMoveMode != null) OnMoveMode(on);
        };
        test.Click += delegate { if (OnTest != null) OnTest(); };
        Theme.Option(pl, 186, "위치", null, moveBtn, test);
        partyView.Checked = cfg.PartyView;
        Theme.Option(pl, 262, "파티 타이머 · 다른 파티원 버프도 같이 보기", null, partyView);
        // 파티원 버프 보기엔 사이트 연결이 필요해서 바로 밑에도 (유저 2026-12-31)
        var link2 = LinkCtl();
        Theme.Option(pl, 338, "사이트와 연결", null, link2);

        // ---------------------------------------------------------------- 파티 · 알림 (파티 기능은 바로 적용 — 트레이 메뉴와 같은 설정)
        var pp = pages[2];
        pp.Controls.Add(Theme.Desc("이 화면의 설정은 저장을 누르지 않아도 바로 적용됩니다.", 28, 70, 784, 24));
        var partyOn = new Toggle { Checked = cfg.AlertOn };
        var aMove = new FlatBtn("옮기기", false) { Size = new Size(96, 34) };
        var aTest = new FlatBtn("미리 보기", false) { Size = new Size(96, 34) };
        aTest.Click += delegate { if (OnAlertTest != null) OnAlertTest(); };
        var aWatch = new FlatBtn("열기 ↗", false) { Size = new Size(96, 34) };
        var link = LinkCtl();
        aMove.Enabled = aTest.Enabled = partyOn.Checked;
        partyOn.CheckedChanged += delegate
        {
            cfg.AlertOn = partyOn.Checked;
            aMove.Enabled = aTest.Enabled = partyOn.Checked;
            if (!partyOn.Checked && alertMoving) { alertMoving = false; aMove.Text = "옮기기"; if (OnAlertMove != null) OnAlertMove(false); }
            if (OnParty != null) OnParty(cfg.AlertOn);
        };
        aMove.Click += delegate { alertMoving = !alertMoving; aMove.Text = alertMoving ? "다 옮김" : "옮기기"; if (OnAlertMove != null) OnAlertMove(alertMoving); };
        aWatch.Click += delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#me-watch"); } catch { } };   // 내 정보의 자리 알림으로 (유저 2026-12-31)

        Theme.Option(pp, 110, "파티 기능 켜기", null, partyOn);
        Theme.Option(pp, 186, "알림 창", null, aMove, aTest);
        // 사냥터 · 자리 알림: 켜진 알림 목록 · 끄기 · 추가 (사이트 자리 알림과 같은 설정)
        var wc = new Card { Location = new Point(28, 262), Size = new Size(784, 228) };
        var wt = Theme.L("사냥터 · 자리 알림", 10.5f, true, Theme.Text); wt.Location = new Point(18, 13);
        var ws = Theme.L("사이트 · 디코 DM 과 같은 설정", 9f, false, Theme.Sub); ws.Location = new Point(18, 38);
        watchOn.Location = new Point(784 - 16 - watchOn.Width, 20); watchOn.Enabled = false;
        // 목록은 직접 스크롤 (윈도우 기본 흰 스크롤바가 테마와 안 맞아서 — 유저 2026-12-31): 휠 · 오른쪽 얇은 막대 끌기
        watchList.Location = new Point(18, 66); watchList.Size = new Size(736, 112); watchList.AutoScroll = false; watchList.BackColor = Theme.Card;
        watchBar.Location = new Point(18 + 736 + 4, 66); watchBar.Size = new Size(8, 112);
        watchBar.Scrolled = delegate { LayoutWatch(); };
        watchList.MouseWheel += WatchWheel;
        var wAdd = new FlatBtn("+ 사냥터 추가", true) { Location = new Point(18, 184), Size = new Size(130, 32) };
        aWatch.Text = "사이트에서 자세히 ↗"; aWatch.Location = new Point(154, 184); aWatch.Size = new Size(150, 32); aWatch.Enabled = true;
        watchMsg.AutoSize = false; watchMsg.Location = new Point(314, 184); watchMsg.Size = new Size(454, 32); watchMsg.TextAlign = ContentAlignment.MiddleLeft;
        watchMsg.ForeColor = Theme.Sub; watchMsg.Font = Theme.F(9f);
        wc.Controls.AddRange(new Control[] { wt, ws, watchOn, watchList, watchBar, wAdd, aWatch, watchMsg });
        pp.Controls.Add(wc);
        watchOn.CheckedChanged += delegate
        {
            if (watchLoading) return;
            bool on = watchOn.Checked;
            WatchCall("/api/keys/watch/on", "{\"on\":" + (on ? "true" : "false") + "}", on ? "자리 알림을 받습니다" : "자리 알림을 멈췄습니다 (목록은 그대로)");
        };
        wAdd.Click += delegate
        {
            if (watchAreas.Count == 0) { LoadWatch(); return; }
            OpenAddPanel();
        };
        navs[2].Click += delegate { if (!watchLoaded) LoadWatch(); };
        Theme.Option(pp, 500, "사이트와 연결", null, link);

        // ---------------------------------------------------------------- 채팅 키
        var pc = pages[3];
        pc.Controls.Add(Theme.Desc("모두·파티·친구·길드·원정대에게 채팅을 단축키로 바로 여는 경우, 그 키를 적어 두면\nEnter 를 칠 때까지 버프 키를 무시합니다 (채팅 글자를 버프로 잘못 세지 않게).", 28, 58, 784, 42));
        // 1.6.2 (유저 2026-12-18 ‘모두·파티·친구·길드·원정대에게 채팅은 설정한 키로 바로 채팅에 들어가서 우리가 모름’ — 끝내는 건 Enter)
        chatKeys.Size = new Size(220, 28); chatKeys.Text = cfg.ChatKeys ?? ""; chatKeys.Font = Theme.F(10.5f);
        Theme.Option(pc, 110, "채팅 여는 키", "예: F1, F2 · 쉼표로 여러 개 · Enter·Esc·F7·F8·F9 는 안 됩니다", new FieldBox(chatKeys, "예: F1, F2"));

        // ---------------------------------------------------------------- 도움말
        var ph = pages[4];
        ph.Controls.Add(Theme.Desc(
            "• 버프 타이머: 게임에서 버프 키를 누르면 남은 시간이 게임 위 작은 창에 뜹니다. 끝나기 전에 음성으로 알려 줍니다.\n" +
            "• 파티 타이머: 사이트의 파티 타이머 화면이 열려 있을 때 F9 전체 시작 · F8 전체 정지 · F7 전체 초기화.\n" +
            "• 파티 기능: 켜면 내 파티 신청 · 자리 알림이 게임 위에 뜹니다.\n\n" +
            "이 프로그램은 키를 감지만 하고 그대로 게임에 전달합니다. 키를 막거나 대신 보내지 않습니다.\n" +
            "소스는 GitHub 에 공개돼 있습니다.", 28, 64, 784, 150));
        var gh = new FlatBtn("사용 설명 (GitHub) ↗", false) { Location = new Point(28, 226), Size = new Size(170, 36) };
        var site = new FlatBtn("메랜99 열기 ↗", false) { Location = new Point(206, 226), Size = new Size(130, 36) };
        gh.Click += delegate { try { System.Diagnostics.Process.Start("https://github.com/mapleland99/MapleSquadKeys#readme"); } catch { } };
        site.Click += delegate { try { System.Diagnostics.Process.Start(Program.SITE); } catch { } };
        ph.Controls.AddRange(new Control[] { gh, site });

        // ---------------------------------------------------------------- 아래: 저장 · 닫기
        var foot = new Panel { Location = new Point(0, TOP + PAGE_H), Size = new Size(840, 72), BackColor = Theme.Bg };
        foot.Controls.Add(new Label { Location = new Point(28, 0), Size = new Size(784, 1), BackColor = Theme.Line });
        var fh = Theme.L("바꾼 내용은 ‘저장’을 눌러야 적용됩니다 (파티 · 알림은 바로 적용) · v" + Application.ProductVersion, 9f, false, Theme.Dim); fh.Location = new Point(28, 28);
        var close = new FlatBtn("닫기", false) { Location = new Point(612, 18), Size = new Size(96, 38) };
        var save = new FlatBtn("저장", true) { Location = new Point(716, 18), Size = new Size(96, 38) };
        save.Click += delegate { if (Collect()) { if (OnSaved != null) OnSaved(cfg); MessageBox.Show(this, "저장했습니다.", Program.NAME); } };
        close.Click += delegate { Close(); };
        foot.Controls.AddRange(new Control[] { fh, close, save });

        // 탭 화면 안에서는 제목이 없어졌으니 내용을 위로 (예전 자리에서 40 px)
        foreach (var p in pages) foreach (Control ctl in p.Controls) ctl.Top -= 40;
        Controls.Add(head);
        foreach (var p in pages) Controls.Add(p);
        Controls.Add(foot);
        FillChars();
    }

    // 1.6.3 표의 단축키 · 보기 · 소리 칸을 직접 그림 (키보드 모양 · 둥근 표시)
    void PaintCell(object s, DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex < 0) return;
        // 모든 칸의 바탕·선을 직접 칠함: 칸마다 색·세로줄이 달라 보이던 것 (유저 2026-12-31 ‘테두리 문제’)
        //   선택한 줄은 줄 전체를 같은 색으로, 줄 사이에는 가로줄만
        // 바탕·줄은 RowPrePaint 가 줄 전체에 한 번에 칠함 (칸마다 칠하면 윈도우에서 칸 사이 세로 틈이 보였음 — 유저 2026-12-31 ‘테두리’ 여러 번)
        //   여기서는 같은 색으로 한 번 더 덮어서 칸 안 예전 그림만 지움
        if (e.RowIndex < 0) using (var bg = new SolidBrush(Theme.Bg)) e.Graphics.FillRectangle(bg, e.CellBounds);
        else
        {
            using (var bg = new SolidBrush(Theme.Card)) e.Graphics.FillRectangle(bg, Rectangle.Inflate(e.CellBounds, 1, 0));
            using (var ln = new Pen(Theme.Line)) e.Graphics.DrawLine(ln, e.CellBounds.Left - 1, e.CellBounds.Bottom - 1, e.CellBounds.Right + 1, e.CellBounds.Bottom - 1);
        }
        if (e.RowIndex >= 0 && e.ColumnIndex == 0 && grid.CurrentCell != null && grid.CurrentCell.RowIndex == e.RowIndex)
            using (var ab = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(ab, e.CellBounds.Left, e.CellBounds.Top + 8, 3, e.CellBounds.Height - 17);   // 고른 줄 (‘선택 삭제’ 대상)
        string cn = grid.Columns[e.ColumnIndex].Name;
        if (e.RowIndex < 0)
        {
            TextRenderer.DrawText(e.Graphics, Convert.ToString(e.Value), Theme.F(9f), e.CellBounds, Theme.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            e.Handled = true; return;
        }
        if (cn != "key" && cn != "share" && cn != "sound")
        {
            e.PaintContent(e.CellBounds);   // 글자·아이콘만 (바탕은 위에서 칠함)
            e.Handled = true; return;
        }
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var row = grid.Rows[e.RowIndex]; Rectangle cb = e.CellBounds;
        const TextFormatFlags C = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        if (cn == "key")
        {
            bool cap = capRow == row, none = string.IsNullOrEmpty(row.Cells["keyraw"].Value as string);
            string show = cap ? (capSeq.Count > 0 ? BuffKeys.Pretty(string.Join(">", capSeq.ToArray())) + " …" : "키를 누르시기 바랍니다 (Esc)") : none ? "눌러서 정하기" : Convert.ToString(row.Cells["key"].Value);
            Font font = cap || none ? Theme.F(8.5f) : Theme.F(10f, true);
            int w = Math.Min(cb.Width - 12, Math.Max(58, TextRenderer.MeasureText(show, font).Width + 22)), h = 32;
            var r = new Rectangle(cb.X + (cb.Width - w) / 2, cb.Y + (cb.Height - h) / 2, w, h);
            using (var p = Theme.Round(r, 7))
            {
                using (var b = new SolidBrush(Theme.Field)) g.FillPath(b, p);
                using (var pen = new Pen(cap ? Theme.Warn : none ? Theme.Line : Theme.KeyEdge, cap ? 2f : 1f)) g.DrawPath(pen, p);
            }
            if (!cap && !none) using (var pen = new Pen(Theme.KeyEdge, 3f)) g.DrawLine(pen, r.X + 5, r.Bottom - 1, r.Right - 5, r.Bottom - 1);
            TextRenderer.DrawText(g, show, font, r, cap ? Theme.Warn : none ? Theme.Dim : Theme.Text, C);
        }
        else
        {
            bool on = cn == "share" ? (row.Cells["share"].Value as string) == SHARE_PARTY : (row.Cells["sound"].Value is bool && (bool)row.Cells["sound"].Value);
            string show = cn == "share" ? (on ? "파티원과 같이" : "나만 보기") : (on ? "소리" : "무음");
            Font font = Theme.F(9f, on);
            int w = Math.Min(cb.Width - 10, TextRenderer.MeasureText(show, font).Width + 24), h = 28;
            var r = new Rectangle(cb.X + (cb.Width - w) / 2, cb.Y + (cb.Height - h) / 2, w, h);
            Color cbg = !on ? Theme.Quiet : cn == "share" ? Theme.AccentSoft : Theme.GoodSoft, cfg2 = !on ? Theme.Sub : cn == "share" ? Theme.AccentText : Theme.Good;
            using (var p = Theme.Round(r, h / 2f)) using (var b = new SolidBrush(cbg)) g.FillPath(b, p);
            TextRenderer.DrawText(g, show, font, r, cfg2, C);
        }
        e.Handled = true;
    }

    // ---- 1.6.3 사냥터 자리 알림 (서버: /api/keys/watch …) ----
    static string J(string v)
    {
        var sb = new StringBuilder("\"");
        foreach (char ch in v ?? "") { if (ch == '"' || ch == '\\') sb.Append('\\').Append(ch); else if (ch < ' ') sb.Append(' '); else sb.Append(ch); }
        return sb.Append('"').ToString();
    }
    static string Detail(string res)
    {
        var m = Regex.Match(res ?? "", "\"detail\"\\s*:\\s*\"([^\"]*)\"");
        return m.Success ? Regex.Unescape(m.Groups[1].Value) : "";
    }
    /// 사이트와 연결: 이미 연결돼 있으면 버튼 대신 ‘동기화 완료’ (유저 2026-12-31) — 눌러서 다시 연결할 수는 있음
    Control LinkCtl()
    {
        bool linked = !string.IsNullOrEmpty(Program.LoadToken());
        Control c;
        if (linked)
        {
            c = new Label { Text = "✓ 동기화 완료", AutoSize = false, Size = new Size(130, 34), TextAlign = ContentAlignment.MiddleRight,
                Font = Theme.F(10f, true), ForeColor = Theme.Good, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            new ToolTip().SetToolTip(c, "사이트와 연결돼 있습니다. 다시 연결하려면 누르시기 바랍니다");
        }
        else c = new FlatBtn("연결 ↗", false) { Size = new Size(96, 34) };
        c.Click += delegate { if (OnLink != null) OnLink(); };
        return c;
    }
    void WatchMsg(string t, bool bad) { watchMsg.Text = t; watchMsg.ForeColor = bad ? Theme.Bad : Theme.Sub; }

    void LoadWatch()
    {
        string tok = Program.LoadToken();
        if (string.IsNullOrEmpty(tok)) { WatchMsg("사이트와 연결해야 볼 수 있습니다 (아래 ‘연결’)", true); return; }
        WatchMsg("불러오는 중…", false);
        ThreadPool.QueueUserWorkItem(delegate
        {
            int code; string res = KeysApp.Call("GET", "/api/keys/watch", null, tok, out code);
            try { BeginInvoke((Action)delegate { FillWatch(code, res); }); } catch { }
        });
    }

    void FillWatch(int code, string res)
    {
        if (IsDisposed) return;
        if (code != 200 || res == null)
        {
            WatchMsg(code == 401 ? "사이트와 다시 연결해 주시기 바랍니다 (아래 ‘연결’)" : "불러오지 못했습니다 — 잠시 뒤 다시 열어 주시기 바랍니다" + (Detail(res) != "" ? " (" + Detail(res) + ")" : ""), true);
            return;
        }
        watchLoading = true; watchLoaded = true;
        watchList.SuspendLayout();
        foreach (Control c in watchList.Controls) c.Dispose();
        watchList.Controls.Clear(); watchAreas.Clear(); watchSeats.Clear();
        int n = 0;
        foreach (string raw in res.Split('\n'))
        {
            var p = raw.TrimEnd('\r').Split('\t');
            if (p[0] == "ON" && p.Length >= 2) { watchOn.Checked = p[1] == "1"; watchOn.Enabled = true; }
            else if (p[0] == "S" && p.Length >= 2) watchSeats.Add(p[1]);
            else if (p[0] == "A" && p.Length >= 3) watchAreas.Add(new[] { p[1], p[2], p.Length >= 4 ? p[3] : "" });
            else if (p[0] == "W" && p.Length >= 5)
            {
                int idx; if (!int.TryParse(p[1], out idx)) continue;
                string area = p[2], what = area;
                if (p[3] != "") what += "  ·  " + p[3].Replace(",", ", ");
                else what += "  ·  아무 자리나";
                if (p[4] != "") what += "  ·  " + string.Join("·", Array.ConvertAll(p[4].Split(','), z => z == "1:1" ? "1:1" : z + "인"));
                if (p.Length >= 6 && p[5] != "")
                    what += "  ·  " + string.Join("·", Array.ConvertAll(p[5].Split(','), z => { foreach (var k in WatchAddPanel.KINDS) if (k[0] == z) return k[1]; return z; }));
                var row = new Panel { Location = new Point(0, n * WATCH_ROW), Size = new Size(watchList.Width, 34), BackColor = Theme.Bg };
                var lb = new Label { Text = what, AutoSize = false, Location = new Point(12, 0), Size = new Size(row.Width - 160, 34), TextAlign = ContentAlignment.MiddleLeft,
                    ForeColor = Theme.Text, Font = Theme.F(10f), AutoEllipsis = true };
                var off = new FlatBtn("끄기", false) { Location = new Point(row.Width - 142, 3), Size = new Size(64, 28) };
                off.Click += delegate { WatchCall("/api/keys/watch/off", "{\"i\":" + idx + ",\"area\":" + J(area) + "}", "‘" + area + "’ 알림을 껐습니다"); };
                // 지우기 (유저 2026-12-31 ‘알림 제거 기능’): 사이트의 저장한 필터에서도 지움
                var del = new FlatBtn("지우기", false) { Location = new Point(row.Width - 72, 3), Size = new Size(64, 28) };
                del.Click += delegate
                {
                    if (MessageBox.Show(this, "‘" + area + "’ 알림을 지우시겠습니까?\n사이트의 저장한 필터에서도 지워집니다.", "알림 지우기", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                    WatchCall("/api/keys/watch/del", "{\"i\":" + idx + ",\"area\":" + J(area) + "}", "‘" + area + "’ 알림을 지웠습니다");
                };
                row.Controls.Add(lb); row.Controls.Add(off); row.Controls.Add(del); watchList.Controls.Add(row); HookWheel(row);
                n++;
            }
        }
        if (n == 0) watchList.Controls.Add(new Label { Text = "켜 둔 사냥터 알림이 없습니다. ‘+ 사냥터 추가’로 만들어 보시기 바랍니다.", AutoSize = false, Location = new Point(4, 0),
            Size = new Size(watchList.Width - 24, 34), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Dim, Font = Theme.F(9.5f) });
        watchBar.Content = Math.Max(1, watchList.Controls.Count) * WATCH_ROW - 4; watchBar.View = watchList.Height; watchBar.Value = 0;
        watchBar.Visible = watchBar.Content > watchBar.View;
        LayoutWatch();
        watchList.ResumeLayout();
        watchLoading = false;
        if (pendingOk != null) { WatchMsg(pendingOk, false); pendingOk = null; }
        else WatchMsg(n > 0 ? "켜진 알림 " + n + "개" : "", false);
    }

    void WatchCall(string path, string body, string okText)
    {
        string tok = Program.LoadToken();
        if (string.IsNullOrEmpty(tok)) { WatchMsg("사이트와 연결해야 합니다 (아래 ‘연결’)", true); return; }
        WatchMsg("저장하는 중…", false);
        ThreadPool.QueueUserWorkItem(delegate
        {
            int code; string res = KeysApp.Call("POST", path, body, tok, out code);
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed) return;
                    if (code == 200) { WatchMsg(okText, false); LoadWatch(); WatchMsgLater(okText); }
                    else { WatchMsg(Detail(res) != "" ? Detail(res) : "저장하지 못했습니다 — 잠시 뒤 다시 해 주시기 바랍니다", true); if (code == 409) LoadWatch(); }
                });
            }
            catch { }
        });
    }
    string pendingOk;
    void WatchMsgLater(string t) { pendingOk = t; }

    // ---- 1.6.0 캐릭터 프리셋 ----
    void FillChars()
    {
        charLoading = true;
        charBox.Items.Clear();
        var l = cfg.CharList;
        for (int i = 0; i < l.Count; i++) charBox.Items.Add(l[i].Name + "  (버프 " + (i == cfg.Cur ? grid.Rows.Count : l[i].Buffs.Count) + ")");
        charBox.SelectedIndex = cfg.Cur;
        charDel.Enabled = l.Count > 1;
        charStrip.Names.Clear();
        for (int i = 0; i < l.Count; i++) charStrip.Names.Add(l[i].Name);   // 버프 개수는 안 보임 (유저 2026-12-31)
        charStrip.Sel = cfg.Cur; charStrip.Invalidate();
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
        // 테마 색 작은 창 (유저 2026-12-31 ‘캐릭터 추가 UI 구림’)
        using (var f = new ChromeForm { Text = title + " - " + Program.NAME, FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent,
                                        ClientSize = new Size(400, copyOption ? 196 : 152), Font = Font, Icon = Icon, ShowInTaskbar = false, KeyPreview = true })
        {
            Theme.Style(f);
            var lb = Theme.L("본캐·부캐 이름", 10f, true, Theme.Text); lb.Location = new Point(20, 16);
            var lh = Theme.L("예: 본캐 비숍, 부캐 보마", 9f, false, Theme.Dim); lh.Location = new Point(20 + lb.PreferredWidth + 6, 18);
            var tb = new TextBox { Text = value, Location = new Point(20, 42), Size = new Size(360, 32), MaxLength = 20, Font = Theme.F(11f) };
            var tbf = new FieldBox(tb, "예: 본캐 비숍");
            var cp = new Toggle { Location = new Point(20, 88), Visible = copyOption };
            var cpl = Theme.L("지금 캐릭터의 버프를 복사해서 시작", 9.5f, false, Theme.Sub); cpl.Location = new Point(76, 91); cpl.Visible = copyOption; cpl.Cursor = Cursors.Hand;
            cpl.Click += delegate { cp.Checked = !cp.Checked; };
            int by = f.ClientSize.Height - 40 - 52;
            var ok = new FlatBtn("확인", true) { Location = new Point(400 - 20 - 96 - 8 - 96, by), Size = new Size(96, 36) };
            var no = new FlatBtn("취소", false) { Location = new Point(400 - 20 - 96, by), Size = new Size(96, 36) };
            ok.Click += delegate { f.DialogResult = DialogResult.OK; };
            no.Click += delegate { f.DialogResult = DialogResult.Cancel; };
            f.KeyDown += delegate(object s2, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter) { f.DialogResult = DialogResult.OK; ke.SuppressKeyPress = true; }
                else if (ke.KeyCode == Keys.Escape) { f.DialogResult = DialogResult.Cancel; ke.SuppressKeyPress = true; }
            };
            f.Controls.AddRange(new Control[] { lb, lh, tbf, cp, cpl, ok, no });
            f.ClientSize = new Size(400, f.ClientSize.Height - 40);   // Apply 가 40 늘림
            Chrome.Apply(f, title, false);
            f.Shown += delegate { tb.Focus(); tb.SelectAll(); };
            if (f.ShowDialog(this) != DialogResult.OK) return null;
            string s = tb.Text.Replace("\t", " ").Trim();
            if (s == "") return null;
            copy = cp.Checked;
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
        capRow = r; capMod = Keys.None; capSeq.Clear();
        r.Cells["key"].Value = "키를 누르시기 바랍니다… (Esc 취소)";
        grid.InvalidateCell(r.Cells["key"]);
        if (OnCapture != null) OnCapture(true);
        Focus();
    }

    void EndCapture(bool keep)
    {
        if (capTimer != null) capTimer.Stop();
        capSeq.Clear();
        if (capRow == null) return;
        var r = capRow; capRow = null;
        if (!keep) SetKey(r, r.Cells["keyraw"].Value as string);
        if (r.DataGridView != null) grid.InvalidateCell(r.Cells["key"]);
        if (OnCapture != null) OnCapture(false);
    }

    // 키 하나 받음 → 0.7초 기다렸다가 더 안 누르면 정함 (이어서 누르면 커맨드)
    void AddStep(string name)
    {
        if (capRow == null) return;
        bool c, a, sh; int vk;
        if (!BuffKeys.Parse(name, out c, out a, out sh, out vk))
        {
            MessageBox.Show(this, BuffKeys.Pretty(name) + " 키는 버프 키로 쓸 수 없습니다. (F7·F8·F9은 파티 타이머용)", Program.NAME);
            EndCapture(false); return;
        }
        if (capSeq.Count < 6) capSeq.Add(name);
        grid.InvalidateCell(capRow.Cells["key"]);
        if (capTimer == null)
        {
            capTimer = new System.Windows.Forms.Timer { Interval = 700 };
            capTimer.Tick += delegate { capTimer.Stop(); if (capRow != null && capSeq.Count > 0) Finish(string.Join(">", capSeq.ToArray())); };
        }
        capTimer.Stop(); capTimer.Start();
    }

    void Finish(string name)
    {
        if (capRow == null) return;
        if (!BuffKeys.Valid(name))
        {
            MessageBox.Show(this, BuffKeys.Pretty(name) + " 키는 버프 키로 쓸 수 없습니다. (F7·F8·F9은 파티 타이머용)", Program.NAME);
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
            if (IsMod(k)) { capMod = k; if (capTimer != null) capTimer.Stop(); return true; }   // 뗄 때까지 기다림 (커맨드 끝 Ctrl 도)   // 수식키만 누른 경우: 뗄 때 정함 (Shift 하나만 쓰는 버프)
            capMod = Keys.None;
            AddStep(BuffKeys.NameOf(k, (keyData & Keys.Control) != 0, (keyData & Keys.Alt) != 0, (keyData & Keys.Shift) != 0));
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
            AddStep(BuffKeys.NameOf(m, false, false, false));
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
            if (name == "") { Warn(r, "버프 이름을 적어 주시기 바랍니다."); return false; }
            if (!int.TryParse(((r.Cells["sec"].Value as string) ?? "0").Trim(), out sec) || sec < 0 || sec > 7200) { Warn(r, name + ": 지속 시간은 0~7200초로 적어 주시기 바랍니다."); return false; }
            if (!int.TryParse(((r.Cells["cool"].Value as string) ?? "0").Trim(), out cool) || cool < 0 || cool > 7200) { Warn(r, name + ": 쿨타임은 0~7200초로 적어 주시기 바랍니다 (없으면 0)."); return false; }
            if (sec == 0 && cool == 0) { Warn(r, name + ": 지속 시간이나 쿨타임 중 하나는 적어 주시기 바랍니다."); return false; }
            if (!int.TryParse(((r.Cells["warn"].Value as string) ?? "0").Trim(), out warn) || warn < 0 || (sec > 0 && warn >= sec)) { Warn(r, name + ": 미리 알림은 0초 이상, 지속 시간보다 짧게 적어 주시기 바랍니다."); return false; }
            int hold;
            if (!int.TryParse(((r.Cells["hold"].Value as string) ?? "0").Trim(), out hold) || hold < 0 || hold > 7200) { Warn(r, name + ": ‘다시 눌러도 유지’는 0~7200초로 적어 주시기 바랍니다 (안 쓰면 0)."); return false; }
            bool c, a, sh; int vk;
            if (!BuffKeys.Valid(key)) { Warn(r, name + ": ‘단축키’ 칸을 누르고 버프 키를 눌러 정해 주시기 바랍니다."); return false; }
            bool share = (r.Cells["share"].Value as string) == SHARE_PARTY;
            int icon; int.TryParse((r.Cells["iconid"].Value as string) ?? "0", out icon);
            bool mute = !(r.Cells["sound"].Value is bool && (bool)r.Cells["sound"].Value);
            list.Add(new Buff { Name = name, Seconds = sec, Cooldown = cool, Key = key, Warn = sec > 0 ? warn : 0, Share = share, Icon = icon, Mute = mute, Hold = sec > 0 ? hold : 0 });
        }
        var badChat = new List<string>();
        BuffConfig.ChatVks(chatKeys.Text, badChat);
        if (badChat.Count > 0) { chatKeys.Focus(); MessageBox.Show(this, "‘채팅 여는 키’에 쓸 수 없는 키: " + string.Join(", ", badChat.ToArray()) + "\n키 이름(F1, F2, Tab …)을 쉼표로 적어 주시기 바랍니다. Enter·Esc·F7·F8·F9 는 안 됩니다.", Program.NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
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
class BuffPickerForm : ChromeForm
{
    readonly ListView list = new ListView();
    public readonly List<BuffCatalog.Entry> Picked = new List<BuffCatalog.Entry>();
    static string Len(int s) { return s >= 60 ? (s / 60) + "분" + (s % 60 > 0 ? " " + s % 60 + "초" : "") : s + "초"; }
    public BuffPickerForm(Icon icon)
    {
        Text = "버프 고르기"; Icon = icon; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false; ClientSize = new Size(520, 520); Font = new Font("Malgun Gothic", 9.5f);
        var help = new Label { Text = "추가할 버프를 고르시기 바랍니다 (Ctrl·Shift로 여러 개). 시간은 마스터 레벨 기준이라 다르면 설정 창에서 고치면 됩니다.",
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
        Theme.Style(this); help.ForeColor = Theme.Sub;   // 1.6.3 어두운 화면
        list.BackColor = Theme.Card; list.ForeColor = Theme.Text; list.BorderStyle = BorderStyle.None;
        Theme.Style(ok, true); Theme.Style(cancel, false);
        Controls.AddRange(new Control[] { help, list, ok, cancel });
        Chrome.Apply(this, "버프 고르기", false);   // 테마 색 제목 줄 (유저 2026-12-31)
    }
}

// 1.6.3 사냥터 자리 알림 추가 (유저 2026-12-31 ‘사냥터 알림도 파티 알림 옆에서 설정’) — 사이트 자리 알림 창과 같은 순서: 사냥터 → 자리 → 인원
/// 골라 켜는 알약 버튼 (자리 · 인원 · 파티 종류) — 사이트 칩처럼
class Pill : Control
{
    bool on; public bool Checked { get { return on; } set { on = value; Invalidate(); } }
    bool hover;
    public Pill(string text, string tag)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Text = text; Tag = tag; BackColor = Color.Transparent; Cursor = Cursors.Hand; Font = Theme.F(9.5f, true);
        Size = new Size(Math.Max(52, TextRenderer.MeasureText(text, Font).Width + 26), 32); Margin = new Padding(0, 0, 6, 6);
    }
    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color bg = on ? Theme.AccentSoft : hover ? Theme.Mix(Theme.Quiet, Theme.Line, 0.5f) : Theme.Quiet, edge = on ? Theme.Accent : Theme.Quiet, fg = on ? Theme.AccentText : Theme.Text;
        using (var p = Theme.Round(r, r.Height / 2)) { using (var b = new SolidBrush(bg)) g.FillPath(b, p); using (var pen = new Pen(edge, on ? 1.5f : 1f)) g.DrawPath(pen, p); }
        TextRenderer.DrawText(g, (on ? "✓ " : "") + Text, Font, ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

/// 사냥터 알림 추가 — 설정 창 오른쪽으로 펼쳐지는 칸 (유저 2026-12-31 ‘분리 창 말고 옆으로 늘어난 창 · UI 구림’)
class WatchAddPanel : Panel
{
    public const int W = 440;
    readonly List<string[]> areas;   // [지역, 사냥터, 줄임말]
    readonly TextBox search = new TextBox();
    readonly PickBtn region = new PickBtn();
    readonly Panel res = new Panel();
    readonly ThinScroll resBar = new ThinScroll();
    readonly Label picked = new Label();
    readonly List<Pill> seatBoxes = new List<Pill>(), sizeBoxes = new List<Pill>(), kindBoxes = new List<Pill>();
    readonly FlowLayoutPanel sf;
    public string Area;
    public readonly List<string> Seats = new List<string>(), Sizes = new List<string>(), Kinds = new List<string>();
    public Action OnOk, OnCancel;
    // 무슨 파티? (유저 2026-12-31) — 서버 PARTY_KINDS 와 같게. 글 제목의 ‘블자쩔 · 망둥이쩔 · 배달심팟 · 심매미팟’ 같은 말로 알아봄
    public static readonly string[][] KINDS = { new[] { "jjul", "쩔" }, new[] { "delivery", "배달심 (배달숍)" }, new[] { "leech", "심매미 (부캐심)" } };
    static readonly string[][] SIZES = { new[] { "1:1", "1:1" }, new[] { "3", "3인" }, new[] { "4", "4인" }, new[] { "5", "5인" }, new[] { "6", "6인" } };
    const int RES_ROW = 30, RES_MAX = 80;

    static Label Head(string num, string text, string note, int y)
    {
        var l = new Label { AutoSize = false, Location = new Point(20, y), Size = new Size(W - 40, 22), BackColor = Color.Transparent };
        l.Paint += delegate(object s, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, 0, 2, 18, 18);
            TextRenderer.DrawText(g, num, Theme.F(8.5f, true), new Rectangle(0, 2, 18, 18), Theme.AccentInk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            var f = Theme.F(10.5f, true); int w = TextRenderer.MeasureText(g, text, f).Width;
            TextRenderer.DrawText(g, text, f, new Point(24, 1), Theme.Text);
            if (note != null) TextRenderer.DrawText(g, note, Theme.F(8.5f), new Point(24 + w, 4), Theme.Dim);
        };
        return l;
    }

    public WatchAddPanel(List<string[]> areas, List<string> seats, int height)
    {
        this.areas = areas;
        Size = new Size(W, height); BackColor = Theme.Side; Font = Theme.F(9.5f);
        // 머리: 제목 + 닫기
        var title = Theme.L("사냥터 알림 추가", 13f, true, Theme.Text); title.Location = new Point(20, 18); title.BackColor = Color.Transparent;
        var x = new FlatBtn("✕", false) { Location = new Point(W - 20 - 34, 16), Size = new Size(34, 32) };
        x.Click += delegate { if (OnCancel != null) OnCancel(); };
        var line = new Label { Location = new Point(0, 0), Size = new Size(1, height), BackColor = Theme.Line };

        // ① 사냥터
        var h1 = Head("1", "어느 사냥터?", null, 66);
        search.Location = new Point(20, 92); search.Size = new Size(W - 40 - 150, 32); search.Font = Theme.F(10.5f);
        var searchBox = new FieldBox(search, "예: 망4, 남용둥, 와이번");
        region.Location = new Point(W - 20 - 142, 92); region.Size = new Size(142, 32);
        region.Items.Add("전체 지역");
        foreach (var a in areas) if (!region.Items.Contains(a[0])) region.Items.Add(a[0]);
        region.SelectedIndex = 0;
        var resBox = new Card { Location = new Point(20, 130), Size = new Size(W - 40, 120), BackColor = Theme.Bg };
        res.Location = new Point(6, 6); res.Size = new Size(resBox.Width - 24, resBox.Height - 12); res.BackColor = Theme.Bg;
        resBar.Location = new Point(resBox.Width - 14, 8); resBar.Size = new Size(6, resBox.Height - 16);
        resBar.Scrolled = delegate { LayoutRes(); };
        res.MouseWheel += Wheel;
        resBox.Controls.Add(res); resBox.Controls.Add(resBar);
        picked.AutoSize = false; picked.Location = new Point(20, 256); picked.Size = new Size(W - 40, 22); picked.Font = Theme.F(9.5f, true); picked.BackColor = Color.Transparent;
        search.TextChanged += delegate { Fill(); }; region.OnChanged = delegate { Fill(); };

        // ② 자리
        var h2 = Head("2", "원하는 자리", "  안 고르면 아무 자리나", 288);
        sf = new FlowLayoutPanel { Location = new Point(20, 316), Size = new Size(W - 40, 116), BackColor = Theme.Side, AutoScroll = false };
        foreach (var s in seats) { var c = new Pill(s, s); seatBoxes.Add(c); sf.Controls.Add(c); }
        var own = new TextBox { Location = new Point(20, 437), Size = new Size(150, 32), MaxLength = 8, Font = Theme.F(10f) };
        var ownBox = new FieldBox(own, "직접 (예: 좌34)");
        var ownAdd = new FlatBtn("자리 추가", false) { Location = new Point(176, 438), Size = new Size(84, 30) };
        var ownHint = new Label { Visible = false };   // 안내는 칸 안 회색 글로
        Action addOwn = delegate
        {
            string v = own.Text.Trim().Replace("\t", " ");
            if (v == "") return;
            foreach (var c in seatBoxes) if ((string)c.Tag == v) { c.Checked = true; own.Text = ""; return; }
            var nc = new Pill(v, v) { Checked = true }; seatBoxes.Add(nc); sf.Controls.Add(nc); own.Text = "";
        };
        ownAdd.Click += delegate { addOwn(); };
        own.KeyDown += delegate(object s2, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { addOwn(); ke.SuppressKeyPress = true; } };

        // ③ 인원 · ④ 파티 종류
        var h3 = Head("3", "몇 인 파티?", "  안 고르면 다", 482);
        var zf = new FlowLayoutPanel { Location = new Point(20, 510), Size = new Size(W - 40, 40), BackColor = Theme.Side };
        foreach (var z in SIZES) { var c = new Pill(z[1], z[0]); sizeBoxes.Add(c); zf.Controls.Add(c); }
        var h4 = Head("4", "무슨 파티?", "  안 고르면 다", 556);
        var kf = new FlowLayoutPanel { Location = new Point(20, 584), Size = new Size(W - 40, 40), BackColor = Theme.Side };
        foreach (var k in KINDS) { var c = new Pill(k[1], k[0]); kindBoxes.Add(c); kf.Controls.Add(c); }

        // 아래: 알림 켜기 / 취소
        var foot = new Label { Location = new Point(20, height - 72), Size = new Size(W - 40, 1), BackColor = Theme.Line };
        var ok = new FlatBtn("🔔 알림 켜기", true) { Location = new Point(W - 20 - 96 - 8 - 130, height - 54), Size = new Size(130, 38) };
        var cancel = new FlatBtn("취소", false) { Location = new Point(W - 20 - 96, height - 54), Size = new Size(96, 38) };
        ok.Click += delegate
        {
            if (Area == null) { picked.Text = "↑ 사냥터를 먼저 골라 주시기 바랍니다"; picked.ForeColor = Theme.Bad; search.Focus(); return; }
            Seats.Clear(); Sizes.Clear(); Kinds.Clear();
            foreach (var c in seatBoxes) if (c.Checked) Seats.Add((string)c.Tag);
            foreach (var c in sizeBoxes) if (c.Checked) Sizes.Add((string)c.Tag);
            foreach (var c in kindBoxes) if (c.Checked) Kinds.Add((string)c.Tag);
            if (OnOk != null) OnOk();
        };
        cancel.Click += delegate { if (OnCancel != null) OnCancel(); };
        Controls.AddRange(new Control[] { line, title, x, h1, searchBox, region, resBox, picked, h2, sf, ownBox, ownAdd, ownHint, h3, zf, h4, kf, foot, ok, cancel });
        ShowPicked();
        Fill();
    }

    void ShowPicked()
    {
        picked.Text = Area == null ? "사냥터를 누르면 골라집니다" : "📍 " + Area;
        picked.ForeColor = Area == null ? Theme.Dim : Theme.Accent;
    }

    void Wheel(object s, MouseEventArgs e) { resBar.Value -= e.Delta / 120 * RES_ROW * 2; LayoutRes(); }
    void LayoutRes() { int i = 0; foreach (Control c in res.Controls) { c.Top = i * RES_ROW - resBar.Value; i++; } resBar.Invalidate(); }

    public void FocusSearch() { search.Focus(); }
    /// 이름·줄임말에 들어 있거나, 첫 글자가 같고 글자가 순서대로 들어 있으면 (남용둥 → 남겨진 용의 둥지, 망4 → 망각의 길 4) — 사이트와 같은 규칙
    static bool Hit(string[] a, string q)
    {
        q = q.ToLowerInvariant();
        string nm = a[1].Replace(" ", "").ToLowerInvariant();
        if (nm.Contains(q)) return true;
        if (a.Length > 2) foreach (var x in a[2].Split(',')) if (x.Length > 0 && x.Replace(" ", "").ToLowerInvariant().Contains(q)) return true;
        string qn = TailNum(q), nn = TailNum(nm), qb = q.Substring(0, q.Length - qn.Length), nb = nm.Substring(0, nm.Length - nn.Length);
        if (!(qb.Length >= 2 || (qb.Length >= 1 && qn.Length > 0))) return false;
        if (nb.Length == 0 || qb[0] != nb[0]) return false;
        if (qn.Length > 0 && qn != nn) return false;
        int i = 0; foreach (char c in nb) { if (i < qb.Length && c == qb[i]) i++; }
        return i == qb.Length;
    }
    static string TailNum(string s) { int k = s.Length; while (k > 0 && char.IsDigit(s[k - 1])) k--; return s.Substring(k); }

    void Fill()
    {
        string q = search.Text.Replace(" ", ""), rg = region.SelectedIndex > 0 ? (string)region.SelectedItem : null;
        res.SuspendLayout();
        foreach (Control c in res.Controls) c.Dispose();
        res.Controls.Clear();
        int n = 0, more = 0;
        if (q == "" && rg == null)
            res.Controls.Add(new Label { Text = "사냥터 이름을 치거나 오른쪽에서 지역을 고르시기 바랍니다", AutoSize = false, Size = new Size(res.Width, RES_ROW),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Dim, Font = Theme.F(9.5f), Padding = new Padding(6, 0, 0, 0) });
        else
            foreach (var a in areas)
            {
                if ((rg != null && a[0] != rg) || (q != "" && !Hit(a, q))) continue;
                if (n >= RES_MAX) { more++; continue; }
                string name = a[1]; bool sel = name == Area;
                var row = new Label { Text = name, AutoSize = false, Size = new Size(res.Width, RES_ROW - 2), TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.Hand,
                    Padding = new Padding(10, 0, 0, 0), Font = Theme.F(10f, sel), ForeColor = sel ? Theme.AccentText : Theme.Text, BackColor = sel ? Theme.AccentSoft : Theme.Bg };
                var rgn = new Label { Text = a[0], AutoSize = false, Dock = DockStyle.Right, Width = 110, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 10, 0),
                    ForeColor = Theme.Dim, Font = Theme.F(8.5f), BackColor = Color.Transparent, Cursor = Cursors.Hand };
                row.Controls.Add(rgn);
                EventHandler pick = delegate { Area = name; ShowPicked(); Fill(); };
                row.Click += pick; rgn.Click += pick;
                row.MouseEnter += delegate { if (Area != name) row.BackColor = Theme.Quiet; };
                row.MouseLeave += delegate { if (Area != name) row.BackColor = Theme.Bg; };
                row.MouseWheel += Wheel; rgn.MouseWheel += Wheel;
                res.Controls.Add(row); n++;
            }
        if (n == 0 && (q != "" || rg != null))
            res.Controls.Add(new Label { Text = "찾는 사냥터가 없습니다", AutoSize = false, Size = new Size(res.Width, RES_ROW), TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Theme.Dim, Font = Theme.F(9.5f), Padding = new Padding(6, 0, 0, 0) });
        if (more > 0)
            res.Controls.Add(new Label { Text = "… " + more + "곳 더 — 이름을 더 쳐 주시기 바랍니다", AutoSize = false, Size = new Size(res.Width, RES_ROW), TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Theme.Dim, Font = Theme.F(9f), Padding = new Padding(6, 0, 0, 0) });
        resBar.Content = res.Controls.Count * RES_ROW; resBar.View = res.Height; resBar.Value = 0; resBar.Visible = resBar.Content > resBar.View;
        LayoutRes();
        res.ResumeLayout();
    }
}

// 트레이 아이콘을 누르면 열리는 작은 상태 창 (켜질 때는 안 뜨고 트레이로 바로 숨음). X를 누르면 트레이로 숨는다.
class StatusForm : ChromeForm
{
    public readonly Label State = new LiftLabel();
    public readonly Label BuffState = new LiftLabel();
    public readonly Label Last = new LiftLabel();
    public readonly Label GameState = new LiftLabel();
    public bool Quitting;
    public Action OnQuit, OnBuffSettings;
    public Action<bool> OnPower;
    public Toggle Power;
    public readonly MenuStrip Bar = new MenuStrip();   // 1.6.3 창 위 메뉴 (설정 · 도움말) — 유저 2026-12-30 ‘다른 프로그램들처럼’
    public StatusForm(Icon icon)
    {
        Text = "메랜99 단축키";
        Icon = icon; FormBorderStyle = FormBorderStyle.None; MaximizeBox = false; Chrome.Round(this);
        StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(440, 390);
        Font = Theme.F(9.5f); Theme.Style(this);
        // 머리 한 줄 (유저 2026-12-31 ‘제목 표시줄 세련되게 · 글자·F키 설명 빼기’): ● ON 스위치 · 설정 · 도움말 메뉴 ······ 최소화 · 닫기
        const int TH = 78;   // 제목 줄 34 + 메뉴 · ON 줄 44
        var top = new Panel { Location = new Point(0, 0), Size = new Size(440, TH), BackColor = Theme.Side };
        var dot = new Dot { Location = new Point(308, 48), Size = new Size(16, 16) };
        var pl = new Label { Text = "ON", AutoSize = false, Size = new Size(40, 24), TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(328, 44), Font = Theme.F(11f, true), ForeColor = Theme.Accent, BackColor = Color.Transparent };
        Power = new Toggle { Checked = true, Location = new Point(440 - 18 - 46, 45) };   // 끄면 버프 키·F7·F8·F9 반응을 잠시 멈춤 (프로그램은 계속 켜져 있음)
        Power.CheckedChanged += delegate
        {
            pl.Text = Power.Checked ? "ON" : "OFF"; pl.ForeColor = Power.Checked ? Theme.Accent : Theme.Dim;
            dot.Visible = Power.Checked;
            if (OnPower != null) OnPower(Power.Checked);
        };
        Bar.Font = Font; Bar.Dock = DockStyle.None; Bar.AutoSize = true; Bar.Location = new Point(10, 44); Bar.Renderer = new DarkMenuRenderer();
        Bar.BackColor = Theme.Side; Bar.ForeColor = Theme.Text; Bar.Padding = new Padding(0); Bar.GripStyle = ToolStripGripStyle.Hidden;
        var wb = new WinBtns(true) { Location = new Point(440 - 2 * WinBtns.BW, 0) };
        top.Controls.AddRange(Chrome.Title(icon, "메랜99 단축키", 7));
        top.Controls.AddRange(new Control[] { dot, pl, Power, Bar, wb });
        top.Controls.Add(new Label { Location = new Point(0, 34), Size = new Size(440, 1), BackColor = Theme.Line });
        top.Controls.Add(new Label { Location = new Point(0, TH - 1), Size = new Size(440, 1), BackColor = Theme.Line });
        Chrome.Drag(top); Chrome.Drag(pl);

        var a = new Card { Location = new Point(22, 90), Size = new Size(396, 88) };
        var at = Theme.L("파티 타이머", 10.5f, true, Theme.Text); at.Location = new Point(16, 12);
        State.AutoSize = false; State.Location = new Point(16, 38); State.Size = new Size(366, 42); State.Font = Theme.F(9f);
        a.Controls.AddRange(new Control[] { at, State });
        var b = new Card { Location = new Point(22, 186), Size = new Size(396, 88) };
        var bt = Theme.L("버프 타이머", 10.5f, true, Theme.Text); bt.Location = new Point(16, 12);
        BuffState.AutoSize = false; BuffState.Location = new Point(16, 38); BuffState.Size = new Size(366, 42); BuffState.Font = Theme.F(9f);
        b.Controls.AddRange(new Control[] { bt, BuffState });
        GameState.AutoSize = false; GameState.Location = new Point(24, 284); GameState.Size = new Size(392, 20); GameState.ForeColor = Color.DimGray;
        Last.AutoSize = false; Last.Location = new Point(24, 306); Last.Size = new Size(392, 20); Last.ForeColor = Color.DimGray;
        var buffs = new FlatBtn("설정 열기", true) { Location = new Point(22, 336), Size = new Size(200, 38) };
        var hide = new FlatBtn("숨기기", false) { Location = new Point(230, 336), Size = new Size(90, 38) };
        var quit = new FlatBtn("종료", false) { Location = new Point(328, 336), Size = new Size(90, 38) };
        buffs.Click += delegate { if (OnBuffSettings != null) OnBuffSettings(); };
        hide.Click += delegate { Hide(); };
        quit.Click += delegate { if (OnQuit != null) OnQuit(); };
        Controls.AddRange(new Control[] { top, a, b, GameState, Last, buffs, hide, quit });
        MainMenuStrip = Bar;
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!Quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        base.OnFormClosing(e);
    }
    /// 테마를 바꾼 뒤 이 창에도 바로 적용
    public void ApplyTheme(Color[] old)
    {
        Theme.Recolor(this, old); Bar.BackColor = Theme.Side; Bar.ForeColor = Theme.Text;
        foreach (ToolStripItem it in Bar.Items) it.ForeColor = Theme.Text;
        Theme.TitleNow(this); Invalidate(true);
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
        Theme.Init(buffCfg.Dark);   // 1.6.3 화면 색 (밝게 = 사이트 · 어둡게)
        try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { tray.Icon = SystemIcons.Application; }
        var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), Font = Theme.F(9.5f) };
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
            alertMenu.DropDownItems.Add("알림 받을 사냥터·자리 고르기 (사이트)…", null, delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#me-watch"); } catch { } });
            alertMenu.DropDownItems.Add(new ToolStripSeparator());
            if (recentAlerts.Count == 0) alertMenu.DropDownItems.Add(new ToolStripMenuItem("최근 알림 없음") { Enabled = false });
            for (int i = recentAlerts.Count - 1; i >= 0; i--)
            {
                var a = recentAlerts[i];
                string label = a.At.ToString("HH:mm") + "  " + (a.Text.Length > 40 ? a.Text.Substring(0, 40) + "…" : a.Text);
                alertMenu.DropDownItems.Add(label, null, delegate { try { System.Diagnostics.Process.Start(a.Link); } catch { } });
                if (a.Dm != null) alertMenu.DropDownItems.Add("      └ 작성자에게 디스코드 DM" + (string.IsNullOrEmpty(a.Apply) ? "" : " (지원 문구 복사)"), null, delegate { OpenDm(a); });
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
        form.OnPower = delegate(bool on) { watcher.Off = !on; Refresh(); };
        BuildBar();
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
            ? "켜졌습니다. 버프 " + buffCfg.Buffs.Count + "개 준비됨 · 파티 타이머는 F9·F8·F7"
            : "켜졌습니다. F9 전체 시작 · F8 전체 정지 · F7 전체 초기화";
        // // 켜질 때 윈도우 알림은 안 띄움 (유저 2026-12-31 ‘윈도우 알림 안뜨게’) — 상태는 트레이·상태 창에서
        Log(hello);
        // 시작 메뉴에서 직접 켰는데 버프 설정이 하나도 없으면 설정 창부터
        // 켜면 상태 창을 먼저 보여 줌 (유저 2026-12-31 ‘처음 켰을 때는 숨김이 아니어야’) — 숨기기를 누르면 트레이로
        form.ShowFront();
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
                        try { tray.ShowBalloonTip(10000, Program.NAME, "새 버전 " + ver + "이(가) 나왔습니다. 여기를 눌러 업데이트하시기 바랍니다.", ToolTipIcon.Info); } catch { }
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
        if (!watcher.Start()) buffFailed = "키 감지를 시작하지 못했습니다";
    }

    // 1.6.3 상태 창 위 메뉴 막대: 설정 (버프 타이머 · 파티 기능 · 알림 창) / 도움말 (사용 설명 · 메랜99 · 프로그램 정보)
    void BuildBar()
    {
        var set = new ToolStripMenuItem("설정(&S)");
        var party = new ToolStripMenuItem("파티 기능 켜기 (게임 위 알림)");
        var aMove = new ToolStripMenuItem("알림 창 위치 옮기기");
        var aWatch = new ToolStripMenuItem("알림 받을 사냥터·자리 고르기 (사이트)…");
        set.DropDownItems.Add("설정 열기…", null, delegate { OpenSettings(); });
        set.DropDownItems.Add(new ToolStripSeparator());
        set.DropDownItems.Add(party); set.DropDownItems.Add(aMove); set.DropDownItems.Add(aWatch);
        set.DropDownItems.Add(new ToolStripSeparator());
        set.DropDownItems.Add("창 숨기기", null, delegate { form.Hide(); });
        set.DropDownItems.Add("종료", null, delegate { ExitThread(); });
        set.DropDownOpening += delegate
        {
            party.Checked = buffCfg.AlertOn;
            aMove.Visible = aWatch.Visible = buffCfg.AlertOn;
            aMove.Text = alerts.MoveMode ? "알림 창 위치 다 옮김" : "알림 창 위치 옮기기";
        };
        party.Click += delegate
        {
            buffCfg.AlertOn = !buffCfg.AlertOn; buffCfg.Save();
            if (!buffCfg.AlertOn) { if (alerts.MoveMode) alerts.SetMoveMode(false); alerts.Items.Clear(); alerts.Refresh2(); }
            else alertLast = -1;
        };
        aMove.Click += delegate { alerts.SetMoveMode(!alerts.MoveMode); if (!alerts.MoveMode) buffCfg.Save(); };
        aWatch.Click += delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#me-watch"); } catch { } };   // 내 정보의 자리 알림으로 (유저 2026-12-31)

        var help = new ToolStripMenuItem("도움말(&H)");
        help.DropDownItems.Add("사용 설명 (GitHub)…", null, delegate { try { System.Diagnostics.Process.Start("https://github.com/mapleland99/MapleSquadKeys#readme"); } catch { } });
        help.DropDownItems.Add("메랜99 열기", null, delegate { try { System.Diagnostics.Process.Start(Program.SITE); } catch { } });
        help.DropDownItems.Add(new ToolStripSeparator());
        help.DropDownItems.Add("프로그램 정보", null, delegate { Program.About(form); });
        form.Bar.Items.Add(set); form.Bar.Items.Add(help);
    }

    void OpenSettings()
    {
        if (settings != null && !settings.IsDisposed) { settings.Show(); settings.Activate(); return; }
        // 편집은 사본에 하고, 저장할 때만 바꾼다
        var copy = BuffConfig.Load();
        copy.X = buffCfg.X; copy.Y = buffCfg.Y;
        settings = new BuffSettingsForm(copy, tray.Icon);
        settings.OnDark = delegate(bool on)
        {
            // 화면 색은 바로 저장하고 설정 창을 새 색으로 다시 연다 (상태 창은 프로그램을 다시 켜면 바뀜)
            var pal = Theme.Palette();
            buffCfg.Dark = on; buffCfg.Save();
            Theme.Init(on);
            form.ApplyTheme(pal);
            var old = settings;
            form.BeginInvoke((Action)delegate { if (old != null && !old.IsDisposed) old.Close(); OpenSettings(); });
        };
        settings.OnSaved = delegate(BuffConfig c)
        {
            bool wasOn = buffCfg.AlertOn;
            c.AX = buffCfg.AX; c.AY = buffCfg.AY; c.AlertOn = buffCfg.AlertOn; c.Dark = buffCfg.Dark;   // 알림 창 위치·파티 기능은 메뉴에서 바로 저장됨 → 그대로
            buffCfg = c; overlay.Cfg = c; alerts.Cfg = c; overlay.ApplyLook();
            if (!c.AlertOn) { if (alerts.MoveMode) alerts.SetMoveMode(false); alerts.Items.Clear(); alerts.Refresh2(); }
            else if (!wasOn) alertLast = -1;   // 다시 켜면 처음처럼 마지막 번호만 받음
            c.Save(); SiteSound.Prefetch(c);
            running.RemoveAll(delegate(RunningBuff r) { return !c.Buffs.Exists(delegate(Buff b) { return b.Name == r.Buff.Name; }); });
            RegisterBuffKeys(); UpdateOverlay();
            if (buffFailed != "") MessageBox.Show(settings, buffFailed + ". 프로그램을 다시 켜 주시기 바랍니다.", Program.NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        settings.OnLook = delegate { overlay.Cfg = copy; overlay.ApplyLook(); UpdateOverlay(); };
        settings.OnMoveMode = delegate(bool on)
        {
            overlay.Cfg = copy; overlay.SetMoveMode(on); UpdateOverlay();
            if (!on) { buffCfg.X = copy.X; buffCfg.Y = copy.Y; buffCfg.Save(); }
        };
        settings.OnCapture = delegate(bool on) { watcher.Paused = on; };
        settings.OnAlertMove = delegate(bool on) { alerts.SetMoveMode(on); if (!on) buffCfg.Save(); };
        settings.OnAlertTest = delegate
        {
            // 예시 카드 3장 (내 파티 신청 · 자리 알림 · 수락) — 하나씩 들어오고 순서대로 사라짐 (유저 2026-12-31), 최근 알림 목록에는 안 넣음
            var now = DateTime.Now;
            // 1초 간격으로 한 장씩 → 새 카드가 위에서 밀고 들어오고 3장째에 맨 아래가 밀려 나감 (최대 2장), 각각 4초
            var demo = new[] {
                new AlertItem { Kind = "applied", Text = "[미리 보기] 철수님이 ‘망4 파티 구합니다’에 신청했습니다", Link = Program.SITE, Life = 4 },
                new AlertItem { Kind = "watch", Text = "[미리 보기] [배달] 망4 배달심 구합니다 · 내 자리 우4 · 지참비 -1,000", Link = Program.SITE, Life = 4 },
                new AlertItem { Kind = "accepted", Text = "[미리 보기] ‘혼테일 원정’ 파티에 수락됐습니다", Link = Program.SITE, Life = 4 } };
            int k = 0; var seq = new System.Windows.Forms.Timer { Interval = 1100 };
            Action next = delegate { demo[k].At = DateTime.Now; alerts.Add(demo[k]); k++; };
            next();
            seq.Tick += delegate { if (k >= demo.Length) { seq.Stop(); seq.Dispose(); return; } next(); };
            seq.Start();
            if (buffCfg.Sound) try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
        };
        settings.OnParty = delegate(bool on)
        {
            buffCfg.AlertOn = on; buffCfg.Save();
            if (!on) { if (alerts.MoveMode) alerts.SetMoveMode(false); alerts.Items.Clear(); alerts.Refresh2(); }
            else alertLast = -1;
        };
        settings.OnLink = delegate { try { System.Diagnostics.Process.Start(Program.SITE + "/#keys-link"); } catch { } };
        settings.OnTest = delegate
        {
            running.Add(new RunningBuff { Buff = new Buff { Name = "미리 보기", Seconds = 10, Warn = 5 }, End = DateTime.Now.AddSeconds(10) });
            UpdateOverlay();
        };
        settings.FormClosed += delegate { overlay.Cfg = buffCfg; overlay.ApplyLook(); overlay.SetMoveMode(false); UpdateOverlay(); if (alerts.MoveMode) { alerts.SetMoveMode(false); buffCfg.Save(); } settings = null; };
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
        if (string.IsNullOrEmpty(tok)) { lastMsg = "버프 공유 안 됨: 버프 설정 창의 ‘사이트와 연결’을 한 번 눌러 주시기 바랍니다."; ShareWarn(lastMsg); return; }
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

    // ---- 자리 알림 → 작성자 디스코드 DM (유저 2026-12-31 ‘작성자에게 DM 보내는 것도 프로그램에서 바로’)
    //   알림이 떠 있는 동안만 Ctrl+Shift+D 를 잡아서, 누르면 디스코드 앱의 작성자 프로필(→ 메시지)을 열고 내 지원 문구를 클립보드에 넣음.
    //   메시지를 대신 보내지는 않음 (붙여 넣고 보내는 건 사람이)
    const int DM_HOTKEY = 900;
    AlertItem dmTarget; bool dmArmed; readonly System.Windows.Forms.Timer dmTimer = new System.Windows.Forms.Timer { Interval = 1000 };
    static bool IsDigits(string s) { if (string.IsNullOrEmpty(s) || s.Length > 20) return false; foreach (char ch in s) if (ch < '0' || ch > '9') return false; return true; }
    void ArmDm(AlertItem a)
    {
        dmTarget = a;
        if (!dmArmed) dmArmed = Win.RegisterHotKey(win.Handle, DM_HOTKEY, 0x0002 | 0x0004 | Win.MOD_NOREPEAT, 0x44);   // Ctrl + Shift + D
        dmTimer.Tick -= DmTick; dmTimer.Tick += DmTick; dmTimer.Start();
    }
    void DmTick(object s, EventArgs e)
    {
        if (dmTarget != null && (DateTime.Now - dmTarget.At).TotalSeconds <= dmTarget.Sec) return;
        DisarmDm();
    }
    void DisarmDm()
    {
        dmTimer.Stop(); dmTarget = null;
        if (dmArmed) { Win.UnregisterHotKey(win.Handle, DM_HOTKEY); dmArmed = false; }
    }
    public static void OpenDm(AlertItem a)
    {
        if (a == null || !IsDigits(a.Dm)) return;
        if (!string.IsNullOrEmpty(a.Apply)) try { Clipboard.SetText(a.Apply); } catch { }
        try { System.Diagnostics.Process.Start("discord://-/users/" + a.Dm); }   // 디스코드 앱이 있으면 앱으로
        catch { try { System.Diagnostics.Process.Start("https://discord.com/users/" + a.Dm); } catch { } }
    }

    void OnHotkey(int id)
    {
        if (id == DM_HOTKEY) { var t = dmTarget; DisarmDm(); OpenDm(t); return; }
        if (watcher.Off) return;   // 상태 창에서 OFF
        Fire(id);
    }

    // ---- 서버와 이야기 ----
    public static string Call(string method, string path, string body, string token, out int code)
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
                got.Add(new AlertItem { Kind = p[2], Text = p[3], Link = p[4], At = DateTime.Now,
                    Dm = p.Length >= 6 && IsDigits(p[5]) ? p[5] : null, Apply = p.Length >= 7 ? p[6] : "" });
                if (n > last) last = n;
            }
        }
        alertLast = Math.Max(last, 0);
        if (got.Count == 0) return;
        Log("alerts " + got.Count);
        ui.Post(delegate
        {
            foreach (var a in got) { alerts.Add(a); recentAlerts.Add(a); if (a.Dm != null) ArmDm(a); }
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
                    : "키를 보냈지만 실패했습니다: " + (JsonStr(res, "detail") ?? ("서버 응답 " + code));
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
        if (authFail) { fs = "파티 타이머: 사이트와 아직 연결되지 않았습니다. 파티 타이머 화면에서 ‘단축키 프로그램 켜기’를 한 번 눌러 주시기 바랍니다."; col = Color.DarkOrange; }
        else if (netFail && !registered) { fs = "파티 타이머: 메랜99 서버에 연결하지 못했습니다. 인터넷 연결을 확인해 주시기 바랍니다."; col = Color.DarkOrange; }
        else if (!registered) { fs = "파티 타이머: 연결됐습니다. 사이트에서 파티 타이머 화면을 열면 F7·F8·F9이 켜집니다."; col = Color.SteelBlue; }
        else if (failed != "") { fs = "파티 타이머: F7·F8·F9 사용 중이지만 " + failed + "는 다른 프로그램이 쓰고 있어서 못 잡았습니다."; col = Color.DarkOrange; }
        else { fs = "파티 타이머: F7·F8·F9 사용 중" + (timerCount > 0 ? " · 내 타이머 " + timerCount + "개" : " · 다룰 타이머가 없습니다"); col = Color.ForestGreen; }
        if (watcher.Off) { fs = "파티 타이머: OFF — F7·F8·F9에 반응하지 않습니다."; col = Color.DimGray; }
        if (form.State.Text != fs) { form.State.Text = fs; form.State.ForeColor = col; }

        string bs; Color bc;
        if (!buffCfg.Enabled) { bs = "버프 타이머: 꺼져 있습니다."; bc = Color.DimGray; }
        else if (buffCfg.Buffs.Count == 0) { bs = "버프 타이머: 아직 버프가 없습니다. ‘버프 타이머 설정’에서 추가해 주시기 바랍니다."; bc = Color.SteelBlue; }
        else if (buffFailed != "") { bs = "버프 타이머: " + buffFailed + "."; bc = Color.DarkOrange; }
        else
        {
            var sb = new StringBuilder("버프 타이머: ");
            for (int i = 0; i < buffCfg.Buffs.Count && i < 4; i++) sb.Append((i > 0 ? " · " : "") + BuffKeys.Pretty(buffCfg.Buffs[i].Key) + " " + buffCfg.Buffs[i].Name);
            if (buffCfg.Buffs.Count > 4) sb.Append(" 외 " + (buffCfg.Buffs.Count - 4) + "개");
            bs = sb.ToString(); bc = Color.ForestGreen;
        }
        if (watcher.Off) { bs = "버프 타이머: OFF — 위 스위치를 켜면 다시 반응합니다."; bc = Color.DimGray; }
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
                try { tray.ShowBalloonTip(8000, Program.NAME, "게임(" + exe + ")이 관리자 권한으로 켜져 있는 것 같습니다. 버프 키가 안 먹으면 이 프로그램을 종료하고 " + Path.GetFileName(Application.ExecutablePath) + "를 오른쪽 클릭 → ‘관리자 권한으로 실행’ 해 주시기 바랍니다.", ToolTipIcon.Warning); } catch { }
            }
            if (!gameSeen && !needAdmin && buffCfg.Active)
            {
                gameSeen = true;
                Log("game window " + exe);   // 윈도우 알림은 안 띄움 (상태 창 ‘게임 창 인식 중’으로 보임)
            }
        }
        string gs = needAdmin ? "⚠ 게임이 관리자 권한 같습니다 → 버프 키가 안 먹으면 ‘관리자 권한으로 실행’"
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
