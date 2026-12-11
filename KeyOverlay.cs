// KeyOverlay - hiện bàn phím / chuột / tay cầm trên màn hình, sáng phím đang nhấn (dùng khi quay video game)
// Build: chạy build.ps1 (dùng csc.exe có sẵn trong Windows, không cần cài thêm gì)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;

// thông tin hiện trong Properties > Details của file exe
[assembly: AssemblyTitle("KeyOverlay - keyboard, mouse and gamepad input overlay")]
[assembly: AssemblyProduct("KeyOverlay")]
[assembly: AssemblyDescription("Shows the keys, mouse buttons and gamepad buttons you press, on screen.")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion(KeyOverlay.App.Version + ".0")]
[assembly: AssemblyFileVersion(KeyOverlay.App.Version + ".0")]
[assembly: AssemblyInformationalVersion(KeyOverlay.App.Version)]

namespace KeyOverlay
{
    // ======================================================================
    //  Bố cục (hình học các phím)
    // ======================================================================
    // tên app và ngôn ngữ giao diện (vi / en)
    static class App { public const string Name = "Key Overlay"; public const string Version = "1.0.0"; }
    static class L
    {
        public static bool En = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "vi";
        public static string T(string vi, string en) { return En ? en : vi; }
    }

    class KeyDef
    {
        public string Label; public int Vk; public float X, Y, W, H;
        // Kind: 0 phím, 1 nút tròn, 2/3 cần analog trái/phải, 4/5 cò LT/RT, 8 thân chuột, 9 thân tay cầm
        public int Kind; public bool PsOnly;
        public KeyDef(string l, int vk, float x, float y, float w, float h) { Label = l; Vk = vk; X = x; Y = y; W = w; H = h; }
    }

    class KbLayout
    {
        public const int Pad = 0x100000; // vk tay cầm = Pad | bit
        public List<KeyDef> Keys = new List<KeyDef>();
        public float W, H;
        float cx, cy;
        public void Row(float x, float y) { cx = x; cy = y; }
        public void K(string l, int vk) { K(l, vk, 1f); }
        public void K(string l, int vk, float w) { Add(l, vk, cx, cy, w, 1f); cx += w; }
        public void Gap(float w) { cx += w; }
        public void Letters(string s) { foreach (char c in s) K(c.ToString(), (int)c); }
        public KeyDef Add(string l, int vk, float x, float y, float w, float h)
        {
            var k = new KeyDef(l, vk, x, y, w, h);
            Keys.Add(k);
            W = Math.Max(W, x + w); H = Math.Max(H, y + h);
            return k;
        }

        // ---- bàn phím ----
        void MainBlock(bool fnRow)
        {
            float r = fnRow ? 1.25f : 0f;
            if (fnRow)
            {
                Row(0, 0); K("Esc", 0x1B); Gap(1);
                for (int i = 0; i < 12; i++) { if (i == 4 || i == 8) Gap(0.5f); K("F" + (i + 1), 0x70 + i); }
            }
            Row(0, r); K("`", 0xC0); for (int i = 1; i <= 9; i++) K(i.ToString(), 0x30 + i);
            K("0", 0x30); K("-", 0xBD); K("=", 0xBB); K("Back", 0x08, 2f);
            Row(0, r + 1); K("Tab", 0x09, 1.5f); Letters("QWERTYUIOP"); K("[", 0xDB); K("]", 0xDD); K("\\", 0xDC, 1.5f);
            Row(0, r + 2); K("Caps", 0x14, 1.75f); Letters("ASDFGHJKL"); K(";", 0xBA); K("'", 0xDE); K("Enter", 0x0D, 2.25f);
            Row(0, r + 3); K("Shift", 0xA0, 2.25f); Letters("ZXCVBNM"); K(",", 0xBC); K(".", 0xBE); K("/", 0xBF); K("Shift", 0xA1, 2.75f);
            Row(0, r + 4); K("Ctrl", 0xA2, 1.25f); K("Win", 0x5B, 1.25f); K("Alt", 0xA4, 1.25f); K("Space", 0x20, 6.25f);
            K("Alt", 0xA5, 1.25f); K("Win", 0x5C, 1.25f); K("Menu", 0x5D, 1.25f); K("Ctrl", 0xA3, 1.25f);
        }

        void NavBlock(float nx)
        {
            float r = 1.25f;
            Row(nx, 0); K("PrtSc", 0x2C); K("ScrLk", 0x91); K("Pause", 0x13);
            Row(nx, r); K("Ins", 0x2D); K("Home", 0x24); K("PgUp", 0x21);
            Row(nx, r + 1); K("Del", 0x2E); K("End", 0x23); K("PgDn", 0x22);
            Row(nx + 1, r + 3); K("↑", 0x26);
            Row(nx, r + 4); K("←", 0x25); K("↓", 0x28); K("→", 0x27);
        }

        void NumBlock(float x)
        {
            float r = 1.25f;
            Row(x, r); K("Num", 0x90); K("/", 0x6F); K("*", 0x6A); K("-", 0x6D);
            Row(x, r + 1); K("7", 0x67); K("8", 0x68); K("9", 0x69);
            Row(x, r + 2); K("4", 0x64); K("5", 0x65); K("6", 0x66);
            Row(x, r + 3); K("1", 0x61); K("2", 0x62); K("3", 0x63);
            Row(x, r + 4); K("0", 0x60, 2f); K(".", 0x6E);
            Add("+", 0x6B, x + 3, r + 1, 1, 2);
            Add("Ent", 0x0E, x + 3, r + 3, 1, 2); // 0x0E = Enter bên numpad (vk giả)
        }

        public static KbLayout Keyboard(string name)
        {
            var b = new KbLayout();
            switch (name)
            {
                case "full104": b.MainBlock(true); b.NavBlock(15.25f); b.NumBlock(18.5f); break;
                case "full": b.MainBlock(true); b.NavBlock(15.25f); break;
                case "main": b.MainBlock(true); break;
                case "compact":
                    b.Row(0, 0); b.K("Esc", 0x1B); for (int i = 1; i <= 6; i++) b.K(i.ToString(), 0x30 + i);
                    b.Row(0, 1); b.K("Tab", 0x09, 1.5f); b.Letters("QWERTY");
                    b.Row(0, 2); b.K("Caps", 0x14, 1.75f); b.Letters("ASDFGH");
                    b.Row(0, 3); b.K("Shift", 0xA0, 2.25f); b.Letters("ZXCVB");
                    b.Row(0, 4); b.K("Ctrl", 0xA2, 1.25f); b.K("Alt", 0xA4, 1.25f); b.K("Space", 0x20, 5f);
                    break;
                case "wasd":
                    b.Row(0, 0); b.K("1", 0x31); b.K("2", 0x32); b.K("3", 0x33); b.K("4", 0x34);
                    b.Row(0, 1); b.K("Q", 'Q'); b.K("W", 'W'); b.K("E", 'E'); b.K("R", 'R');
                    b.Row(0, 2); b.K("A", 'A'); b.K("S", 'S'); b.K("D", 'D'); b.K("F", 'F');
                    b.Row(0, 3); b.K("Shift", 0xA0, 1.5f); b.K("C", 'C'); b.K("Ctrl", 0xA2, 1.5f);
                    b.Row(0, 4); b.K("Space", 0x20, 4f);
                    break;
                case "arrows":
                    b.Row(1, 0); b.K("↑", 0x26);
                    b.Row(0, 1); b.K("←", 0x25); b.K("↓", 0x28); b.K("→", 0x27);
                    b.Row(0, 2.25f); b.K("Z", 'Z'); b.K("X", 'X'); b.K("C", 'C');
                    b.Row(0, 3.25f); b.K("Shift", 0xA0, 1.5f); b.K("Space", 0x20, 1.5f);
                    break;
            }
            return b;
        }

        // ---- chuột: thân 3x5 ----
        public void Mouse(float x0, float y0, bool move)
        {
            Add("", -1, x0, y0, 3f, 5f).Kind = 8;
            Add("LMB", 1, x0, y0, 1.2f, 2f);
            Add("RMB", 2, x0 + 1.8f, y0, 1.2f, 2f);
            Add("▲", 1001, x0 + 1.2f, y0, 0.6f, 0.65f);
            Add("M", 4, x0 + 1.2f, y0 + 0.65f, 0.6f, 0.7f);
            Add("▼", 1002, x0 + 1.2f, y0 + 1.35f, 0.6f, 0.65f);
            Add("X2", 6, x0, y0 + 2.3f, 0.75f, 0.8f);
            Add("X1", 5, x0, y0 + 3.1f, 0.75f, 0.8f);
            if (move) Add("", -2, x0 + 0.95f, y0 + 2.45f, 1.9f, 1.9f).Kind = 7; // hướng di chuyển chuột
        }

        // ---- tay cầm: 9x6 (nhãn nút đổi theo kiểu Xbox / PlayStation / Nintendo) ----
        public void Gamepad(float x0, float y0)
        {
            Add("", Pad | 0x400, x0 + 0.4f, y0, 2f, 0.6f).Kind = 4;
            Add("", Pad | 0x800, x0 + 6.6f, y0, 2f, 0.6f).Kind = 5;
            Add("", -1, x0, y0 + 1f, 9f, 5f).Kind = 9;
            Add("", Pad | 0x100, x0 + 0.4f, y0 + 0.7f, 2f, 0.6f);
            Add("", Pad | 0x200, x0 + 6.6f, y0 + 0.7f, 2f, 0.6f);
            Add("", Pad | 0x20000, x0 + 3.3f, y0 + 1.2f, 2.4f, 0.75f).PsOnly = true;
            Add("", Pad | 0x40, x0 + 0.7f, y0 + 1.6f, 2f, 2f).Kind = 2;
            Add("", Pad | 0x80, x0 + 5f, y0 + 3.55f, 1.9f, 1.9f).Kind = 3;
            Add("", Pad | 0x1, x0 + 2.55f, y0 + 3.55f, 0.7f, 0.7f);
            Add("", Pad | 0x4, x0 + 1.85f, y0 + 4.25f, 0.7f, 0.7f);
            Add("", Pad | 0x8, x0 + 3.25f, y0 + 4.25f, 0.7f, 0.7f);
            Add("", Pad | 0x2, x0 + 2.55f, y0 + 4.95f, 0.7f, 0.7f);
            Add("", Pad | 0x20, x0 + 3.1f, y0 + 2.15f, 1.1f, 0.6f);
            Add("", Pad | 0x10, x0 + 4.8f, y0 + 2.15f, 1.1f, 0.6f);
            Add("", Pad | 0x10000, x0 + 4.15f, y0 + 2.9f, 0.7f, 0.7f).Kind = 1;
            Add("", Pad | 0x8000, x0 + 7.0f, y0 + 1.45f, 0.7f, 0.7f).Kind = 1;
            Add("", Pad | 0x4000, x0 + 6.3f, y0 + 2.15f, 0.7f, 0.7f).Kind = 1;
            Add("", Pad | 0x2000, x0 + 7.7f, y0 + 2.15f, 0.7f, 0.7f).Kind = 1;
            Add("", Pad | 0x1000, x0 + 7.0f, y0 + 2.85f, 0.7f, 0.7f).Kind = 1;
        }

        public static KbLayout Build(string kb, bool mouse, bool pad, bool move)
        {
            var b = kb == "custom" ? Custom() : Keyboard(kb);
            if (mouse) { float x = b.W > 0 ? b.W + 0.5f : 0f; b.Mouse(x, Math.Max(0f, b.H - 5f), move); }
            if (pad) { float x = b.W > 0 ? b.W + 0.5f : 0f; b.Gamepad(x, Math.Max(0f, b.H - 6f)); }
            return b;
        }

        // ---------- bố cục tự tạo (custom_layout.txt) ----------
        public static string CustomPath;
        public static string CustomError;
        static Dictionary<string, int> names;

        public static int ParseKey(string t)
        {
            t = t.Trim();
            if (t.Length == 0) return 0;
            if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                int v; if (int.TryParse(t.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return v;
                return 0;
            }
            if (names == null)
            {
                names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < 24; i++) names["F" + (i + 1)] = 0x70 + i;
                for (int i = 0; i < 10; i++) names["Num" + i] = 0x60 + i;
                string[] nm = { "Esc","Tab","Caps","CapsLock","Shift","LShift","RShift","Ctrl","LCtrl","RCtrl","Alt","LAlt","RAlt","Win","LWin","RWin","Menu",
                    "Space","Enter","Back","Backspace","Up","Down","Left","Right","Ins","Insert","Del","Delete","Home","End","PgUp","PgDn","PageUp","PageDown",
                    "PrtSc","ScrLk","Pause","NumLock","NumEnter","Num/","Num*","Num-","Num+","Num.",
                    "LMB","RMB","MMB","X1","X2","WheelUp","WheelDown",
                    "PadA","PadB","PadX","PadY","LB","RB","LT","RT","View","Back(pad)","Start","L3","R3","DUp","DDown","DLeft","DRight","Guide","Touchpad" };
                int P = Pad;
                int[] vk = { 0x1B,0x09,0x14,0x14,0xA0,0xA0,0xA1,0xA2,0xA2,0xA3,0xA4,0xA4,0xA5,0x5B,0x5B,0x5C,0x5D,
                    0x20,0x0D,0x08,0x08,0x26,0x28,0x25,0x27,0x2D,0x2D,0x2E,0x2E,0x24,0x23,0x21,0x22,0x21,0x22,
                    0x2C,0x91,0x13,0x90,0x0E,0x6F,0x6A,0x6D,0x6B,0x6E,
                    1,2,4,5,6,1001,1002,
                    P|0x1000,P|0x2000,P|0x4000,P|0x8000,P|0x100,P|0x200,P|0x400,P|0x800,P|0x20,P|0x20,P|0x10,P|0x40,P|0x80,P|0x1,P|0x2,P|0x4,P|0x8,P|0x10000,P|0x20000 };
                for (int i = 0; i < nm.Length; i++) names[nm[i]] = vk[i];
                string sym = "`-=[]\\;',./"; int[] sv = { 0xC0, 0xBD, 0xBB, 0xDB, 0xDD, 0xDC, 0xBA, 0xDE, 0xBC, 0xBE, 0xBF };
                for (int i = 0; i < sym.Length; i++) names[sym[i].ToString()] = sv[i];
            }
            int r;
            if (names.TryGetValue(t, out r)) return r;
            if (t.Length == 1 && char.IsLetterOrDigit(t[0])) return char.ToUpperInvariant(t[0]);
            return 0;
        }

        public const string CustomTemplateEn =
@"# Custom layout for KeyOverlay
# One key per line: Label | Key | X | Y | Width | Height | (optional: round)
#  - X, Y, Width, Height are in key units (1 = one normal key); decimals like 1.5 are fine
#  - Key: a letter/digit (W, 1), a key name (Space, Shift, LCtrl, RAlt, Enter, Tab, Esc, F1..F24, Up, Down, Left, Right,
#    Num0..Num9, NumEnter), a mouse button (LMB, RMB, MMB, X1, X2, WheelUp, WheelDown),
#    a gamepad button (PadA, PadB, PadX, PadY, LB, RB, LT, RT, View, Start, L3, R3, DUp, DDown, DLeft, DRight), or a hex code like 0x41
#  - Lines starting with # are comments
# Save the file, then choose menu Keyboard > Reload custom layout.

# Example: MOBA / action game layout
Q | Q | 0 | 0
W | W | 1 | 0
E | E | 2 | 0
R | R | 3 | 0
D | D | 4.5 | 0
F | F | 5.5 | 0
1 | 1 | 0 | 1.2 | 0.8 | 0.8
2 | 2 | 0.8 | 1.2 | 0.8 | 0.8
3 | 3 | 1.6 | 1.2 | 0.8 | 0.8
4 | 4 | 2.4 | 1.2 | 0.8 | 0.8
B | B | 3.4 | 1.2 | 0.8 | 0.8
Tab | Tab | 4.4 | 1.2 | 1.4 | 0.8
Space | Space | 0 | 2.2 | 4 | 0.9
Mouse L | LMB | 4.2 | 2.2 | 1.4 | 0.9
Mouse R | RMB | 5.6 | 2.2 | 1.4 | 0.9
";

        public const string CustomTemplate =
@"# Bố cục tự tạo cho KeyOverlay
# Mỗi dòng: Nhãn | Phím | X | Y | Rộng | Cao | (tùy chọn: round)
#  - X, Y, Rộng, Cao tính bằng ô phím (1 = một phím thường), có thể dùng số lẻ như 1.5
#  - Phím: chữ/số (W, 1), tên phím (Space, Shift, LCtrl, RAlt, Enter, Tab, Esc, F1..F24, Up, Down, Left, Right,
#    Num0..Num9, NumEnter), nút chuột (LMB, RMB, MMB, X1, X2, WheelUp, WheelDown),
#    nút tay cầm (PadA, PadB, PadX, PadY, LB, RB, LT, RT, View, Start, L3, R3, DUp, DDown, DLeft, DRight), hoặc mã hex 0x41
#  - Dòng bắt đầu bằng # là ghi chú
# Sửa xong lưu file, rồi chọn menu Bàn phím > Tải lại bố cục tự tạo.

# Ví dụ: bố cục game MOBA / hành động
Q | Q | 0 | 0
W | W | 1 | 0
E | E | 2 | 0
R | R | 3 | 0
D | D | 4.5 | 0
F | F | 5.5 | 0
1 | 1 | 0 | 1.2 | 0.8 | 0.8
2 | 2 | 0.8 | 1.2 | 0.8 | 0.8
3 | 3 | 1.6 | 1.2 | 0.8 | 0.8
4 | 4 | 2.4 | 1.2 | 0.8 | 0.8
B | B | 3.4 | 1.2 | 0.8 | 0.8
Tab | Tab | 4.4 | 1.2 | 1.4 | 0.8
Space | Space | 0 | 2.2 | 4 | 0.9
Chuột trái | LMB | 4.2 | 2.2 | 1.4 | 0.9
Chuột phải | RMB | 5.6 | 2.2 | 1.4 | 0.9
";

        static KbLayout Custom()
        {
            var b = new KbLayout(); CustomError = null;
            var ci = CultureInfo.InvariantCulture;
            try
            {
                if (CustomPath == null || !File.Exists(CustomPath)) { CustomError = L.T("Chưa có file custom_layout.txt (menu Bàn phím > Mở file bố cục tự tạo).", "custom_layout.txt not found (menu Keyboard > Open custom layout file)."); return b; }
                int ln = 0;
                foreach (var raw in File.ReadAllLines(CustomPath))
                {
                    ln++;
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    var p = line.Split('|');
                    if (p.Length < 4) { if (CustomError == null) CustomError = L.T("Dòng ", "Line ") + ln + L.T(": thiếu cột", ": missing columns"); continue; }
                    int vk = ParseKey(p[1]);
                    float x, y, w = 1, h = 1;
                    if (vk == 0 || !float.TryParse(p[2].Trim(), NumberStyles.Float, ci, out x) || !float.TryParse(p[3].Trim(), NumberStyles.Float, ci, out y))
                    { if (CustomError == null) CustomError = L.T("Dòng ", "Line ") + ln + L.T(": không hiểu \"", ": can't read \"") + line + "\""; continue; }
                    if (p.Length > 4) float.TryParse(p[4].Trim(), NumberStyles.Float, ci, out w);
                    if (p.Length > 5) float.TryParse(p[5].Trim(), NumberStyles.Float, ci, out h);
                    var k = b.Add(p[0].Trim(), vk, x, y, Math.Max(0.3f, w), Math.Max(0.3f, h));
                    if (p.Length > 6 && p[6].Trim().Equals("round", StringComparison.OrdinalIgnoreCase)) k.Kind = 1;
                }
            }
            catch (Exception ex) { CustomError = ex.Message; }
            return b;
        }
    }

    // ======================================================================
    //  Trạng thái
    // ======================================================================
    class KeyState { public bool Down; public DateTime DownAt, UpAt = DateTime.MinValue; public int Count; }
    class HistItem { public string Text; public int Vk, Count; public DateTime T; public double Hold = -1; }
    class PadState { public int Buttons; public float LX, LY, RX, RY, LT, RT; }
    class PadDev
    {
        public string Api, Name, Style; public int Index, Axes; public Engine.JOYCAPSW Caps;
        public string Key { get { return Api + ":" + Index; } }
    }

    // ======================================================================
    //  Engine: hook bàn phím/chuột, đọc tay cầm, thống kê, cài đặt, quản lý các khung
    // ======================================================================
    class Engine : ApplicationContext
    {
        // ---------- Win32 ----------
        delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

        // XInput
        [StructLayout(LayoutKind.Sequential)] struct XPad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [StructLayout(LayoutKind.Sequential)] struct XState { public uint Packet; public XPad Pad; }
        [StructLayout(LayoutKind.Sequential)] struct XCaps { public byte Type, SubType; public ushort Flags; public XPad Pad; public ushort VibL, VibR; }
        [DllImport("xinput1_4.dll")] static extern int XInputGetState(int idx, out XState s);
        [DllImport("xinput1_4.dll")] static extern int XInputGetCapabilities(int idx, int flags, out XCaps c);

        // WinMM (DirectInput / HID: tay cầm PS4, PS5, Switch Pro, tay cầm thường...)
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct JOYCAPSW
        {
            public ushort wMid, wPid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public uint wXmin, wXmax, wYmin, wYmax, wZmin, wZmax, wNumButtons, wPeriodMin, wPeriodMax,
                wRmin, wRmax, wUmin, wUmax, wVmin, wVmax, wCaps, wMaxAxes, wNumAxes, wMaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szRegKey;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szOEMVxD;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct JOYINFOEX { public uint dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2; }
        [DllImport("winmm.dll")] static extern uint joyGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern uint joyGetDevCapsW(UIntPtr id, ref JOYCAPSW caps, uint size);
        [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JOYINFOEX info);

        // ---------- màu ----------
        public static readonly Color[] Accents = { Color.FromArgb(255, 176, 0), Color.FromArgb(0, 200, 255), Color.FromArgb(70, 220, 100), Color.FromArgb(255, 80, 130), Color.FromArgb(240, 240, 245) };
        public static string[] AccentNames { get { return L.En ? new[] { "Orange", "Blue", "Green", "Pink", "White" } : new[] { "Cam", "Xanh dương", "Xanh lá", "Hồng", "Trắng" }; } }
        public static Color KeyIdle = Color.FromArgb(40, 40, 46), KeyBorder = Color.FromArgb(78, 78, 90),
            TextIdle = Color.FromArgb(215, 215, 222), BodyFill = Color.FromArgb(30, 30, 35);
        public static readonly Color ClearKey = Color.FromArgb(12, 12, 14);
        public static readonly Color[] ChromaColors = { Color.FromArgb(0, 255, 0), Color.FromArgb(0, 0, 255), Color.FromArgb(255, 0, 255), Color.FromArgb(0, 0, 0) };
        public static string[] ChromaNames { get { return L.En ? new[] { "Green (#00FF00)", "Blue (#0000FF)", "Magenta (#FF00FF)", "Black (#000000)" } : new[] { "Xanh lá (#00FF00)", "Xanh dương (#0000FF)", "Hồng (#FF00FF)", "Đen (#000000)" }; } }

        public void ApplyTheme()
        {
            switch (Theme)
            {
                case "light":
                    KeyIdle = Color.FromArgb(232, 232, 238); KeyBorder = Color.FromArgb(160, 160, 172);
                    TextIdle = Color.FromArgb(40, 40, 50); BodyFill = Color.FromArgb(212, 212, 220); break;
                case "outline":
                    KeyIdle = Color.FromArgb(40, 40, 46); KeyBorder = Color.FromArgb(205, 205, 215);
                    TextIdle = Color.FromArgb(235, 235, 240); BodyFill = Color.FromArgb(30, 30, 35); break;
                default:
                    KeyIdle = Color.FromArgb(40, 40, 46); KeyBorder = Color.FromArgb(78, 78, 90);
                    TextIdle = Color.FromArgb(215, 215, 222); BodyFill = Color.FromArgb(30, 30, 35); break;
            }
        }

        // màu nền khung: trong suốt (ClearKey) hoặc màu chroma cho OBS
        public Color Bg() { return Chroma ? ChromaColors[ChromaIdx] : ClearKey; }
        public const double FadeMs = 300, HistSec = 4, StatWindowSec = 10;

        // ---------- cài đặt ----------
        public string Mode = "combined", KbName = "full", PadStyle = "auto", PadPick = "auto";
        public bool ShowMouse = true, ShowPad, ShowStats = true, ShowHistory, Heatmap, HeatCounts = true, HoldTime = true, Locked, Hidden;
        public bool Chroma, Ghost, ShowMove = true, Ripple = true, IdleHidden;
        public int ChromaIdx, AutoHideSec;
        public string Theme = "dark", Lang = "auto";
        public DateTime LastInput = DateTime.Now, SessionStart = DateTime.Now;
        public int TotalPresses;
        public float MoveX, MoveY; int accDX, accDY, lastMX = int.MinValue, lastMY; int lastSec = -1;
        public int AccentIdx; public double Opacity = 1.0;
        Dictionary<string, float[]> winPos = new Dictionary<string, float[]>(); // id -> x, y, scale

        // ---------- trạng thái ----------
        Dictionary<int, KeyState> states = new Dictionary<int, KeyState>();
        public List<HistItem> Hist = new List<HistItem>();
        List<DateTime> actTimes = new List<DateTime>(), charTimes = new List<DateTime>();
        public int StatWpm, StatApm, StatKps, StatPeakKps;
        public PadState Pad = new PadState(); public PadDev CurPad;
        List<PadDev> padList = new List<PadDev>(); DateTime lastScan = DateTime.MinValue;
        bool xinputOk = true, winmmOk = true;

        Dictionary<string, OverlayWindow> wins = new Dictionary<string, OverlayWindow>();
        public ContextMenuStrip Menu;
        NotifyIcon tray; Timer timer; int tick, histVis; long holdBucket; bool posDirty;
        List<Action> pending = new List<Action>();
        HookProc kbProc, msProc; IntPtr kbHook, msHook;
        string iniPath, baseDir;

        public Engine()
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory;
            iniPath = Path.Combine(baseDir, "KeyOverlay.ini");
            KbLayout.CustomPath = Path.Combine(baseDir, "custom_layout.txt");
            LoadSettings();
            SetLang(Lang);
            ApplyTheme();

            Menu = new ContextMenuStrip();
            Menu.Opening += (s, e) => { BuildMenu(Menu.SourceControl as OverlayWindow); e.Cancel = false; };
            BuildMenu(null);
            tray = new NotifyIcon { Icon = MakeIcon(), Text = TrayText(), Visible = true, ContextMenuStrip = Menu };
            tray.DoubleClick += (s, e) => ToggleLock();

            RebuildWindows();

            kbProc = KbHook; msProc = MsHook;
            IntPtr mod = GetModuleHandle(null);
            kbHook = SetWindowsHookEx(13, kbProc, mod, 0);
            msHook = SetWindowsHookEx(14, msProc, mod, 0);
            if (kbHook == IntPtr.Zero) MessageBox.Show(L.T("Không cài được keyboard hook.", "Couldn't install the keyboard hook."), App.Name);

            timer = new Timer { Interval = 16 };
            timer.Tick += OnTick; timer.Start();
        }

        public void Quit()
        {
            SaveSettings();
            timer.Stop();
            if (kbHook != IntPtr.Zero) UnhookWindowsHookEx(kbHook);
            if (msHook != IntPtr.Zero) UnhookWindowsHookEx(msHook);
            tray.Visible = false; tray.Dispose();
            foreach (var w in new List<OverlayWindow>(wins.Values)) w.Close();
            ExitThread();
        }

        // ================= khung (cửa sổ) =================
        List<string> NeededWindows()
        {
            var l = new List<string>();
            if (Mode == "combined") { l.Add("main"); return l; }
            if (KbName != "none") l.Add("kb");
            if (ShowMouse) l.Add("mouse");
            if (ShowPad) l.Add("pad");
            if (ShowStats) l.Add("stats");
            if (ShowHistory) l.Add("hist");
            if (l.Count == 0) l.Add("kb");
            return l;
        }

        public static string WinTitle(string id)
        {
            switch (id)
            {
                case "kb": return L.T("Bàn phím", "Keyboard"); case "mouse": return L.T("Chuột", "Mouse"); case "pad": return L.T("Tay cầm", "Gamepad");
                case "stats": return "WPM / APM"; case "hist": return L.T("Lịch sử phím", "Key history"); default: return L.T("Khung chung", "Overlay");
            }
        }

        void Configure(OverlayWindow w)
        {
            switch (w.Id)
            {
                case "main":
                    {
                        var l = KbLayout.Build(KbName, ShowMouse, ShowPad, ShowMove);
                        if (l.Keys.Count == 0 && !ShowStats && !ShowHistory) l = KbLayout.Build("full", false, false, false);
                        w.Setup(l, ShowStats, ShowHistory); break;
                    }
                case "kb": w.Setup(KbLayout.Build(KbName == "none" ? "full" : KbName, false, false, false), false, false); break;
                case "mouse": w.Setup(KbLayout.Build("none", true, false, ShowMove), false, false); break;
                case "pad": w.Setup(KbLayout.Build("none", false, true, false), false, false); break;
                case "stats": w.Setup(new KbLayout(), true, false); break;
                case "hist": w.Setup(new KbLayout(), false, true); break;
            }
        }

        public void RebuildWindows()
        {
            var need = NeededWindows();
            foreach (var id in new List<string>(wins.Keys))
                if (!need.Contains(id)) { RememberPos(wins[id]); wins[id].Close(); wins.Remove(id); }

            var wa = Screen.PrimaryScreen.WorkingArea;
            int nextX = wa.Left + 20;
            foreach (var id in need)
            {
                OverlayWindow w; bool isNew = false;
                if (!wins.TryGetValue(id, out w)) { w = new OverlayWindow(this, id); wins[id] = w; isNew = true; }
                float[] p; winPos.TryGetValue(id, out p);
                if (isNew && p != null) w.Zoom = p[2];
                Configure(w);
                if (isNew)
                {
                    var loc = p != null ? new Point((int)p[0], (int)p[1]) : Point.Empty;
                    if (p != null && OnScreen(loc)) w.Location = loc;
                    else w.Location = new Point(nextX, wa.Bottom - w.Height - 20);
                }
                nextX = Math.Max(nextX, w.Right + 10);
                w.Opacity = Chroma ? 1.0 : Opacity;
                if (!Hidden && !w.Visible) w.Show();
            }
            Invalidate();
        }

        void RememberPos(OverlayWindow w) { winPos[w.Id] = new float[] { w.Left, w.Top, w.Zoom }; }
        public void MarkMoved() { posDirty = true; }

        // vẽ lại toàn bộ (đổi cài đặt...): bỏ cache lớp tĩnh
        public void Invalidate() { foreach (var w in wins.Values) { w.DropCache(); w.Invalidate(); } }
        // chỉ vẽ lại phần thay đổi
        void InvKey(int vk) { foreach (var w in wins.Values) w.InvalidateVk(vk); }
        void InvKinds(int a, int b) { foreach (var w in wins.Values) w.InvalidateKinds(a, b); }
        void InvRows(bool stats, bool hist) { foreach (var w in wins.Values) w.InvalidateRows(stats, hist); }

        void ToggleLock()
        {
            Locked = !Locked;
            foreach (var w in wins.Values) w.ApplyLock();
            tray.ShowBalloonTip(1200, App.Name, Locked ? L.T("Đã khóa: click xuyên qua overlay. Ctrl+Alt+K hoặc icon khay để mở.", "Locked: clicks pass through the overlay. Press Ctrl+Alt+K or use the tray icon to unlock.") : L.T("Đã mở khóa: kéo để di chuyển, chuột phải để chỉnh.", "Unlocked: drag to move, right-click for options."), ToolTipIcon.None);
        }

        void ToggleVisible()
        {
            Hidden = !Hidden;
            foreach (var w in wins.Values) { if (Hidden) w.Hide(); else { w.Show(); w.BringTop(); } }
        }

        // ================= hook =================
        IntPtr KbHook(int n, IntPtr w, IntPtr l)
        {
            if (n >= 0)
            {
                int vk = Marshal.ReadInt32(l);
                int flags = Marshal.ReadInt32(l, 8);
                bool ext = (flags & 1) != 0;
                if (vk == 0x0D && ext) vk = 0x0E; // Enter bên numpad
                else if (!ext) vk = NumpadNav(vk);
                int msg = w.ToInt32();
                if (msg == 0x100 || msg == 0x104) OnKey(vk, true);
                else if (msg == 0x101 || msg == 0x105) OnKey(vk, false);
            }
            return CallNextHookEx(kbHook, n, w, l);
        }

        // NumLock tắt: phím numpad gửi mã Home/End... nhưng không có cờ extended -> đổi về phím numpad
        static int NumpadNav(int vk)
        {
            switch (vk)
            {
                case 0x2D: return 0x60; case 0x23: return 0x61; case 0x28: return 0x62; case 0x22: return 0x63;
                case 0x25: return 0x64; case 0x0C: return 0x65; case 0x27: return 0x66; case 0x24: return 0x67;
                case 0x26: return 0x68; case 0x21: return 0x69; case 0x2E: return 0x6E;
            }
            return vk;
        }

        IntPtr MsHook(int n, IntPtr w, IntPtr l)
        {
            if (n >= 0)
            {
                int msg = w.ToInt32();
                switch (msg)
                {
                    case 0x200:
                        {
                            int x = Marshal.ReadInt32(l), y = Marshal.ReadInt32(l, 4);
                            if (lastMX != int.MinValue) { accDX += x - lastMX; accDY += y - lastMY; }
                            lastMX = x; lastMY = y; break;
                        }
                    case 0x201: OnKey(1, true); break;
                    case 0x202: OnKey(1, false); break;
                    case 0x204: OnKey(2, true); break;
                    case 0x205: OnKey(2, false); break;
                    case 0x207: OnKey(4, true); break;
                    case 0x208: OnKey(4, false); break;
                    case 0x20B:
                    case 0x20C:
                        {
                            int xb = (Marshal.ReadInt32(l, 8) >> 16) & 0xFFFF;
                            OnKey(xb == 1 ? 5 : 6, msg == 0x20B); break;
                        }
                    case 0x20A:
                        {
                            short delta = (short)((Marshal.ReadInt32(l, 8) >> 16) & 0xFFFF);
                            Flash(delta > 0 ? 1001 : 1002); break;
                        }
                }
            }
            return CallNextHookEx(msHook, n, w, l);
        }

        // ================= xử lý phím =================
        public KeyState State(int vk)
        {
            KeyState s;
            if (!states.TryGetValue(vk, out s)) states[vk] = s = new KeyState();
            return s;
        }
        public KeyState Peek(int vk) { KeyState s; states.TryGetValue(vk, out s); return s; }

        bool IsDown(int vk) { KeyState s; return states.TryGetValue(vk, out s) && s.Down; }
        bool CtrlDown() { return IsDown(0xA2) || IsDown(0xA3); }
        bool AltDown() { return IsDown(0xA4) || IsDown(0xA5); }
        bool ShiftDown() { return IsDown(0xA0) || IsDown(0xA1); }
        bool WinDown() { return IsDown(0x5B) || IsDown(0x5C); }
        static bool IsMod(int vk) { return (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C; }
        static bool IsTypingKey(int vk)
        {
            return (vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A) || vk == 0x20
                || (vk >= 0xBA && vk <= 0xC0) || (vk >= 0xDB && vk <= 0xDE) || (vk >= 0x60 && vk <= 0x6F);
        }

        void OnKey(int vk, bool down)
        {
            if (vk == 0x10) vk = 0xA0; else if (vk == 0x11) vk = 0xA2; else if (vk == 0x12) vk = 0xA4;
            DateTime now = DateTime.Now;
            var st = State(vk);
            if (down)
            {
                if (st.Down) return; // auto-repeat
                st.Down = true; st.DownAt = now; st.Count++;
                LastInput = now;
                if (!IsMod(vk)) TotalPresses++;
                if (!IsMod(vk)) actTimes.Add(now);
                if (IsTypingKey(vk) && !CtrlDown() && !AltDown() && !WinDown()) charTimes.Add(now);
                if (vk == 0x4B && CtrlDown() && AltDown()) pending.Add(ToggleLock);
                else if (vk == 0x48 && CtrlDown() && AltDown()) pending.Add(ToggleVisible);
                else if (vk == 0x52 && CtrlDown() && AltDown()) pending.Add(ResetSession);
                else if (vk == 0x47 && CtrlDown() && AltDown()) pending.Add(ToggleChroma);
                AddHist(vk, ComboText(vk), now);
            }
            else
            {
                if (!st.Down) return;
                st.Down = false; st.UpAt = now;
                double held = (now - st.DownAt).TotalSeconds;
                if (HoldTime && held >= 0.5)
                    for (int i = Hist.Count - 1; i >= 0 && i >= Hist.Count - 30; i--)
                        if (Hist[i].Vk == vk) { if (Hist[i].Hold < 0) Hist[i].Hold = held; break; }
            }
            InvKey(vk); InvRows(true, true);
        }

        void Flash(int vk)
        {
            DateTime now = DateTime.Now;
            var st = State(vk); st.Down = false; st.UpAt = now; st.Count++; LastInput = now; TotalPresses++;
            AddHist(vk, ComboText(vk), now);
            InvKey(vk); InvRows(true, true);
        }

        public string VkName(int vk)
        {
            switch (vk)
            {
                case 1: return "LMB"; case 2: return "RMB"; case 4: return "MMB";
                case 5: return "X1"; case 6: return "X2";
                case 1001: return L.T("Lăn↑", "Wheel↑"); case 1002: return L.T("Lăn↓", "Wheel↓");
                case 0x0E: return "NumEnter";
                case 0x6A: return "Num*"; case 0x6B: return "Num+"; case 0x6D: return "Num-"; case 0x6E: return "Num."; case 0x6F: return "Num/";
                case 0x90: return "NumLock";
                case 0x08: return "Backspace"; case 0x14: return "Caps"; case 0x1B: return "Esc"; case 0x20: return "Space";
                case 0x0D: return "Enter"; case 0x09: return "Tab";
                case 0xA0: case 0xA1: return "Shift"; case 0xA2: case 0xA3: return "Ctrl"; case 0xA4: case 0xA5: return "Alt";
                case 0x5B: case 0x5C: return "Win";
                case 0x25: return "←"; case 0x26: return "↑"; case 0x27: return "→"; case 0x28: return "↓";
                case 0xC0: return "`"; case 0xBD: return "-"; case 0xBB: return "="; case 0xDB: return "["; case 0xDD: return "]";
                case 0xDC: return "\\"; case 0xBA: return ";"; case 0xDE: return "'"; case 0xBC: return ","; case 0xBE: return "."; case 0xBF: return "/";
            }
            if (vk >= KbLayout.Pad) return PadLabel(vk);
            if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60);
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            return ((Keys)vk).ToString();
        }

        string ComboText(int vk)
        {
            string name = VkName(vk);
            if (IsMod(vk) || vk >= KbLayout.Pad) return name;
            string pre = "";
            if (CtrlDown()) pre += "Ctrl+";
            if (AltDown()) pre += "Alt+";
            if (ShiftDown()) pre += "Shift+";
            if (WinDown()) pre += "Win+";
            return pre + name;
        }

        void AddHist(int vk, string text, DateTime now)
        {
            var last = Hist.Count > 0 ? Hist[Hist.Count - 1] : null;
            if (last != null && last.Text == text && last.Hold < 0 && (now - last.T).TotalMilliseconds < 1000) { last.Count++; last.T = now; }
            else { Hist.Add(new HistItem { Vk = vk, Text = text, Count = 1, T = now }); if (Hist.Count > 60) Hist.RemoveAt(0); }
        }

        public int MaxCount(KbLayout l)
        {
            int m = 0;
            foreach (var k in l.Keys) { if (k.Vk < 0) continue; var s = Peek(k.Vk); if (s != null && s.Count > m) m = s.Count; }
            return m;
        }

        // ================= tay cầm =================
        static readonly int[] PadBits = { 0x1, 0x2, 0x4, 0x8, 0x10, 0x20, 0x40, 0x80, 0x100, 0x200, 0x400, 0x800, 0x1000, 0x2000, 0x4000, 0x8000, 0x10000, 0x20000 };
        // thứ tự nút DirectInput -> vị trí nút kiểu Xbox
        static readonly int[] MapPs = { 0x4000, 0x1000, 0x2000, 0x8000, 0x100, 0x200, 0x400, 0x800, 0x20, 0x10, 0x40, 0x80, 0x10000, 0x20000 };
        static readonly int[] MapNin = { 0x1000, 0x2000, 0x4000, 0x8000, 0x100, 0x200, 0x400, 0x800, 0x20, 0x10, 0x40, 0x80, 0x10000, 0x20000 };

        public string EffStyle() { return PadStyle != "auto" ? PadStyle : (CurPad != null ? CurPad.Style : "xbox"); }

        public string PadLabel(int vk)
        {
            int bit = vk & 0xFFFFF;
            switch (bit)
            {
                case 0x1: return "↑"; case 0x2: return "↓"; case 0x4: return "←"; case 0x8: return "→";
                case 0x40: return "L"; case 0x80: return "R";
            }
            string st = EffStyle();
            if (st == "ps")
                switch (bit)
                {
                    case 0x1000: return "×"; case 0x2000: return "○"; case 0x4000: return "□"; case 0x8000: return "△";
                    case 0x100: return "L1"; case 0x200: return "R1"; case 0x400: return "L2"; case 0x800: return "R2";
                    case 0x20: return "Share"; case 0x10: return "Options"; case 0x10000: return "PS"; case 0x20000: return "Touchpad";
                }
            if (st == "nintendo")
                switch (bit)
                {
                    case 0x1000: return "B"; case 0x2000: return "A"; case 0x4000: return "Y"; case 0x8000: return "X";
                    case 0x100: return "L"; case 0x200: return "R"; case 0x400: return "ZL"; case 0x800: return "ZR";
                    case 0x20: return "−"; case 0x10: return "+"; case 0x10000: return "Home"; case 0x20000: return "Cap";
                }
            switch (bit)
            {
                case 0x1000: return "A"; case 0x2000: return "B"; case 0x4000: return "X"; case 0x8000: return "Y";
                case 0x100: return "LB"; case 0x200: return "RB"; case 0x400: return "LT"; case 0x800: return "RT";
                case 0x20: return "View"; case 0x10: return "Menu"; case 0x10000: return "Guide"; case 0x20000: return "Touch";
            }
            return "?";
        }

        public Color PadColor(int vk)
        {
            int bit = vk & 0xFFFFF; string st = EffStyle();
            if (st == "xbox")
                switch (bit)
                {
                    case 0x1000: return Color.FromArgb(90, 220, 110); case 0x2000: return Color.FromArgb(255, 90, 90);
                    case 0x4000: return Color.FromArgb(80, 160, 255); case 0x8000: return Color.FromArgb(250, 205, 60);
                }
            if (st == "ps")
                switch (bit)
                {
                    case 0x1000: return Color.FromArgb(130, 175, 245); case 0x2000: return Color.FromArgb(245, 105, 115);
                    case 0x4000: return Color.FromArgb(225, 135, 205); case 0x8000: return Color.FromArgb(70, 215, 165);
                }
            return TextIdle;
        }

        public string PadStatusText()
        {
            if (CurPad != null) return CurPad.Name;
            if (!xinputOk && !winmmOk) return L.T("Máy không hỗ trợ đọc tay cầm", "Gamepads are not supported on this PC");
            return L.T("Chưa thấy tay cầm", "No controller found");
        }

        static string XSub(int s)
        {
            switch (s)
            {
                case 1: return "Gamepad"; case 2: return L.T("Vô lăng", "Wheel"); case 3: return "Arcade stick"; case 4: return "Flight stick";
                case 5: return "Dance pad"; case 6: case 7: case 0x0B: return "Guitar"; case 8: return L.T("Trống", "Drums"); case 0x13: return "Arcade pad";
            }
            return L.T("Tay cầm", "Gamepad");
        }

        List<PadDev> ScanPads()
        {
            var l = new List<PadDev>();
            if (xinputOk)
            {
                try
                {
                    for (int i = 0; i < 4; i++)
                    {
                        XState s;
                        if (XInputGetState(i, out s) != 0) continue;
                        XCaps c; string sub = "Gamepad"; bool wl = false;
                        if (XInputGetCapabilities(i, 0, out c) == 0) { sub = XSub(c.SubType); wl = (c.Flags & 0x8) != 0; }
                        l.Add(new PadDev { Api = "xinput", Index = i, Style = "xbox", Name = "Xbox / XInput #" + (i + 1) + " · " + sub + (wl ? L.T(" · không dây", " · wireless") : "") });
                    }
                }
                catch (DllNotFoundException) { xinputOk = false; }
                catch (EntryPointNotFoundException) { xinputOk = false; }
            }
            if (winmmOk)
            {
                try
                {
                    uint n = Math.Min(joyGetNumDevs(), 16u);
                    for (uint id = 0; id < n; id++)
                    {
                        var ji = new JOYINFOEX(); ji.dwSize = (uint)Marshal.SizeOf(typeof(JOYINFOEX)); ji.dwFlags = 0xFF;
                        if (joyGetPosEx(id, ref ji) != 0) continue;
                        var caps = new JOYCAPSW();
                        if (joyGetDevCapsW(new UIntPtr(id), ref caps, (uint)Marshal.SizeOf(typeof(JOYCAPSW))) != 0) continue;
                        if (caps.wMid == 0x045E) continue; // tay cầm Microsoft đã đọc qua XInput
                        string name, style; Identify(caps, out name, out style);
                        l.Add(new PadDev { Api = "winmm", Index = (int)id, Caps = caps, Axes = (int)caps.wNumAxes, Style = style,
                            Name = name + " · " + caps.wMid.ToString("X4") + ":" + caps.wPid.ToString("X4") });
                    }
                }
                catch (DllNotFoundException) { winmmOk = false; }
                catch (EntryPointNotFoundException) { winmmOk = false; }
            }
            return l;
        }

        static void Identify(JOYCAPSW c, out string name, out string style)
        {
            style = "generic"; name = null;
            if (c.wMid == 0x054C)
            {
                style = "ps";
                switch (c.wPid)
                {
                    case 0x05C4: case 0x09CC: case 0x0BA0: name = "DualShock 4"; break;
                    case 0x0CE6: name = "DualSense (PS5)"; break;
                    case 0x0DF2: name = "DualSense Edge"; break;
                    case 0x0268: name = "DualShock 3"; break;
                    default: name = L.T("Tay cầm Sony", "Sony controller"); break;
                }
            }
            else if (c.wMid == 0x057E)
            {
                style = "nintendo";
                switch (c.wPid)
                {
                    case 0x2009: name = "Switch Pro Controller"; break;
                    case 0x2006: name = "Joy-Con (L)"; break;
                    case 0x2007: name = "Joy-Con (R)"; break;
                    default: name = L.T("Tay cầm Nintendo", "Nintendo controller"); break;
                }
            }
            else if (c.wMid == 0x2DC8) name = "8BitDo";
            else if (c.wMid == 0x0E6F) name = "PDP";
            else if (c.wMid == 0x0F0D) name = "Hori";
            else if (c.wMid == 0x046D) name = "Logitech";
            else if (c.wMid == 0x1532) name = "Razer";
            if (name == null)
            {
                string p = (c.szPname ?? "").Trim();
                name = (p.Length == 0 || p.IndexOf("driver", StringComparison.OrdinalIgnoreCase) >= 0) ? L.T("Tay cầm DirectInput", "DirectInput controller") : p;
            }
        }

        PadDev ChoosePad(List<PadDev> l)
        {
            if (l.Count == 0) return null;
            if (PadPick != "auto") foreach (var d in l) if (d.Key == PadPick) return d;
            return l[0];
        }

        static float Axis(uint v, uint mn, uint mx) { if (mx <= mn) return 0; return Math.Max(-1f, Math.Min(1f, (v - mn) / (float)(mx - mn) * 2 - 1)); }
        static float Trig(uint v, uint mn, uint mx) { if (mx <= mn) return 0; return Math.Max(0f, Math.Min(1f, (v - mn) / (float)(mx - mn))); }

        PadState ReadPad(PadDev d)
        {
            var p = new PadState(); int b = 0;
            try
            {
                if (d.Api == "xinput")
                {
                    XState s;
                    if (XInputGetState(d.Index, out s) != 0) return null;
                    b = s.Pad.Buttons & 0xF3FF;
                    p.LT = s.Pad.LT / 255f; p.RT = s.Pad.RT / 255f;
                    p.LX = s.Pad.LX / 32768f; p.LY = s.Pad.LY / 32768f; p.RX = s.Pad.RX / 32768f; p.RY = s.Pad.RY / 32768f;
                }
                else
                {
                    var ji = new JOYINFOEX(); ji.dwSize = (uint)Marshal.SizeOf(typeof(JOYINFOEX)); ji.dwFlags = 0xFF;
                    if (joyGetPosEx((uint)d.Index, ref ji) != 0) return null;
                    var c = d.Caps;
                    p.LX = Axis(ji.dwXpos, c.wXmin, c.wXmax); p.LY = -Axis(ji.dwYpos, c.wYmin, c.wYmax);
                    if (d.Axes >= 4) { p.RX = Axis(ji.dwZpos, c.wZmin, c.wZmax); p.RY = -Axis(ji.dwRpos, c.wRmin, c.wRmax); }
                    if (d.Axes >= 6 && d.Style != "nintendo") { p.LT = Trig(ji.dwUpos, c.wUmin, c.wUmax); p.RT = Trig(ji.dwVpos, c.wVmin, c.wVmax); }
                    int[] map = d.Style == "nintendo" ? MapNin : MapPs;
                    for (int i = 0; i < map.Length; i++) if ((ji.dwButtons & (1u << i)) != 0) b |= map[i];
                    uint pov = ji.dwPOV;
                    if (pov <= 36000)
                    {
                        if (pov <= 6750 || pov >= 29250) b |= 0x1;
                        if (pov >= 2250 && pov <= 15750) b |= 0x8;
                        if (pov >= 11250 && pov <= 24750) b |= 0x2;
                        if (pov >= 20250 && pov <= 33750) b |= 0x4;
                    }
                }
            }
            catch (DllNotFoundException) { if (d.Api == "xinput") xinputOk = false; else winmmOk = false; return null; }
            catch (EntryPointNotFoundException) { if (d.Api == "xinput") xinputOk = false; else winmmOk = false; return null; }
            if (p.LT > 0.16f) b |= 0x400; else if ((b & 0x400) != 0) p.LT = 1f;
            if (p.RT > 0.16f) b |= 0x800; else if ((b & 0x800) != 0) p.RT = 1f;
            p.Buttons = b;
            return p;
        }

        void PollPad(DateTime now)
        {
            if (!ShowPad) return;
            if (CurPad == null)
            {
                if ((now - lastScan).TotalSeconds < 3) return; // quét thiết bị chậm -> 3 giây/lần
                lastScan = now;
                padList = ScanPads();
                CurPad = ChoosePad(padList);
                if (CurPad == null) return;
                Invalidate();
            }
            var st = ReadPad(CurPad);
            if (st == null)
            {
                foreach (int bit in PadBits) if ((Pad.Buttons & bit) != 0) OnKey(KbLayout.Pad | bit, false);
                CurPad = null; Pad = new PadState(); lastScan = now; Invalidate(); return;
            }
            int changed = st.Buttons ^ Pad.Buttons;
            foreach (int bit in PadBits) if ((changed & bit) != 0) OnKey(KbLayout.Pad | bit, (st.Buttons & bit) != 0);
            bool analog = Math.Abs(st.LX - Pad.LX) + Math.Abs(st.LY - Pad.LY) + Math.Abs(st.RX - Pad.RX) + Math.Abs(st.RY - Pad.RY)
                + Math.Abs(st.LT - Pad.LT) + Math.Abs(st.RT - Pad.RT) > 0.01f;
            Pad = st;
            if (analog) InvKinds(2, 5);
        }

        void RescanPads() { CurPad = null; Pad = new PadState(); lastScan = DateTime.MinValue; padList = ScanPads(); CurPad = ChoosePad(padList); Invalidate(); }

        // ================= timer =================
        void OnTick(object s, EventArgs e)
        {
            if (pending.Count > 0) { var a = pending.ToArray(); pending.Clear(); foreach (var x in a) x(); }
            DateTime now = DateTime.Now;
            // chỉ vẽ lại phím đang mờ dần / gợn sóng; số giây giữ phím cập nhật 10 lần/giây là đủ
            long bucket = now.Ticks / 1000000; bool holdTick = bucket != holdBucket; holdBucket = bucket;
            foreach (var kv in states)
            {
                var st = kv.Value;
                if (!st.Down && (now - st.UpAt).TotalMilliseconds < FadeMs + 40) InvKey(kv.Key);
                else if (Ripple && st.Count > 0 && (now - st.DownAt).TotalMilliseconds < 320) InvKey(kv.Key);
                else if (HoldTime && st.Down && holdTick && (now - st.DownAt).TotalSeconds >= 0.25) InvKey(kv.Key);
            }
            // lịch sử: chỉ vẽ lại khi có mục hết hạn
            if (ShowHistory)
            {
                int vis = 0;
                for (int i = Hist.Count - 1; i >= 0 && (now - Hist[i].T).TotalSeconds <= HistSec; i--) vis++;
                if (vis != histVis) { histVis = vis; InvRows(false, true); }
            }

            PollPad(now);
            UpdateMove();
            bool idle = AutoHideSec > 0 && (Locked || Chroma) && (now - LastInput).TotalSeconds > AutoHideSec;
            if (idle != IdleHidden) { IdleHidden = idle; Invalidate(); }
            tick++;
            if (tick % 10 == 0) { CheckStuck(now); UpdateStats(now); }
            if (tick % 60 == 0)
            {
                if (!Hidden) foreach (var w in wins.Values) w.BringTop();
                if (posDirty) { posDirty = false; SaveSettings(); }
            }
        }

        // phòng khi bị lỡ sự kiện nhả phím (vd. đổi cửa sổ) -> phím không bị "kẹt" sáng
        void CheckStuck(DateTime now)
        {
            foreach (var kv in states)
            {
                int vk = kv.Key; var st = kv.Value;
                if (!st.Down || vk <= 6 || vk >= 1000 || vk == 0x0E || (vk >= 0x60 && vk <= 0x69)) continue;
                if ((now - st.DownAt).TotalMilliseconds < 400) continue;
                if ((GetAsyncKeyState(vk) & 0x8000) == 0) { st.Down = false; st.UpAt = now; InvKey(vk); }
            }
        }

        void UpdateMove()
        {
            if (!ShowMouse || !ShowMove) { accDX = accDY = 0; return; }
            // tốc độ ~ 25 px mỗi khung hình = vòng ngoài cùng
            float tx = Math.Max(-1f, Math.Min(1f, accDX / 25f)), ty = Math.Max(-1f, Math.Min(1f, accDY / 25f));
            accDX = accDY = 0;
            float nx = MoveX * 0.55f + tx * 0.45f, ny = MoveY * 0.55f + ty * 0.45f;
            if (Math.Abs(nx) < 0.01f) nx = 0; if (Math.Abs(ny) < 0.01f) ny = 0;
            if (Math.Abs(nx - MoveX) + Math.Abs(ny - MoveY) > 0.004f || ((nx != 0 || ny != 0) != (MoveX != 0 || MoveY != 0)))
            {
                MoveX = nx; MoveY = ny;
                if (Math.Abs(tx) + Math.Abs(ty) > 0.02f) LastInput = DateTime.Now;
                InvKinds(7, 7);
            }
        }

        public string SessionText()
        {
            var ts = DateTime.Now - SessionStart;
            return ts.TotalHours >= 1 ? ((int)ts.TotalHours) + ":" + ts.Minutes.ToString("00") + ":" + ts.Seconds.ToString("00")
                : ts.Minutes.ToString("00") + ":" + ts.Seconds.ToString("00");
        }

        void ResetSession()
        {
            foreach (var st in states.Values) st.Count = 0;
            StatPeakKps = 0; TotalPresses = 0; SessionStart = DateTime.Now; Hist.Clear();
            actTimes.Clear(); charTimes.Clear();
            tray.ShowBalloonTip(1000, App.Name, L.T("Đã bắt đầu phiên mới (xóa số liệu, đồng hồ về 0).", "New session started (stats cleared, timer reset)."), ToolTipIcon.None);
            Invalidate();
        }

        void ToggleChroma()
        {
            SaveAllPos(); Chroma = !Chroma;
            foreach (var w in new List<OverlayWindow>(wins.Values)) w.Close();
            wins.Clear(); Apply();
        }

        void UpdateStats(DateTime now)
        {
            int sec = (int)(now - SessionStart).TotalSeconds;
            if (sec != lastSec) { lastSec = sec; if (ShowStats) InvRows(true, false); }
            actTimes.RemoveAll(t => (now - t).TotalSeconds > StatWindowSec);
            charTimes.RemoveAll(t => (now - t).TotalSeconds > StatWindowSec);
            int kps = 0; foreach (var t in actTimes) if ((now - t).TotalSeconds <= 1) kps++;
            int apm = (int)Math.Round(actTimes.Count * 60 / StatWindowSec);
            int wpm = (int)Math.Round(charTimes.Count / 5.0 * 60 / StatWindowSec);
            int peak = Math.Max(StatPeakKps, kps);
            if (apm != StatApm || wpm != StatWpm || kps != StatKps || peak != StatPeakKps)
            {
                StatApm = apm; StatWpm = wpm; StatKps = kps; StatPeakKps = peak;
                if (ShowStats) InvRows(true, false);
            }
        }

        // ================= ngôn ngữ =================
        void SetLang(string lang)
        {
            Lang = lang == "vi" || lang == "en" ? lang : "auto";
            L.En = Lang == "en" || (Lang == "auto" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "vi");
        }
        string TrayText() { return App.Name + L.T(" (nhấp đúp: khóa/mở)", " (double-click: lock/unlock)"); }
        void ChangeLang(string lang)
        {
            SetLang(lang);
            tray.Text = TrayText();
            foreach (var w in wins.Values) w.Text = App.Name + " - " + WinTitle(w.Id);
            if (ShowPad) RescanPads();
            Invalidate(); SaveSettings();
        }

        // ================= menu =================
        static ToolStripMenuItem Item(string text, bool chk, Action a)
        {
            var it = new ToolStripMenuItem(text); it.Checked = chk; it.Click += (s, e) => a(); return it;
        }

        void Apply() { RebuildWindows(); SaveSettings(); }

        void BuildMenu(OverlayWindow src)
        {
            Menu.Items.Clear();
            Menu.Items.Add(Item(L.T("Khóa + click xuyên qua   (Ctrl+Alt+K)", "Lock + click-through   (Ctrl+Alt+K)"), Locked, ToggleLock));
            Menu.Items.Add(Item(Hidden ? L.T("Hiện overlay   (Ctrl+Alt+H)", "Show overlay   (Ctrl+Alt+H)") : L.T("Ẩn overlay   (Ctrl+Alt+H)", "Hide overlay   (Ctrl+Alt+H)"), false, ToggleVisible));
            Menu.Items.Add(new ToolStripSeparator());

            var mode = new ToolStripMenuItem(L.T("Cách hiển thị", "Display mode"));
            mode.DropDownItems.Add(Item(L.T("Chung một khung", "Everything in one frame"), Mode == "combined", () => { SaveAllPos(); Mode = "combined"; Apply(); }));
            mode.DropDownItems.Add(Item(L.T("Tách riêng từng phần (mỗi phần một khung)", "Split (one frame per part)"), Mode == "split", () => { SaveAllPos(); Mode = "split"; Apply(); }));
            Menu.Items.Add(mode);

            var obs = new ToolStripMenuItem(L.T("Nền cho OBS (chroma key)   (Ctrl+Alt+G)", "OBS background (chroma key)   (Ctrl+Alt+G)"));
            obs.DropDownItems.Add(Item(L.T("Tắt: nền trong suốt, nổi trên game", "Off: transparent, on top of the game"), !Chroma, () => { if (Chroma) ToggleChroma(); }));
            for (int i = 0; i < ChromaColors.Length; i++)
            {
                int v = i;
                obs.DropDownItems.Add(Item(L.T("Nền ", "") + ChromaNames[i], Chroma && ChromaIdx == v, () =>
                {
                    ChromaIdx = v;
                    if (!Chroma) ToggleChroma(); else { foreach (var w in wins.Values) w.ApplyBg(); SaveSettings(); }
                }));
            }
            obs.DropDownItems.Add(new ToolStripSeparator());
            obs.DropDownItems.Add(Item(L.T("Hướng dẫn dùng với OBS…", "How to use with OBS…"), false, () => MessageBox.Show(ObsHelp, App.Name + " - OBS")));
            Menu.Items.Add(obs);

            var kb = new ToolStripMenuItem(L.T("Bàn phím", "Keyboard"));
            string[] kbIds = { "full104", "full", "main", "compact", "wasd", "arrows", "custom", "none" };
            string[] kbNames = L.En ? new[] { "Full + numpad", "Full (no numpad / TKL)", "Main block only", "Compact (left half, gaming)", "Minimal WASD", "Arrows + Z X C", "Custom (custom_layout.txt)", "Hide keyboard" }
                : new[] { "Đầy đủ + Numpad", "Đầy đủ (không numpad)", "Chỉ khối chính", "Gọn (nửa trái, gaming)", "Tối giản WASD", "Mũi tên + Z X C", "Tự tạo (custom_layout.txt)", "Ẩn bàn phím" };
            for (int i = 0; i < kbIds.Length; i++) { string v = kbIds[i]; kb.DropDownItems.Add(Item(kbNames[i], KbName == v, () => { KbName = v; Apply(); CheckCustom(); })); }
            kb.DropDownItems.Add(new ToolStripSeparator());
            kb.DropDownItems.Add(Item(L.T("Mở file bố cục tự tạo…", "Open custom layout file…"), false, OpenCustom));
            kb.DropDownItems.Add(Item(L.T("Tải lại bố cục tự tạo", "Reload custom layout"), false, () => { KbName = "custom"; Apply(); CheckCustom(); }));
            Menu.Items.Add(kb);

            Menu.Items.Add(Item(L.T("Chuột", "Mouse"), ShowMouse, () => { ShowMouse = !ShowMouse; Apply(); }));

            var pad = new ToolStripMenuItem(L.T("Tay cầm", "Gamepad"));
            pad.DropDownItems.Add(Item(L.T("Hiện tay cầm", "Show gamepad"), ShowPad, () => { ShowPad = !ShowPad; if (ShowPad) RescanPads(); Apply(); }));
            pad.DropDownItems.Add(new ToolStripSeparator());
            if (ShowPad) padList = ScanPads();
            pad.DropDownItems.Add(Item(L.T("Tự chọn tay cầm đầu tiên", "Use the first controller found"), PadPick == "auto", () => { PadPick = "auto"; RescanPads(); SaveSettings(); }));
            foreach (var d in padList) { string key = d.Key; pad.DropDownItems.Add(Item(d.Name, PadPick == key, () => { PadPick = key; RescanPads(); SaveSettings(); })); }
            if (padList.Count == 0) { var none = new ToolStripMenuItem(ShowPad ? L.T("(chưa thấy tay cầm nào)", "(no controller found)") : L.T("(bật “Hiện tay cầm” để dò)", "(turn on “Show gamepad” to scan)")); none.Enabled = false; pad.DropDownItems.Add(none); }
            pad.DropDownItems.Add(Item(L.T("Dò lại tay cầm", "Rescan controllers"), false, RescanPads));
            pad.DropDownItems.Add(new ToolStripSeparator());
            var sty = new ToolStripMenuItem(L.T("Kiểu nhãn nút", "Button labels"));
            string[] stIds = { "auto", "xbox", "ps", "nintendo" };
            string[] stNames = { L.T("Tự nhận theo tay cầm", "Match the controller"), "Xbox (A B X Y)", "PlayStation (× ○ □ △)", "Nintendo (B A Y X)" };
            for (int i = 0; i < stIds.Length; i++) { string v = stIds[i]; sty.DropDownItems.Add(Item(stNames[i], PadStyle == v, () => { PadStyle = v; Invalidate(); SaveSettings(); })); }
            pad.DropDownItems.Add(sty);
            Menu.Items.Add(pad);

            Menu.Items.Add(Item("WPM / APM / KPS", ShowStats, () => { ShowStats = !ShowStats; Apply(); }));
            Menu.Items.Add(Item(L.T("Lịch sử phím", "Key history"), ShowHistory, () => { ShowHistory = !ShowHistory; Apply(); }));
            Menu.Items.Add(Item(L.T("Thời gian giữ phím", "Hold time"), HoldTime, () => { HoldTime = !HoldTime; Invalidate(); SaveSettings(); }));

            var heat = new ToolStripMenuItem(L.T("Bản đồ nhiệt", "Heatmap"));
            heat.DropDownItems.Add(Item(L.T("Bật bản đồ nhiệt", "Show heatmap"), Heatmap, () => { Heatmap = !Heatmap; Invalidate(); SaveSettings(); }));
            heat.DropDownItems.Add(Item(L.T("Hiện số lần nhấn trên phím", "Show press counts on keys"), HeatCounts, () => { HeatCounts = !HeatCounts; Invalidate(); SaveSettings(); }));
            heat.DropDownItems.Add(Item(L.T("Lưu ảnh bản đồ nhiệt (PNG)", "Save heatmap image (PNG)"), false, ExportHeatmap));
            heat.DropDownItems.Add(Item(L.T("Xóa số liệu (bắt đầu đếm lại)", "Clear counts (start over)"), false, () => { foreach (var st in states.Values) st.Count = 0; StatPeakKps = 0; Invalidate(); }));
            Menu.Items.Add(heat);
            Menu.Items.Add(new ToolStripSeparator());

            var size = new ToolStripMenuItem(src != null && Mode == "split" ? L.T("Kích thước (khung ", "Size (") + WinTitle(src.Id) + ")" : L.T("Kích thước", "Size"));
            foreach (float f in new[] { 0.5f, 0.6f, 0.75f, 1f, 1.25f, 1.5f, 2f })
            {
                float v = f;
                bool chk = src != null && Math.Abs(src.Zoom - v) < 0.01;
                size.DropDownItems.Add(Item((int)(v * 100) + "%", chk, () =>
                {
                    if (src != null) src.SetScale(v); else foreach (var w in wins.Values) w.SetScale(v);
                    SaveSettings();
                }));
            }
            Menu.Items.Add(size);

            var op = new ToolStripMenuItem(L.T("Độ đậm", "Opacity"));
            foreach (double d in new[] { 1.0, 0.85, 0.7, 0.55, 0.4 })
            {
                double v = d;
                op.DropDownItems.Add(Item((int)(v * 100) + "%", Math.Abs(Opacity - v) < 0.01, () => { Opacity = v; foreach (var w in wins.Values) w.Opacity = Chroma ? 1.0 : v; SaveSettings(); }));
            }
            Menu.Items.Add(op);

            var col = new ToolStripMenuItem(L.T("Màu phím nhấn", "Highlight color"));
            for (int i = 0; i < Accents.Length; i++) { int v = i; col.DropDownItems.Add(Item(AccentNames[i], AccentIdx == v, () => { AccentIdx = v; Invalidate(); SaveSettings(); })); }
            Menu.Items.Add(col);

            var look = new ToolStripMenuItem(L.T("Giao diện && hiệu ứng", "Look && effects"));
            string[] thIds = { "dark", "light", "outline" };
            string[] thNames = L.En ? new[] { "Dark keys", "Light keys", "Outline only (see-through)" } : new[] { "Phím tối", "Phím sáng", "Chỉ viền (nền trong)" };
            for (int i = 0; i < thIds.Length; i++) { string v = thIds[i]; look.DropDownItems.Add(Item(thNames[i], Theme == v, () => { Theme = v; ApplyTheme(); Invalidate(); SaveSettings(); })); }
            look.DropDownItems.Add(new ToolStripSeparator());
            look.DropDownItems.Add(Item(L.T("Hiệu ứng gợn sóng khi nhấn", "Ripple on press"), Ripple, () => { Ripple = !Ripple; SaveSettings(); }));
            look.DropDownItems.Add(Item(L.T("Chỉ hiện phím đang bấm (ẩn phím không dùng)", "Only show keys being pressed"), Ghost, () => { Ghost = !Ghost; Invalidate(); SaveSettings(); }));
            look.DropDownItems.Add(Item(L.T("Hướng di chuyển chuột (vòng trong thân chuột)", "Mouse movement direction (ring)"), ShowMove, () => { ShowMove = !ShowMove; Apply(); }));
            Menu.Items.Add(look);

            var idle = new ToolStripMenuItem(L.T("Tự ẩn khi không thao tác (lúc đã khóa)", "Auto-hide when idle (while locked)"));
            foreach (int sec in new[] { 0, 3, 5, 10, 30 })
            {
                int v = sec;
                idle.DropDownItems.Add(Item(v == 0 ? L.T("Tắt", "Off") : L.T("Sau ", "After ") + v + L.T(" giây", " seconds"), AutoHideSec == v, () => { AutoHideSec = v; SaveSettings(); }));
            }
            Menu.Items.Add(idle);

            var ses = new ToolStripMenuItem(L.T("Phiên && thống kê", "Session && stats"));
            ses.DropDownItems.Add(Item(L.T("Bắt đầu phiên mới   (Ctrl+Alt+R)", "New session   (Ctrl+Alt+R)"), false, ResetSession));
            ses.DropDownItems.Add(Item(L.T("Đặt lại Đỉnh KPS", "Reset peak KPS"), false, () => { StatPeakKps = 0; Invalidate(); }));
            ses.DropDownItems.Add(Item(L.T("Xuất số lần nhấn ra CSV (Excel)", "Export press counts to CSV (Excel)"), false, ExportCsv));
            ses.DropDownItems.Add(Item(L.T("Mở thư mục KeyOverlay", "Open the KeyOverlay folder"), false, () => { try { System.Diagnostics.Process.Start(baseDir); } catch { } }));
            Menu.Items.Add(ses);

            var lang = new ToolStripMenuItem("Ngôn ngữ / Language");
            lang.DropDownItems.Add(Item(L.T("Tự động (theo Windows)", "Auto (follow Windows)"), Lang == "auto", () => ChangeLang("auto")));
            lang.DropDownItems.Add(Item("Tiếng Việt", Lang == "vi", () => ChangeLang("vi")));
            lang.DropDownItems.Add(Item("English", Lang == "en", () => ChangeLang("en")));
            Menu.Items.Add(lang);
            Menu.Items.Add(Item(L.T("Khởi động cùng Windows", "Start with Windows"), GetAutoStart(), () => SetAutoStart(!GetAutoStart())));

            var keys = new ToolStripMenuItem(L.T("Phím tắt", "Hotkeys"));
            foreach (var t in L.En ? new[] { "Ctrl+Alt+K   Lock / unlock", "Ctrl+Alt+H   Hide / show", "Ctrl+Alt+G   Toggle OBS background", "Ctrl+Alt+R   New session" }
                : new[] { "Ctrl+Alt+K   Khóa / mở khóa", "Ctrl+Alt+H   Ẩn / hiện", "Ctrl+Alt+G   Bật / tắt nền OBS", "Ctrl+Alt+R   Bắt đầu phiên mới" })
            { var it = new ToolStripMenuItem(t); it.Enabled = false; keys.DropDownItems.Add(it); }
            Menu.Items.Add(keys);
            Menu.Items.Add(Item(L.T("Đưa các khung về góc màn hình", "Move all frames back on screen"), false, () => { winPos.Clear(); foreach (var w in new List<OverlayWindow>(wins.Values)) w.Close(); wins.Clear(); Apply(); }));
            Menu.Items.Add(new ToolStripSeparator());
            var ver = new ToolStripMenuItem("KeyOverlay v" + App.Version); ver.Enabled = false; Menu.Items.Add(ver);
            Menu.Items.Add(Item(L.T("Thoát", "Exit"), false, Quit));
        }

        static string ObsHelp { get { return L.En ? ObsHelpEn : ObsHelpVi; } }
        const string ObsHelpEn =
"Using KeyOverlay with OBS (chroma key background):\n\n" +
"1. Menu OBS background > Green. Each frame becomes a normal window with a solid background, shown on the taskbar.\n" +
"2. In OBS: Sources > + > Window Capture > pick the \"Key Overlay - ...\" window.\n" +
"   Capture Method: Windows 10 (1903 and up), so it keeps working when the game covers the window.\n" +
"3. Right-click the source > Filters > + Chroma Key > Key Color Type: Green.\n" +
"   (Black background: use Luma Key or Blending mode: Screen.)\n" +
"4. Move and resize the overlay inside OBS. The KeyOverlay window can sit behind the game, but don't minimize it.\n\n" +
"Tip: lock it (Ctrl+Alt+K) to hide the drag bar and resize grip from the recording.";
        const string ObsHelpVi =
"Dùng KeyOverlay với OBS (nền chroma key):\n\n" +
"1. Chọn menu Nền cho OBS > Nền xanh lá. Mỗi khung thành cửa sổ thường có nền màu, hiện trên taskbar.\n" +
"2. Trong OBS: Sources > + > Window Capture > chọn cửa sổ \"Key Overlay - ...\".\n" +
"   Capture Method: Windows 10 (1903 and up) để quay được kể cả khi cửa sổ bị game che.\n" +
"3. Chuột phải source > Filters > + Chroma Key > Key Color Type: Green.\n" +
"   (Nền đen: dùng Luma Key hoặc Blending mode: Screen.)\n" +
"4. Kéo, phóng to thu nhỏ overlay ngay trong OBS. Cửa sổ KeyOverlay có thể để phía sau game, nhưng đừng thu nhỏ (minimize).\n\n" +
"Mẹo: khóa (Ctrl+Alt+K) để ẩn thanh kéo và ô đổi cỡ khỏi hình quay.";

        void CheckCustom()
        {
            if (KbName == "custom" && KbLayout.CustomError != null)
                tray.ShowBalloonTip(3000, L.T("Bố cục tự tạo", "Custom layout"), KbLayout.CustomError, ToolTipIcon.Warning);
        }

        void OpenCustom()
        {
            try
            {
                if (!File.Exists(KbLayout.CustomPath)) File.WriteAllText(KbLayout.CustomPath, L.En ? KbLayout.CustomTemplateEn : KbLayout.CustomTemplate, new System.Text.UTF8Encoding(true));
                System.Diagnostics.Process.Start("notepad.exe", "\"" + KbLayout.CustomPath + "\"");
            }
            catch (Exception ex) { MessageBox.Show(L.T("Không mở được file: ", "Couldn't open the file: ") + ex.Message, App.Name); }
        }

        void ExportCsv()
        {
            string f = Path.Combine(baseDir, "keystats_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            var rows = new List<KeyValuePair<int, int>>();
            foreach (var kv in states) if (kv.Value.Count > 0) rows.Add(new KeyValuePair<int, int>(kv.Key, kv.Value.Count));
            rows.Sort((a, b) => b.Value.CompareTo(a.Value));
            var lines = new List<string> { L.T("Phim,So lan nhan,Ty le %", "Key,Presses,Share %") };
            int sum = 0; foreach (var r in rows) sum += r.Value;
            foreach (var r in rows)
            {
                string name = VkName(r.Key).Replace("\"", "\"\"");
                lines.Add("\"" + name + "\"," + r.Value + "," + (sum > 0 ? (r.Value * 100.0 / sum).ToString("0.0", CultureInfo.InvariantCulture) : "0"));
            }
            lines.Add("");
            lines.Add(L.T("Thoi gian phien,", "Session time,") + SessionText());
            lines.Add(L.T("Tong so lan nhan,", "Total presses,") + TotalPresses);
            lines.Add(L.T("Dinh KPS,", "Peak KPS,") + StatPeakKps);
            try
            {
                File.WriteAllLines(f, lines.ToArray(), new System.Text.UTF8Encoding(true));
                tray.ShowBalloonTip(2500, L.T("Đã xuất thống kê", "Stats exported"), Path.GetFileName(f) + L.T("\n(trong thư mục của KeyOverlay.exe)", "\n(in the KeyOverlay.exe folder)"), ToolTipIcon.Info);
            }
            catch (Exception ex) { MessageBox.Show(L.T("Không lưu được file: ", "Couldn't save the file: ") + ex.Message, App.Name); }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        bool GetAutoStart()
        {
            try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("KeyOverlay") != null; }
            catch { return false; }
        }
        void SetAutoStart(bool on)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue("KeyOverlay", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("KeyOverlay", false);
                }
            }
            catch (Exception ex) { MessageBox.Show(L.T("Không đổi được cài đặt khởi động: ", "Couldn't change the startup setting: ") + ex.Message, App.Name); }
        }

        void ExportHeatmap()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var files = new List<string>();
            foreach (var w in wins.Values)
            {
                if (w.Lay.Keys.Count == 0) continue;
                string f = Path.Combine(baseDir, "heatmap_" + w.Id + "_" + stamp + ".png");
                try
                {
                    using (var bmp = new Bitmap(w.ClientSize.Width, w.ClientSize.Height))
                    using (var g = Graphics.FromImage(bmp)) { w.Render(g, true); bmp.Save(f, ImageFormat.Png); }
                    files.Add(Path.GetFileName(f));
                }
                catch (Exception ex) { MessageBox.Show(L.T("Không lưu được ảnh: ", "Couldn't save the image: ") + ex.Message, App.Name); return; }
            }
            tray.ShowBalloonTip(2500, L.T("Đã lưu bản đồ nhiệt", "Heatmap saved"), files.Count > 0 ? string.Join(", ", files.ToArray()) + L.T("\n(trong thư mục của KeyOverlay.exe)", "\n(in the KeyOverlay.exe folder)") : L.T("Không có khung bàn phím nào để lưu.", "No keyboard frame to save."), ToolTipIcon.Info);
        }

        // ================= cài đặt =================
        static bool OnScreen(Point p)
        {
            foreach (var s in Screen.AllScreens) if (s.WorkingArea.Contains(p)) return true;
            return false;
        }

        void SaveAllPos() { foreach (var w in wins.Values) RememberPos(w); }

        void LoadSettings()
        {
            var ci = CultureInfo.InvariantCulture;
            float ox = float.NaN, oy = float.NaN, os = 1f; bool sawLang = false;
            try
            {
                if (!File.Exists(iniPath)) return;
                foreach (var line in File.ReadAllLines(iniPath))
                {
                    int i = line.IndexOf('='); if (i < 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    if (k.StartsWith("win."))
                    {
                        var p = v.Split(',');
                        if (p.Length == 3) winPos[k.Substring(4)] = new float[] { float.Parse(p[0], ci), float.Parse(p[1], ci), Math.Max(0.3f, Math.Min(3f, float.Parse(p[2], ci))) };
                        continue;
                    }
                    switch (k)
                    {
                        case "mode": Mode = v == "split" ? "split" : "combined"; break;
                        case "layout": KbName = v == "compact" ? "compact" : v; break;
                        case "mouse": ShowMouse = v == "1"; break;
                        case "pad": ShowPad = v == "1"; break;
                        case "stats": ShowStats = v == "1"; break;
                        case "showhist": ShowHistory = v == "1"; break;
                        case "heatmap": Heatmap = v == "1"; break;
                        case "heatcounts": HeatCounts = v == "1"; break;
                        case "holdtime": HoldTime = v == "1"; break;
                        case "padstyle": PadStyle = v; break;
                        case "padpick": PadPick = v; break;
                        case "chroma": Chroma = v == "1"; break;
                        case "chromacolor": ChromaIdx = Math.Abs(int.Parse(v, ci)) % ChromaColors.Length; break;
                        case "ghost": Ghost = v == "1"; break;
                        case "move": ShowMove = v == "1"; break;
                        case "ripple": Ripple = v == "1"; break;
                        case "theme": Theme = v; break;
                        case "lang": Lang = v; sawLang = true; break;
                        case "autohide": AutoHideSec = Math.Max(0, int.Parse(v, ci)); break;
                        case "accent": AccentIdx = Math.Abs(int.Parse(v, ci)) % Accents.Length; break;
                        case "opacity": Opacity = Math.Max(0.2, Math.Min(1.0, double.Parse(v, ci))); break;
                        // định dạng cũ (bản trước chỉ có một khung)
                        case "x": ox = float.Parse(v, ci); break;
                        case "y": oy = float.Parse(v, ci); break;
                        case "scale": os = Math.Max(0.3f, Math.Min(3f, float.Parse(v, ci))); break;
                    }
                }
            }
            catch { }
            if (File.Exists(iniPath) && !sawLang) Lang = "vi";
            if (!winPos.ContainsKey("main") && !float.IsNaN(ox) && !float.IsNaN(oy)) winPos["main"] = new float[] { ox, oy, os };
            string[] valid = { "full104", "full", "main", "compact", "wasd", "arrows", "custom", "none" };
            if (Array.IndexOf(valid, KbName) < 0) KbName = "full";
        }

        void SaveSettings()
        {
            SaveAllPos();
            var ci = CultureInfo.InvariantCulture;
            var lines = new List<string> {
                "mode=" + Mode, "layout=" + KbName, "mouse=" + B(ShowMouse), "pad=" + B(ShowPad), "stats=" + B(ShowStats),
                "showhist=" + B(ShowHistory), "heatmap=" + B(Heatmap), "heatcounts=" + B(HeatCounts), "holdtime=" + B(HoldTime),
                "padstyle=" + PadStyle, "padpick=" + PadPick, "accent=" + AccentIdx, "opacity=" + Opacity.ToString(ci),
                "chroma=" + B(Chroma), "chromacolor=" + ChromaIdx, "ghost=" + B(Ghost), "move=" + B(ShowMove), "ripple=" + B(Ripple),
                "theme=" + Theme, "autohide=" + AutoHideSec, "lang=" + Lang };
            foreach (var kv in winPos)
                lines.Add("win." + kv.Key + "=" + ((int)kv.Value[0]) + "," + ((int)kv.Value[1]) + "," + kv.Value[2].ToString(ci));
            try { File.WriteAllLines(iniPath, lines.ToArray()); } catch { }
        }
        static string B(bool b) { return b ? "1" : "0"; }

        static Icon MakeIcon()
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = OverlayWindow.RoundRect(new RectangleF(1, 4, 30, 24), 5)) using (var b = new SolidBrush(Color.FromArgb(40, 40, 46))) g.FillPath(b, p);
                using (var b = new SolidBrush(Accents[0]))
                {
                    g.FillRectangle(b, 6, 9, 6, 5); g.FillRectangle(b, 13, 9, 6, 5); g.FillRectangle(b, 20, 9, 6, 5);
                    g.FillRectangle(b, 8, 19, 16, 5);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        [STAThread]
        static void Main()
        {
            OverlayWindow.SetProcessDPIAware();
            Application.EnableVisualStyles();
            bool created;
            using (var m = new System.Threading.Mutex(true, "KeyOverlay_SingleInstance", out created))
            {
                if (!created) { MessageBox.Show(L.T("Key Overlay đang chạy rồi (xem icon ở khay hệ thống).", "Key Overlay is already running (see the tray icon)."), App.Name); return; }
                Application.Run(new Engine());
            }
        }
    }

    // ======================================================================
    //  Một khung overlay (cửa sổ trong suốt, luôn nằm trên)
    // ======================================================================
    class OverlayWindow : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

        const float U = 42f;
        Engine E;
        public string Id; public float Zoom = 1f;
        public KbLayout Lay = new KbLayout();
        bool rowStats, rowHist;
        Font fBig, fSmall, fTiny, fMicro, fHist;
        StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        public OverlayWindow(Engine e, string id)
        {
            E = e; Id = id;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; Text = App.Name + " - " + Engine.WinTitle(id);
            if (e.Chroma) { ShowInTaskbar = true; TopMost = false; BackColor = e.Bg(); }
            else { BackColor = Engine.ClearKey; TransparencyKey = Engine.ClearKey; }
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            ContextMenuStrip = e.Menu;
            LocationChanged += (s, a) => E.MarkMoved();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                if (E != null && E.Chroma) return cp; // cửa sổ thường để OBS bắt được
                cp.ExStyle |= 0x80 | 0x08000000 | 0x8; // TOOLWINDOW | NOACTIVATE | TOPMOST
                if (E != null && E.Locked) cp.ExStyle |= 0x20 | 0x80000; // TRANSPARENT (click xuyên qua) | LAYERED
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        public void ApplyLock() { UpdateStyles(); DropCache(); Invalidate(); }
        public void ApplyBg() { BackColor = E.Bg(); DropCache(); Invalidate(); }
        public void BringTop() { if (Visible && !E.Chroma) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }

        public void Setup(KbLayout l, bool stats, bool hist) { Lay = l; rowStats = stats; rowHist = hist; Relayout(); }
        public void SetScale(float s) { Zoom = Math.Max(0.3f, Math.Min(3f, s)); Relayout(); E.MarkMoved(); }

        float Pad() { return 4 * Zoom; }
        float HandleH() { return 14 * Zoom; }
        float RowH() { return U * Zoom * 0.95f; }

        void Relayout()
        {
            float u = U * Zoom;
            foreach (var f in new[] { fBig, fSmall, fTiny, fMicro, fHist }) if (f != null) f.Dispose();
            fBig = new Font("Segoe UI", u * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", u * 0.25f, FontStyle.Bold, GraphicsUnit.Pixel);
            fTiny = new Font("Segoe UI", u * 0.2f, FontStyle.Bold, GraphicsUnit.Pixel);
            fMicro = new Font("Segoe UI", u * 0.17f, FontStyle.Bold, GraphicsUnit.Pixel);
            fHist = new Font("Segoe UI", u * 0.32f, FontStyle.Bold, GraphicsUnit.Pixel);
            float cw = Lay.W > 0 ? Lay.W : (rowHist ? 14f : 13f);
            int w = (int)Math.Ceiling(Pad() * 2 + cw * u);
            int h = (int)Math.Ceiling(HandleH() + Lay.H * u + (rowStats ? RowH() : 0) + (rowHist ? RowH() : 0) + Pad());
            ClientSize = new Size(w, h);
            DropCache(); Invalidate();
        }

        // ---------- vẽ ----------
        static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            if (d > r.Width) d = r.Width; if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        // thang màu bản đồ nhiệt: xám -> xanh dương -> xanh ngọc -> vàng -> đỏ
        static readonly Color[] HeatStops = { Color.Empty, Color.FromArgb(35, 75, 170), Color.FromArgb(25, 160, 145), Color.FromArgb(225, 195, 40), Color.FromArgb(225, 55, 40) };
        static Color Heat(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t)) * (HeatStops.Length - 1);
            int i = Math.Min((int)t, HeatStops.Length - 2);
            return Lerp(i == 0 ? Engine.KeyIdle : HeatStops[i], HeatStops[i + 1], t - i);
        }

        static float Intensity(KeyState s, DateTime now)
        {
            if (s == null) return 0f;
            if (s.Down) return 1f;
            double ms = (now - s.UpAt).TotalMilliseconds;
            return ms < Engine.FadeMs ? (float)(1 - ms / Engine.FadeMs) : 0f;
        }

        protected override void OnPaint(PaintEventArgs e) { Render(e.Graphics, false, e.ClipRectangle); }

        // ---------- lớp tĩnh (cache) ----------
        // Các phím đang nghỉ được vẽ sẵn một lần vào ảnh 'stat'. Mỗi khung hình chỉ chép lại phần ảnh cần thiết
        // rồi vẽ đè những phím đang sáng / mờ dần / đang giữ, cần analog, vòng hướng chuột, dòng thống kê và lịch sử.
        Bitmap stat; int[] statCount; int statMax;
        public void DropCache() { if (stat != null) { stat.Dispose(); stat = null; } }

        // khung hình hiện tại
        float fu, fpad, ftop, fgap; DateTime fnow; Color facc, fbg; bool fheat, fexport, foutline; int fmax; string fstyle;

        void BeginFrame(Graphics g, bool export, int maxCount)
        {
            fbg = E.Bg(); foutline = E.Theme == "outline";
            idleFill = foutline ? fbg : Engine.KeyIdle;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            fu = U * Zoom; fpad = Pad(); ftop = HandleH(); fgap = 2.5f * Zoom;
            fnow = DateTime.Now; facc = Engine.Accents[E.AccentIdx];
            fexport = export; fheat = E.Heatmap || export; fmax = maxCount; fstyle = E.EffStyle();
        }

        RectangleF KeyRect(KeyDef k)
        {
            float u = U * Zoom, gap = 2.5f * Zoom;
            return new RectangleF(Pad() + k.X * u + gap, HandleH() + k.Y * u + gap, k.W * u - 2 * gap, k.H * u - 2 * gap);
        }
        // vùng cần vẽ lại của một phím (gồm cả hiệu ứng gợn sóng lan ra ngoài)
        Rectangle KeyDirty(KeyDef k) { var r = KeyRect(k); float inf = 11 * Zoom + 2; r.Inflate(inf, inf); return Rectangle.Ceiling(r); }

        public void InvalidateVk(int vk)
        {
            foreach (var k in Lay.Keys) if (k.Vk == vk && k.Kind != 8 && k.Kind != 9) Invalidate(KeyDirty(k));
        }
        public void InvalidateKinds(int kMin, int kMax)
        {
            foreach (var k in Lay.Keys) if (k.Kind >= kMin && k.Kind <= kMax) Invalidate(KeyDirty(k));
        }
        RectangleF RowRect(bool hist)
        {
            float y = HandleH() + Lay.H * U * Zoom;
            if (hist && rowStats) y += RowH();
            return new RectangleF(0, y, ClientSize.Width, RowH() + 2);
        }
        public void InvalidateRows(bool stats, bool hist)
        {
            if (stats && rowStats) Invalidate(Rectangle.Ceiling(RowRect(false)));
            if (hist && rowHist) Invalidate(Rectangle.Ceiling(RowRect(true)));
        }

        // phím này có cần vẽ đè lên lớp tĩnh không
        bool IsLive(KeyDef k)
        {
            if (k.Kind >= 2 && k.Kind <= 5 || k.Kind == 7) return true;
            if (k.Kind == 8 || k.Kind == 9) return false;
            var st = E.Peek(k.Vk);
            if (st == null) return false;
            if (st.Down) return true;
            double ms = (fnow - st.UpAt).TotalMilliseconds;
            if (ms < Engine.FadeMs) return true;
            if (E.Ripple && st.Count > 0 && (fnow - st.DownAt).TotalMilliseconds < 300) return true;
            return false;
        }

        void BuildStatic(int maxCount)
        {
            DropCache();
            int w = Math.Max(1, ClientSize.Width), h = Math.Max(1, ClientSize.Height);
            stat = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            statCount = new int[Lay.Keys.Count]; statMax = maxCount;
            using (var g = Graphics.FromImage(stat))
            {
                BeginFrame(g, false, maxCount);
                g.Clear(fbg);
                if (!E.Locked) DrawHandle(g);
                if (E.Ghost) return; // chế độ chỉ hiện phím đang bấm: lớp tĩnh để trống
                using (var pen = new Pen(Engine.KeyBorder, 1.2f * Zoom))
                    for (int i = 0; i < Lay.Keys.Count; i++)
                    {
                        var k = Lay.Keys[i];
                        if (k.Kind >= 2 && k.Kind <= 5 || k.Kind == 7) continue;
                        var st = E.Peek(k.Vk); statCount[i] = st != null ? st.Count : 0;
                        DrawKey(g, k, pen, true);
                    }
            }
        }

        // bản đồ nhiệt: số lần nhấn đổi -> vẽ lại riêng phím đó vào lớp tĩnh
        void PatchStatic()
        {
            if (!E.Heatmap || E.Ghost) return;
            Graphics g = null; Pen pen = null;
            try
            {
                for (int i = 0; i < Lay.Keys.Count; i++)
                {
                    var k = Lay.Keys[i];
                    if (k.Kind >= 2 && k.Kind <= 5 || k.Kind >= 7) continue;
                    var st = E.Peek(k.Vk); int c = st != null ? st.Count : 0;
                    if (c == statCount[i]) continue;
                    if (g == null) { g = Graphics.FromImage(stat); BeginFrame(g, false, statMax); pen = new Pen(Engine.KeyBorder, 1.2f * Zoom); }
                    statCount[i] = c;
                    var r = KeyRect(k);
                    // xóa vùng phím (giữ nguyên thân chuột / tay cầm phía sau nếu có)
                    var cell = RectangleF.Inflate(r, fgap * 0.8f, fgap * 0.8f);
                    var old = g.Clip; g.SetClip(cell);
                    g.Clear(fbg);
                    foreach (var b in Lay.Keys) if ((b.Kind == 8 || b.Kind == 9) && KeyRect(b).IntersectsWith(cell)) DrawKey(g, b, pen, true);
                    DrawKey(g, k, pen, true);
                    g.Clip = old;
                }
            }
            finally { if (pen != null) pen.Dispose(); if (g != null) g.Dispose(); }
        }

        public void Render(Graphics g, bool export) { Render(g, export, new Rectangle(Point.Empty, ClientSize)); }

        public void Render(Graphics g, bool export, Rectangle clip)
        {
            if (E.IdleHidden && !export) { g.Clear(E.Bg()); return; }
            int maxCount = (E.Heatmap || export) ? E.MaxCount(Lay) : 0;

            if (export)
            {
                // xuất ảnh: vẽ đầy đủ, không dùng cache
                BeginFrame(g, true, maxCount);
                g.Clear(fbg);
                using (var pen = new Pen(Engine.KeyBorder, 1.2f * Zoom))
                    foreach (var k in Lay.Keys) DrawKey(g, k, pen, false);
                DrawRows(g, clip);
                return;
            }

            // bản đồ nhiệt: chỉ dựng lại toàn bộ khi số lớn nhất đổi > 6% (màu các phím khác đổi theo)
            if (stat == null || stat.Width != ClientSize.Width || stat.Height != ClientSize.Height
                || statCount.Length != Lay.Keys.Count || (E.Heatmap && Math.Abs(maxCount - statMax) > Math.Max(2, statMax * 0.06)))
            {
                BuildStatic(maxCount);
                if (clip.Width < ClientSize.Width || clip.Height < ClientSize.Height) Invalidate();
            }
            else PatchStatic();

            BeginFrame(g, false, statMax);
            var cm = g.CompositingMode; g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(stat, clip, clip, GraphicsUnit.Pixel);
            g.CompositingMode = cm;

            using (var pen = new Pen(Engine.KeyBorder, 1.2f * Zoom))
                foreach (var k in Lay.Keys)
                {
                    if (!IsLive(k)) continue;
                    if (!clip.IntersectsWith(KeyDirty(k))) continue;
                    DrawKey(g, k, pen, false);
                }
            DrawRows(g, clip);
            if (!E.Locked && clip.IntersectsWith(Rectangle.Ceiling(GripRect()))) DrawGrip(g);
        }

        void DrawRows(Graphics g, Rectangle clip)
        {
            if (rowStats && clip.IntersectsWith(Rectangle.Ceiling(RowRect(false)))) DrawStats(g, fu, fpad, RowRect(false).Y, facc);
            if (rowHist && clip.IntersectsWith(Rectangle.Ceiling(RowRect(true)))) DrawHistory(g, fu, fpad, RowRect(true).Y, fnow, facc);
        }

        void DrawHandle(Graphics g)
        {
            float pad = Pad(), top = HandleH();
            var hr = new RectangleF(pad, 1, ClientSize.Width - 2 * pad, top - 5 * Zoom);
            using (var p = RoundRect(hr, 4 * Zoom)) using (var b = new SolidBrush(Color.FromArgb(62, 62, 74))) g.FillPath(b, p);
            using (var b = new SolidBrush(Color.FromArgb(170, 170, 182)))
            {
                float d = 3f * Zoom, cyh = hr.Y + hr.Height / 2 - d / 2, cxh = hr.X + hr.Width / 2;
                for (int i = -3; i <= 3; i++) g.FillEllipse(b, cxh + i * d * 2.2f - d / 2, cyh, d, d);
            }
        }

        // vẽ một phím. idle = vẽ trạng thái nghỉ (cho lớp tĩnh)
        void DrawKey(Graphics g, KeyDef k, Pen pen, bool idle)
        {
            float u = fu, gap = fgap; DateTime now = fnow; Color acc = facc, bg = fbg;
            bool export = fexport, heat = fheat, outline = foutline; int maxCount = fmax; string style = fstyle;
            var r = KeyRect(k);
            if (k.Kind == 8 || k.Kind == 9)
            {
                if (E.Ghost && !export) return;
                pen.Color = Engine.KeyBorder;
                using (var p = RoundRect(new RectangleF(r.X - gap, r.Y - gap, r.Width + 2 * gap, r.Height + 2 * gap), u * 0.7f))
                using (var b = new SolidBrush(outline ? bg : Engine.BodyFill)) { g.FillPath(b, p); g.DrawPath(pen, p); }
                if (k.Kind == 9)
                {
                    var mr = new RectangleF(r.X + u * 0.3f, r.Bottom - u * 0.5f, r.Width - u * 0.6f, u * 0.4f);
                    using (var b = new SolidBrush(Color.FromArgb(140, 140, 152))) g.DrawString(E.PadStatusText(), fMicro, b, mr, center);
                }
                return;
            }
            if (k.PsOnly && style != "ps") return;

            if (k.Kind == 7) { DrawMove(g, r, pen, acc, export); return; }

            var st = E.Peek(k.Vk);
            float t = idle ? 0f : Intensity(st, now);
            int count = st != null ? st.Count : 0;
            if (E.Ghost && !export && t <= 0)
            {
                // chế độ chỉ hiện phím đang bấm: bỏ qua phím đang nghỉ (cần analog / cò vẫn hiện khi đang dùng)
                bool active = false;
                if (k.Kind == 2) active = Math.Abs(E.Pad.LX) > 0.12f || Math.Abs(E.Pad.LY) > 0.12f;
                else if (k.Kind == 3) active = Math.Abs(E.Pad.RX) > 0.12f || Math.Abs(E.Pad.RY) > 0.12f;
                else if (k.Kind == 4) active = E.Pad.LT > 0.02f;
                else if (k.Kind == 5) active = E.Pad.RT > 0.02f;
                if (!active) return;
            }
            if (E.Ripple && !export && !idle && st != null && st.Count > 0)
            {
                double ms = (now - st.DownAt).TotalMilliseconds;
                if (ms < 280)
                {
                    float q = (float)(ms / 280), inf = (2 + q * 7) * Zoom;
                    var rr = RectangleF.Inflate(r, inf, inf);
                    using (var rp = new Pen(Lerp(acc, bg, q), Math.Max(1f, (1 - q) * 3f * Zoom)))
                    {
                        if (k.Kind == 1 || k.Kind == 2 || k.Kind == 3) g.DrawEllipse(rp, rr);
                        else using (var p = RoundRect(rr, 6 * Zoom + inf)) g.DrawPath(rp, p);
                    }
                }
            }
            Color baseFill = heat && maxCount > 0 ? Heat((float)Math.Sqrt(Math.Min(1.0, count / (double)maxCount))) : idleFill;
            bool trig = k.Kind == 4 || k.Kind == 5;
            Color fill = trig ? baseFill : Lerp(baseFill, acc, t);
            pen.Color = Lerp(Engine.KeyBorder, Color.White, t * 0.8f);
            string label = k.Vk >= KbLayout.Pad ? E.PadLabel(k.Vk) : k.Label;
            Color tc = k.Vk >= KbLayout.Pad ? E.PadColor(k.Vk) : Engine.TextIdle;

            if (k.Kind == 1 || k.Kind == 2 || k.Kind == 3)
            {
                using (var b = new SolidBrush(fill)) g.FillEllipse(b, r);
                g.DrawEllipse(pen, r);
                if (k.Kind != 1)
                {
                    var ps = E.Pad;
                    float sx = k.Kind == 2 ? ps.LX : ps.RX, sy = -(k.Kind == 2 ? ps.LY : ps.RY);
                    bool moved = Math.Abs(sx) > 0.12f || Math.Abs(sy) > 0.12f;
                    float dr = r.Width * 0.22f, cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, reach = r.Width / 2 - dr - 2 * Zoom;
                    var dot = new RectangleF(cx + sx * reach - dr, cy + sy * reach - dr, dr * 2, dr * 2);
                    using (var b = new SolidBrush(moved ? (t > 0.5f ? Color.White : acc) : Color.FromArgb(95, 95, 108))) g.FillEllipse(b, dot);
                    if (heat && E.HeatCounts && count > 0) DrawCount(g, r, count, t);
                    return;
                }
            }
            else
            {
                using (var p = RoundRect(r, 6 * Zoom))
                {
                    using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                    if (trig)
                    {
                        float v = k.Kind == 4 ? E.Pad.LT : E.Pad.RT;
                        if (v > 0.02f)
                        {
                            var old = g.Clip; g.SetClip(p, CombineMode.Intersect);
                            using (var b = new SolidBrush(acc)) g.FillRectangle(b, r.X, r.Y, r.Width * v, r.Height);
                            g.Clip = old;
                        }
                        t = v;
                    }
                    g.DrawPath(pen, p);
                }
            }

            // thời gian giữ phím
            string hold = null;
            if (E.HoldTime && !idle && st != null && st.Down && !export)
            {
                double held = (now - st.DownAt).TotalSeconds;
                if (held >= 0.3) hold = held < 10 ? held.ToString("0.0", CultureInfo.InvariantCulture) + "s" : ((int)held) + "s";
            }
            Color textCol = Lerp(tc, Color.FromArgb(15, 15, 15), t);
            RectangleF lr = r;
            if (hold != null && r.Height > u * 0.5f)
            {
                lr = new RectangleF(r.X, r.Y, r.Width, r.Height * 0.62f);
                var hrr = new RectangleF(r.X, r.Y + r.Height * 0.55f, r.Width, r.Height * 0.42f);
                using (var b = new SolidBrush(textCol)) g.DrawString(hold, fMicro, b, hrr, center);
            }
            if (label.Length > 0)
            {
                Font f = label.Length <= 2 ? fBig : fSmall;
                if (hold != null && f == fBig) f = fSmall;
                if (g.MeasureString(label, f).Width > lr.Width - 2) f = fTiny;
                if (g.MeasureString(label, f).Width > lr.Width - 2) f = fMicro;
                using (var b = new SolidBrush(textCol)) g.DrawString(label, f, b, lr, center);
            }
            if (heat && E.HeatCounts && count > 0 && hold == null) DrawCount(g, r, count, t);
        }

        Color idleFill = Engine.KeyIdle;

        // vòng hướng di chuyển chuột
        void DrawMove(Graphics g, RectangleF r, Pen pen, Color acc, bool export)
        {
            float mx = E.MoveX, my = E.MoveY;
            bool moving = Math.Abs(mx) + Math.Abs(my) > 0.03f;
            if (E.Ghost && !export && !moving) return;
            using (var b = new SolidBrush(idleFill)) g.FillEllipse(b, r);
            pen.Color = Engine.KeyBorder; g.DrawEllipse(pen, r);
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, reach = r.Width / 2 - 4 * Zoom;
            using (var cp = new Pen(Color.FromArgb(70, 70, 82), 1f * Zoom))
            { g.DrawLine(cp, cx - reach, cy, cx + reach, cy); g.DrawLine(cp, cx, cy - reach, cx, cy + reach); }
            float len = (float)Math.Sqrt(mx * mx + my * my);
            if (len > 1) { mx /= len; my /= len; }
            float ex = cx + mx * reach, ey = cy + my * reach, dr = 3.5f * Zoom;
            if (moving)
                using (var lp = new Pen(acc, 2.5f * Zoom)) { lp.EndCap = LineCap.Round; lp.StartCap = LineCap.Round; g.DrawLine(lp, cx, cy, ex, ey); }
            using (var b = new SolidBrush(moving ? acc : Color.FromArgb(95, 95, 108))) g.FillEllipse(b, ex - dr, ey - dr, dr * 2, dr * 2);
        }

        void DrawCount(Graphics g, RectangleF r, int count, float t)
        {
            if (r.Width < U * Zoom * 0.55f) return;
            string s = count > 9999 ? (count / 1000) + "k" : count.ToString();
            var cr = new RectangleF(r.X + 2 * Zoom, r.Bottom - fMicro.Height - 1 * Zoom, r.Width - 5 * Zoom, fMicro.Height);
            using (var b = new SolidBrush(Lerp(Color.FromArgb(235, 235, 240), Color.FromArgb(30, 30, 30), t)))
                g.DrawString(s, fMicro, b, cr, new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far });
        }

        void DrawStats(Graphics g, float u, float pad, float y0, Color acc)
        {
            float h = u * 0.72f, y = y0 + u * 0.15f, x = pad, sp = u * 0.12f;
            string[] names = { "WPM", "APM", "KPS", L.T("Đỉnh", "Peak"), L.T("Tổng", "Total"), L.T("Phiên", "Session") };
            string[] vals = { E.StatWpm.ToString(), E.StatApm.ToString(), E.StatKps.ToString(), E.StatPeakKps.ToString(), E.TotalPresses.ToString(), E.SessionText() };
            var left = new StringFormat { LineAlignment = StringAlignment.Center };
            for (int i = 0; i < names.Length; i++)
            {
                float wn = g.MeasureString(names[i], fSmall).Width, wv = g.MeasureString(vals[i], fHist).Width;
                float w = wn + wv + u * 0.45f;
                if (x + w > ClientSize.Width - pad - 20 * Zoom) break; // chừa chỗ ô đổi cỡ
                var r = new RectangleF(x, y, w, h);
                using (var p = RoundRect(r, h / 2)) using (var b = new SolidBrush(idleFill)) { g.FillPath(b, p); if (E.Theme == "outline") using (var bp = new Pen(Engine.KeyBorder, 1.2f * Zoom)) g.DrawPath(bp, p); }
                using (var b = new SolidBrush(E.Theme == "outline" ? Engine.TextIdle : Color.FromArgb(150, 150, 162))) g.DrawString(names[i], fSmall, b, new RectangleF(x + u * 0.18f, y, wn + 2, h), left);
                using (var b = new SolidBrush(acc)) g.DrawString(vals[i], fHist, b, new RectangleF(x + u * 0.18f + wn + u * 0.06f, y, wv + 4, h), left);
                x += w + sp;
            }
        }

        void DrawHistory(Graphics g, float u, float pad, float y0, DateTime now, Color acc)
        {
            float h = u * 0.72f, y = y0 + u * 0.15f, maxW = ClientSize.Width - 2 * pad - 20 * Zoom, sp = u * 0.12f;
            var items = new List<KeyValuePair<string, float>>();
            float total = 0;
            var hist = E.Hist;
            for (int i = hist.Count - 1; i >= 0; i--)
            {
                var it = hist[i];
                if ((now - it.T).TotalSeconds > Engine.HistSec) break;
                string s = it.Text;
                if (it.Count > 1) s += " ×" + it.Count;
                if (it.Hold >= 0) s += " " + it.Hold.ToString("0.0", CultureInfo.InvariantCulture) + "s";
                float w = g.MeasureString(s, fHist).Width + u * 0.35f;
                if (total + w > maxW) break;
                total += w + sp;
                items.Insert(0, new KeyValuePair<string, float>(s, w));
            }
            float x = pad;
            for (int i = 0; i < items.Count; i++)
            {
                bool newest = i == items.Count - 1;
                var r = new RectangleF(x, y, items[i].Value, h);
                using (var p = RoundRect(r, h / 2)) using (var b = new SolidBrush(newest ? acc : idleFill)) { g.FillPath(b, p); if (!newest && E.Theme == "outline") using (var bp = new Pen(Engine.KeyBorder, 1.2f * Zoom)) g.DrawPath(bp, p); }
                using (var b = new SolidBrush(newest ? Color.FromArgb(15, 15, 15) : Engine.TextIdle)) g.DrawString(items[i].Key, fHist, b, r, center);
                x += items[i].Value + sp;
            }
        }

        // ---------- kéo / đổi cỡ ----------
        RectangleF GripRect() { float s = 18 * Zoom; return new RectangleF(ClientSize.Width - s, ClientSize.Height - s, s, s); }

        void DrawGrip(Graphics g)
        {
            var r = GripRect();
            using (var b = new SolidBrush(Color.FromArgb(62, 62, 74))) using (var p = RoundRect(r, 4 * Zoom)) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(225, 225, 232), 1.5f * Zoom))
                for (int i = 1; i <= 3; i++)
                {
                    float o = r.Width * (0.22f * i + 0.05f);
                    g.DrawLine(pen, r.Right - 3 * Zoom, r.Bottom - o, r.Right - o, r.Bottom - 3 * Zoom);
                }
        }

        bool resizing; float rsScale; int rsW, rsH, rsX, rsY;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (E.Locked || e.Button != MouseButtons.Left) return;
            if (GripRect().Contains(e.Location))
            {
                resizing = true; rsScale = Zoom; rsW = ClientSize.Width; rsH = ClientSize.Height;
                rsX = Cursor.Position.X; rsY = Cursor.Position.Y; Capture = true; return;
            }
            ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (resizing)
            {
                var c = Cursor.Position;
                float fx = (rsW + (c.X - rsX)) / (float)rsW, fy = (rsH + (c.Y - rsY)) / (float)rsH;
                float f = Math.Abs(fx - 1) > Math.Abs(fy - 1) ? fx : fy;
                float ns = Math.Max(0.3f, Math.Min(3f, rsScale * f));
                if (Math.Abs(ns - Zoom) > 0.005f) { Zoom = ns; Relayout(); Update(); }
                return;
            }
            Cursor = (!E.Locked && GripRect().Contains(e.Location)) ? Cursors.SizeNWSE : Cursors.SizeAll;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (resizing) { resizing = false; Capture = false; E.MarkMoved(); }
        }
    }
}
