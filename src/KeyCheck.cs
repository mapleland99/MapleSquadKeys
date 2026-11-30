// 메랜99 키 입력 검사기 — 홍보용 데모 (단축키 프로그램과 별개, 사이트 배포 X)
// 윈도우가 키 입력마다 주는 값(가상 키·스캔 코드·플래그)을 그대로 표로 보여 준다.
//   flags 의 0x10(LLKHF_INJECTED) = 프로그램이 SendInput 등으로 '만들어 넣은' 입력 → 매크로가 남기는 흔적
//   실제 키보드로 누르면 0x10 이 없다.
// ‘매크로 흉내’ 버튼은 이 검사기 안에서만 SendInput 으로 A 키를 하나 넣어 차이를 보여 준다 (단축키 프로그램에는 이런 기능이 없음).
// 입력은 화면에만 보이고 파일·서버로 저장/전송하지 않는다.
// 빌드: csc /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:KeyCheck.exe KeyCheck.cs
// 자체 시험: KeyCheck.exe --selftest  (F24 키를 넣고 검사기가 0x10 으로 잡는지 콘솔에 출력)
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("메랜99 키 입력 검사기")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

static class KeyCheck
{
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern int GetKeyNameText(int lParam, System.Text.StringBuilder sb, int size);

    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }

    static IntPtr hook; static HookProc proc;
    static Action<int, int, int, bool, bool> onKey;   // vk, scan, flags, down, injected

    static IntPtr Hook(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int vk = Marshal.ReadInt32(l), scan = Marshal.ReadInt32(l, 4), flags = Marshal.ReadInt32(l, 8);
            int msg = w.ToInt32(); bool down = msg == 0x100 || msg == 0x104;
            var h = onKey; if (h != null) h(vk, scan, flags, down, (flags & 0x10) != 0);
        }
        return CallNextHookEx(hook, code, w, l);   // 키는 막지 않고 그대로 넘김
    }

    static void Install()
    {
        proc = Hook;
        using (var p = Process.GetCurrentProcess()) using (var m = p.MainModule)
            hook = SetWindowsHookEx(13, proc, GetModuleHandle(m.ModuleName), 0);   // WH_KEYBOARD_LL
    }

    static void Inject(ushort vk)
    {
        var a = new INPUT[2];
        a[0].type = 1; a[0].u.ki.wVk = vk;
        a[1].type = 1; a[1].u.ki.wVk = vk; a[1].u.ki.dwFlags = 2;   // KEYEVENTF_KEYUP
        SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
    }

    static string KeyName(int vk, int scan, int flags)
    {
        var sb = new System.Text.StringBuilder(64);
        int l = (scan << 16) | ((flags & 1) != 0 ? 1 << 24 : 0);
        if (GetKeyNameText(l, sb, 64) > 0) return sb.ToString();
        return ((Keys)vk).ToString();
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--selftest")
        {
            bool sawInjected = false, sawAny = false;
            onKey = delegate(int vk, int scan, int flags, bool down, bool inj) { if (vk == 0x87) { sawAny = true; if (inj) sawInjected = true; } };
            Install();
            var t = new Timer { Interval = 300 }; int n = 0;
            t.Tick += delegate { n++; if (n == 1) Inject(0x87); if (n >= 4) { t.Stop(); Application.ExitThread(); } };   // F24 (아무 데도 안 쓰는 키)
            t.Start(); Application.Run();
            UnhookWindowsHookEx(hook);
            Console.WriteLine("hook saw F24: " + sawAny + ", injected flag 0x10: " + sawInjected);
            return sawAny && sawInjected ? 0 : 1;
        }
        Application.EnableVisualStyles();
        Application.Run(new CheckForm());
        if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
        return 0;
    }

    class CheckForm : Form
    {
        readonly ListView list = new ListView();
        readonly Label sum = new Label();
        int real, fake;

        public CheckForm()
        {
            Text = "메랜99 키 입력 검사기 — 실제 키보드 vs 프로그램이 넣은 입력";
            ClientSize = new Size(760, 520); Font = new Font("Malgun Gothic", 10f); StartPosition = FormStartPosition.CenterScreen;
            var help = new Label
            {
                Text = "키보드를 눌러 보세요. 윈도우가 키마다 주는 값을 그대로 보여 줘요 (화면에만 보이고 저장·전송 안 함).\n" +
                       "flags 에 0x10(INJECTED)이 붙으면 '프로그램이 만들어 넣은 입력' = 매크로가 남기는 흔적이에요.",
                Location = new Point(12, 10), Size = new Size(736, 44)
            };
            var macro = new Button { Text = "매크로 흉내: 1초 뒤 프로그램이 A 키 넣기", Location = new Point(12, 60), Size = new Size(330, 32) };
            var clear = new Button { Text = "지우기", Location = new Point(350, 60), Size = new Size(80, 32) };
            sum.Location = new Point(444, 66); sum.Size = new Size(304, 24);
            list.Location = new Point(12, 100); list.Size = new Size(736, 408); list.View = View.Details; list.FullRowSelect = true; list.GridLines = true;
            list.Font = new Font("Consolas", 10.5f);
            list.Columns.Add("시간", 110); list.Columns.Add("키", 90); list.Columns.Add("누름/뗌", 70);
            list.Columns.Add("스캔 코드", 85); list.Columns.Add("flags", 70); list.Columns.Add("출처", 300);
            list.KeyDown += delegate(object s, KeyEventArgs e) { e.SuppressKeyPress = true; };
            Controls.AddRange(new Control[] { help, macro, clear, sum, list });
            macro.Click += delegate
            {
                var t = new Timer { Interval = 1000 };
                t.Tick += delegate { t.Stop(); t.Dispose(); list.Focus(); Inject(0x41); };
                t.Start();
            };
            clear.Click += delegate { list.Items.Clear(); real = fake = 0; UpdateSum(); };
            onKey = delegate(int vk, int scan, int flags, bool down, bool inj) { BeginInvoke((Action)delegate { Add(vk, scan, flags, down, inj); }); };
            Install();
            UpdateSum();
        }

        void Add(int vk, int scan, int flags, bool down, bool inj)
        {
            if (down) { if (inj) fake++; else real++; }
            var it = new ListViewItem(new[] {
                DateTime.Now.ToString("HH:mm:ss.fff"), KeyName(vk, scan, flags), down ? "누름" : "뗌",
                "0x" + scan.ToString("X2"), "0x" + flags.ToString("X2"),
                inj ? "⚠ 프로그램이 넣은 입력 (INJECTED)" : "⌨ 실제 키보드" });
            it.ForeColor = inj ? Color.FromArgb(200, 40, 40) : Color.FromArgb(20, 110, 50);
            list.Items.Insert(0, it);
            if (list.Items.Count > 300) list.Items.RemoveAt(300);
            UpdateSum();
        }

        void UpdateSum() { sum.Text = "실제 키보드 " + real + "번 · 프로그램이 넣은 입력 " + fake + "번"; }
    }
}
