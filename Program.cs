#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.TypeSystem;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new BcCorpWindow());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "BC.Corp");
        }
    }
}

internal sealed class BcCorpWindow : Form
{
    private static readonly Color BgWindow = Color.FromArgb(26, 27, 30);
    private static readonly Color BgHeader = Color.FromArgb(37, 39, 44);
    private static readonly Color BgSidebar = Color.FromArgb(31, 33, 38);
    private static readonly Color BgEditor = Color.FromArgb(30, 31, 34);
    private static readonly Color Accent = Color.FromArgb(86, 156, 214);
    private static readonly Color Border = Color.FromArgb(56, 60, 68);

    private static readonly string[] BinaryAndCodeExts = new string[]
    {
        ".exe", ".dll", ".cs", ".cpp", ".c", ".h", ".hpp", ".py", ".pyw", ".pyi", ".pyc", ".pyd", ".json", ".xml", ".ini", ".txt", ".md", ".bat", ".ps1"
    };

    private bool isRu = string.Equals(
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
        "ru",
        StringComparison.OrdinalIgnoreCase
    );
    private bool treeExpanded = true;

    private readonly Button openAnyBtn;
    private readonly Button folderBtn;
    private readonly Button copyBtn;
    private readonly Button saveTabBtn;
    private readonly Button dumpBtn;
    private readonly Button expandBtn;
    private readonly Button clearBtn;
    private readonly Button goBtn;
    private readonly Button langBtn;
    private readonly Label sideTitle;
    private readonly TreeView tree;
    private readonly TextBox treeFilterBox;
    private readonly TabControl tabs;
    private readonly TextBox smartBox;
    private readonly Label statusLabel;
    private readonly ComboBox viewFilter;
    private readonly List<FileBundle> loadedBundles = new List<FileBundle>();
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList); [DllImport("user32.dll")] private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow); [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex); [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    private readonly ImageList treeIcons = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
    private string lastDumpDir = "";
    private int lastSearchIndex;

    public BcCorpWindow()
    {
        Size = new Size(1380, 850);
        MinimumSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgWindow;
        ForeColor = Color.FromArgb(234, 240, 248);
        AllowDrop = true; KeyPreview = true; var prevBounds = Bounds; var prevState = WindowState; bool isFull = false; KeyDown += (_, e) => { if (e.KeyCode == Keys.F11) { e.SuppressKeyPress = true; if (!isFull) { prevState = WindowState; prevBounds = Bounds; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Maximized; isFull = true; } else { FormBorderStyle = FormBorderStyle.Sizable; WindowState = prevState; if (prevState == FormWindowState.Normal) Bounds = prevBounds; isFull = false; } } };

        var topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(10, 11, 10, 8),
            BackColor = BgHeader,
            WrapContents = false
        };
        topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Border, 1f);
            e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
        };

        var brandBadge = new Label
        {
            Text = "BC.Corp",
            AutoSize = true, MinimumSize = new Size(88, 32), Padding = new Padding(8, 0, 8, 0),
            Height = 32,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(24, 52, 92),
            ForeColor = Accent,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Margin = new Padding(0, 1, 8, 0)
        };

        openAnyBtn = MakeButton("", 118, true);
        openAnyBtn.Click += async (_, _) => await PickAnyFilesAsync();

        folderBtn = MakeButton("", 72, true);
        folderBtn.Click += async (_, _) => await PickFolderAsync();

        copyBtn = MakeButton("", 92, false);
        copyBtn.Click += (_, _) =>
        {
            RichTextBox? rtb = GetActiveEditor();
            if (rtb != null && rtb.Text.Length > 0)
            {
                Clipboard.SetText(rtb.Text);
                statusLabel.Text = T(
                    "  BC.Corp | Скопировано строк: " + rtb.Lines.Length,
                    "  BC.Corp | Copied lines: " + rtb.Lines.Length
                );
            }
        };

        saveTabBtn = MakeButton("", 92, false);
        saveTabBtn.Click += (_, _) => SaveCurrentTab();

        dumpBtn = MakeButton("", 68, false);
        dumpBtn.Click += (_, _) =>
        {
            if (!string.IsNullOrEmpty(lastDumpDir) && Directory.Exists(lastDumpDir))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", lastDumpDir) { UseShellExecute = true });
            }
            else
            {
                statusLabel.Text = T(
                    "  BC.Corp | Сначала открой файл, папку или .zip",
                    "  BC.Corp | Open a file, folder, or .zip first"
                );
            }
        };

        expandBtn = MakeButton("", 92, false);
        expandBtn.Click += (_, _) =>
        {
            tree.BeginUpdate();
            if (treeExpanded)
            {
                tree.CollapseAll();
                treeExpanded = false;
            }
            else
            {
                tree.ExpandAll();
                treeExpanded = true;
            }
            tree.EndUpdate(); try { ShowScrollBar(tree.Handle, 3, false); } catch { }
            expandBtn.Text = treeExpanded ? T("Свернуть", "Collapse") : T("Развернуть", "Expand");
        };

        clearBtn = MakeButton("", 82, false);
        clearBtn.Click += (_, _) =>
        {
            loadedBundles.Clear();
            tree.Nodes.Clear();
            tabs.TabPages.Clear();
            statusLabel.Text = T(
                "  BC.Corp | Рабочая область очищена",
                "  BC.Corp | Workspace cleared"
            );
        };

        viewFilter = new ComboBox
        {
            Width = 132,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = BgSidebar,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(4, 5, 5, 0)
        };
        viewFilter.SelectedIndexChanged += (_, _) => RebuildTree();

        smartBox = new TextBox
        {
            Width = 225,
            BackColor = BgSidebar,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(4, 5, 5, 0)
        };
        smartBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await RunSmartInputAsync();
            }
        };

        goBtn = MakeButton("", 84, false);
        goBtn.Click += async (_, _) => await RunSmartInputAsync();

        langBtn = MakeButton("", 46, false);
        langBtn.Click += (_, _) =>
        {
            isRu = !isRu;
            ApplyLanguage(); try { using var icBmp = new Bitmap(64, 64); using (var ig = Graphics.FromImage(icBmp)) { ig.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; ig.Clear(Color.FromArgb(20, 22, 27)); using (var r1 = new Pen(Color.FromArgb(46, 98, 162), 2f)) ig.DrawEllipse(r1, 3, 3, 58, 58); using (var r2 = new Pen(Color.FromArgb(72, 166, 255), 2.5f)) ig.DrawEllipse(r2, 9, 9, 46, 46); Point[] dm = new Point[] { new Point(32, 10), new Point(54, 32), new Point(32, 54), new Point(10, 32) }; using (var df = new SolidBrush(Color.FromArgb(28, 56, 96))) using (var dp = new Pen(Color.FromArgb(92, 184, 255), 2.2f)) { ig.FillPolygon(df, dm); ig.DrawPolygon(dp, dm); } using var lf = new Font("Consolas", 13.5f, FontStyle.Bold); TextRenderer.DrawText(ig, "BC", lf, new Rectangle(0, 1, 64, 62), Color.FromArgb(236, 244, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); } Icon liveIc = (Icon)Icon.FromHandle(icBmp.GetHicon()).Clone(); Icon = liveIc; SendMessage(Handle, 0x0080, IntPtr.Zero, liveIc.Handle); SendMessage(Handle, 0x0080, (IntPtr)1, liveIc.Handle); } catch { }
            Invalidate(true);
        };

        topBar.Controls.Add(brandBadge);
        topBar.Controls.Add(openAnyBtn);
        topBar.Controls.Add(folderBtn);
        topBar.Controls.Add(copyBtn);
        topBar.Controls.Add(saveTabBtn);
        topBar.Controls.Add(dumpBtn);
        topBar.Controls.Add(expandBtn);
        topBar.Controls.Add(clearBtn);
        topBar.Controls.Add(viewFilter);
        topBar.Controls.Add(smartBox);
        topBar.Controls.Add(goBtn);
        topBar.Controls.Add(langBtn);

        statusLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = BgHeader,
            ForeColor = Color.FromArgb(150, 208, 255),
            Font = new Font("Segoe UI", 9f)
        };
        statusLabel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border, 1f);
            e.Graphics.DrawLine(pen, 0, 0, statusLabel.Width, 0);
        };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 335,
            SplitterWidth = 1,
            BackColor = Color.FromArgb(30, 31, 34)
        };

        var sideTop = new Panel
        {
            Dock = DockStyle.Top,
            Height = 82,
            Padding = new Padding(12, 16, 12, 10),
            BackColor = BgSidebar
        };

        sideTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(132, 148, 174),
            Font = new Font("Segoe UI", 8f, FontStyle.Bold)
        };

        treeFilterBox = new TextBox
        {
            Dock = DockStyle.Bottom,
            BackColor = BgEditor,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9f)
        };
        treeFilterBox.TextChanged += (_, _) => RebuildTree();

        sideTop.Controls.Add(treeFilterBox);
        sideTop.Controls.Add(sideTitle);

        tree = new TreeView
        {
            Dock = DockStyle.Fill,
            BackColor = BgSidebar,
            ForeColor = Color.FromArgb(224, 232, 244),
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            ItemHeight = 26,
            Indent = 18,
            FullRowSelect = true,
            HideSelection = false,
            AllowDrop = true
        };
                treeIcons.Images.Add("folder", MakeBadgeIcon(Color.FromArgb(196, 152, 62), "D"));
        treeIcons.Images.Add("cs", MakeBadgeIcon(Color.FromArgb(52, 132, 82), "C#"));
        treeIcons.Images.Add("cpp", MakeBadgeIcon(Color.FromArgb(58, 114, 186), "C+"));
        treeIcons.Images.Add("py", MakeBadgeIcon(Color.FromArgb(182, 142, 46), "PY"));
        var bcBmp = new Bitmap(16, 16); using (var bg = Graphics.FromImage(bcBmp)) { DrawMiniEmblem(bg, 8, 8); } treeIcons.Images.Add("bin", bcBmp);
        treeIcons.Images.Add("info", MakeBadgeIcon(Color.FromArgb(88, 96, 112), "IN"));
        tree.ImageList = treeIcons;
        tree.HandleCreated += (_, _) => { try { SetWindowTheme(tree.Handle, "DarkMode_Explorer", null); ShowScrollBar(tree.Handle, 3, false); SetWindowLong(tree.Handle, -16, GetWindowLong(tree.Handle, -16) | 0x8000); } catch { } };
        tree.AfterSelect += OnTreeSelect;
        tree.DragEnter += OnDragEnterAny;
        tree.DragDrop += OnDragDropAny;

        tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.25f),
            DrawMode = TabDrawMode.OwnerDrawFixed,
            SizeMode = TabSizeMode.Fixed,
            ItemSize = new Size(182, 32),
            Padding = new Point(12, 4), Appearance = TabAppearance.FlatButtons,
AllowDrop = true
};
tabs.DrawItem += DrawDarkTab; _ = new BorderlessTabHook(tabs);
tabs.MouseDown += OnTabMouseDown;
tabs.MouseDoubleClick += OnTabDoubleClick;
tabs.DragEnter += OnDragEnterAny;
tabs.DragDrop += OnDragDropAny;
split.Panel1.AllowDrop = true;
split.Panel1.DragEnter += OnDragEnterAny;
split.Panel1.DragDrop += OnDragDropAny;
split.Panel1.Controls.Add(tree);
split.Panel1.Controls.Add(sideTop);
split.Panel2.AllowDrop = true;
split.Panel2.BackColor = BgEditor;
split.Panel2.DragEnter += OnDragEnterAny;
split.Panel2.DragDrop += OnDragDropAny;
tabs.Visible = false; var tabClip = new Panel { Dock = DockStyle.Fill, BackColor = BgEditor, Padding = new Padding(0) }; // DrawEngineCanvas
        tabClip.Paint += (_, pe) =>
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int w = tabClip.Width;
            int h = tabClip.Height;
            g.Clear(Color.FromArgb(20, 22, 27));

            using (var gridPen = new Pen(Color.FromArgb(29, 32, 39), 1f))
            {
                for (int x = 0; x < w; x += 36) g.DrawLine(gridPen, x, 0, x, h);
                for (int y = 0; y < h; y += 36) g.DrawLine(gridPen, 0, y, w, y);
            }
            using (var majorPen = new Pen(Color.FromArgb(37, 42, 52), 1f))
            {
                for (int x = 0; x < w; x += 180) g.DrawLine(majorPen, x, 0, x, h);
                for (int y = 0; y < h; y += 180) g.DrawLine(majorPen, 0, y, w, y);
            }

            int cx = w / 2;
            int cy = h / 2 - 18;

            using (var ringPen = new Pen(Color.FromArgb(46, 98, 162), 1.5f))
                g.DrawEllipse(ringPen, cx - 84, cy - 84, 168, 168);
            using (var innerRing = new Pen(Color.FromArgb(72, 166, 255), 2f))
                g.DrawEllipse(innerRing, cx - 58, cy - 58, 116, 116);

            Point[] diamond = new Point[]
            {
                new Point(cx, cy - 42),
                new Point(cx + 42, cy),
                new Point(cx, cy + 42),
                new Point(cx - 42, cy)
            };
            using (var dFill = new SolidBrush(Color.FromArgb(28, 56, 96)))
            using (var dPen = new Pen(Color.FromArgb(92, 184, 255), 2.2f))
            {
                g.FillPolygon(dFill, diamond);
                g.DrawPolygon(dPen, diamond);
            }

            using var logoFont = new Font("Consolas", 16f, FontStyle.Bold);
            TextRenderer.DrawText(g, "BC", logoFont, new Rectangle(cx - 40, cy - 18, 80, 36), Color.FromArgb(236, 244, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoClipping);

            string line1 = isRu
                ? "BC.CORP // \u0418\u041D\u0421\u041F\u0415\u041A\u0422\u041E\u0420 \u0414\u0412\u0418\u0416\u041A\u0410"
                : "BC.CORP // ENGINE INSPECTOR";
            string line2 = isRu
                ? "DOTNET  |  \u041D\u0410\u0422\u0418\u0412\u041D\u042B\u0419 PE  |  PYTHON  |  \u0410\u0420\u0425\u0418\u0412\u042B"
                : "DOTNET  |  NATIVE PE  |  PYTHON  |  ARCHIVES";
            string line3 = isRu
                ? "[ \u0424\u0430\u0439\u043B\u044B / ZIP ]    [ \u041F\u0430\u043F\u043A\u0430 ]    [ F11 \u041F\u043E\u043B\u043D\u044B\u0439 \u044D\u043A\u0440\u0430\u043D ]"
                : "[ Files / ZIP ]    [ Folder ]    [ F11 Fullscreen ]";

            using var titleFont = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            using var c1 = new SolidBrush(Color.FromArgb(204, 220, 240));
            using var c2 = new SolidBrush(Color.FromArgb(118, 144, 178));
            using var c3 = new SolidBrush(Color.FromArgb(84, 162, 236));
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(line1, titleFont, c1, new RectangleF(0, cy + 96, w, 32), sf);
            g.DrawString(line2, subFont, c2, new RectangleF(0, cy + 130, w, 24), sf);
            g.DrawString(line3, subFont, c3, new RectangleF(0, cy + 158, w, 24), sf);
        };
        tabClip.Resize += (_, _) => tabClip.Invalidate(); tabs.Dock = DockStyle.Fill; var tabSeamMask = new Panel { Height = 5, BackColor = BgEditor, Dock = DockStyle.None }; tabClip.Resize += (_, _) => { tabSeamMask.Location = new Point(0, 27); tabSeamMask.Size = new Size(tabClip.Width, 5); tabSeamMask.BringToFront(); }; tabClip.Controls.Add(tabs);  split.Panel2.Controls.Add(tabClip); tabs.ControlAdded += (_, _) => tabs.Visible = tabs.TabPages.Count > 0; tabs.ControlRemoved += (_, _) => tabs.Visible = tabs.TabPages.Count > 1; Shown += (_, _) => split.SplitterDistance = 320;
DragEnter += OnDragEnterAny;
DragDrop += OnDragDropAny;
Controls.Add(split);
Controls.Add(statusLabel);
Controls.Add(topBar);
ApplyLanguage(); try { using var icBmp = new Bitmap(64, 64); using (var ig = Graphics.FromImage(icBmp)) { ig.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; ig.Clear(Color.FromArgb(20, 22, 27)); using (var r1 = new Pen(Color.FromArgb(46, 98, 162), 2f)) ig.DrawEllipse(r1, 3, 3, 58, 58); using (var r2 = new Pen(Color.FromArgb(72, 166, 255), 2.5f)) ig.DrawEllipse(r2, 9, 9, 46, 46); Point[] dm = new Point[] { new Point(32, 10), new Point(54, 32), new Point(32, 54), new Point(10, 32) }; using (var df = new SolidBrush(Color.FromArgb(28, 56, 96))) using (var dp = new Pen(Color.FromArgb(92, 184, 255), 2.2f)) { ig.FillPolygon(df, dm); ig.DrawPolygon(dp, dm); } using var lf = new Font("Consolas", 13.5f, FontStyle.Bold); TextRenderer.DrawText(ig, "BC", lf, new Rectangle(0, 1, 64, 62), Color.FromArgb(236, 244, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); } Icon liveIc = (Icon)Icon.FromHandle(icBmp.GetHicon()).Clone(); Icon = liveIc; SendMessage(Handle, 0x0080, IntPtr.Zero, liveIc.Handle); SendMessage(Handle, 0x0080, (IntPtr)1, liveIc.Handle); } catch { }
}
private string T(string ru, string en) => isRu ? ru : en;
private void ApplyLanguage()
{
int prevFilterIdx = viewFilter.SelectedIndex >= 0 ? viewFilter.SelectedIndex : 0;
Text = T(
"BC.Corp — Инспектор и декомпилятор (ZIP / Папки / EXE / DLL / Код)",
"BC.Corp — Inspector & Decompiler (ZIP / Folders / EXE / DLL / Code)"
);
openAnyBtn.Text = T("Файлы / ZIP", "Files / ZIP");
folderBtn.Text = T("Папка", "Folder");
copyBtn.Text = T("Копировать", "Copy");
saveTabBtn.Text = T("Сохранить", "Save As");
dumpBtn.Text = T("Дамп", "Dump");
expandBtn.Text = treeExpanded ? T("Свернуть", "Collapse") : T("Развернуть", "Expand");
clearBtn.Text = T("Очистить", "Clear");
goBtn.Text = T("Найти / Откр.", "Go / Find");
langBtn.Text = isRu ? "RU" : "EN";
sideTitle.Text = T("BC.CORP • ПРОВОДНИК ФАЙЛОВ", "BC.CORP • FILE EXPLORER");
treeFilterBox.PlaceholderText = T("Фильтр по имени файла или класса...", "Filter by file or class name...");
smartBox.PlaceholderText = T("Путь к ZIP/папке/файлу или поиск...", "Path to ZIP/folder/file or search...");
viewFilter.Items.Clear();
viewFilter.Items.AddRange(new object[]
{
T("Все разделы", "All sections"),
T("Только C#", "C# only"),
T("Только C++", "C++ only"),
T("Только Python", "Python only"),
T("PE / строки", "PE / strings")
});
viewFilter.SelectedIndex = prevFilterIdx;
statusLabel.Text = T(
"  BC.Corp | Язык системы: RU | Открой .exe, .dll, папку или .zip",
"  BC.Corp | System language: EN | Open .exe, .dll, folder, or .zip"
);
}
    private static Bitmap MakeBadgeIcon(Color bg, string label)
    {
        var bmp = new Bitmap(16, 16);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var br = new SolidBrush(bg))
        {
            g.FillRectangle(br, 1, 2, 14, 12);
        }
        using var f = new Font("Segoe UI", 6.2f, FontStyle.Bold);
        TextRenderer.DrawText(g, label, f, new Rectangle(0, 1, 16, 14), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        return bmp;
    }

    private string EnsureIconKey(string filePath, string fallbackKey)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return fallbackKey;
        string key = "exe:" + filePath.ToLowerInvariant();
        if (treeIcons.Images.ContainsKey(key)) return key;
        try
        {
            using Icon ic = Icon.ExtractAssociatedIcon(filePath);
            if (ic != null)
            {
                treeIcons.Images.Add(key, ic.ToBitmap());
                return key;
            }
        }
        catch { }
        return fallbackKey;
    }
        [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private static Icon BuildEmblemIcon()
    {
        using var bmp = new Bitmap(64, 64);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.FromArgb(20, 22, 27));
            using (var r1 = new Pen(Color.FromArgb(46, 98, 162), 2f))
                g.DrawEllipse(r1, 3, 3, 58, 58);
            using (var r2 = new Pen(Color.FromArgb(72, 166, 255), 2.5f))
                g.DrawEllipse(r2, 9, 9, 46, 46);
            Point[] d = new Point[]
            {
                new Point(32, 10),
                new Point(54, 32),
                new Point(32, 54),
                new Point(10, 32)
            };
            using (var fill = new SolidBrush(Color.FromArgb(28, 56, 96)))
            using (var pen = new Pen(Color.FromArgb(92, 184, 255), 2.2f))
            {
                g.FillPolygon(fill, d);
                g.DrawPolygon(pen, d);
            }
            using var f = new Font("Consolas", 13.5f, FontStyle.Bold);
            TextRenderer.DrawText(g, "BC", f, new Rectangle(0, 1, 64, 62), Color.FromArgb(236, 244, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        IntPtr hIcon = bmp.GetHicon();
        return (Icon)Icon.FromHandle(hIcon).Clone();
    }
    private static Button MakeButton(string text, int width, bool primary)
{
var btn = new Button
{
Text = text,
AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(width, 32), Padding = new Padding(8, 0, 8, 0),
Height = 32,
FlatStyle = FlatStyle.Flat,
BackColor = primary ? Color.FromArgb(34, 102, 194) : Color.FromArgb(30, 39, 54),
ForeColor = Color.White,
Font = new Font("Segoe UI", 8.8f, primary ? FontStyle.Bold : FontStyle.Regular),
Cursor = Cursors.Hand,
Margin = new Padding(0, 1, 5, 0)
};
btn.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(52, 64, 86);
btn.FlatAppearance.BorderSize = 1;
btn.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(48, 122, 220) : Color.FromArgb(42, 54, 74);
return btn;
}
private void SaveCurrentTab()
{
RichTextBox? rtb = GetActiveEditor();
if (rtb == null || tabs.SelectedTab == null) return;
using var dialog = new SaveFileDialog
{
FileName = tabs.SelectedTab.Text,
Filter = T("Все файлы (.)|.", "All files (.)|.")
};
if (dialog.ShowDialog(this) == DialogResult.OK)
{
File.WriteAllText(dialog.FileName, rtb.Text, Encoding.UTF8);
statusLabel.Text = T("  BC.Corp | Сохранено: ", "  BC.Corp | Saved: ") + dialog.FileName;
}
}
private async Task RunSmartInputAsync()
{
string raw = smartBox.Text.Trim().Trim((char)34);
if (string.IsNullOrEmpty(raw)) return;
if (File.Exists(raw) || Directory.Exists(raw))
{
await LoadPathsAsync(new string[] { raw });
return;
}
FindNext(raw);
}
private void FindNext(string query)
{
RichTextBox? rtb = GetActiveEditor();
if (rtb == null)
{
statusLabel.Text = T("  Открой файл слева для поиска: ", "  Open a file on the left to search: ") + query;
return;
}
int idx = rtb.Text.IndexOf(query, lastSearchIndex, StringComparison.OrdinalIgnoreCase);
if (idx < 0 && lastSearchIndex > 0)
{
idx = rtb.Text.IndexOf(query, 0, StringComparison.OrdinalIgnoreCase);
}
if (idx >= 0)
{
rtb.Focus();
rtb.Select(idx, query.Length);
rtb.ScrollToCaret();
lastSearchIndex = idx + query.Length;
statusLabel.Text = T("  Найдено: ", "  Found: ") + query;
}
else
{
statusLabel.Text = T("  Совпадений нет: ", "  No matches: ") + query;
}
}
    private static void DrawMiniEmblem(Graphics g, int cx, int cy)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var ring = new Pen(Color.FromArgb(72, 166, 255), 1.2f))
        {
            g.DrawEllipse(ring, cx - 6, cy - 6, 12, 12);
        }
        Point[] d = new Point[]
        {
            new Point(cx, cy - 5),
            new Point(cx + 5, cy),
            new Point(cx, cy + 5),
            new Point(cx - 5, cy)
        };
        using (var fill = new SolidBrush(Color.FromArgb(28, 56, 96)))
        using (var pen = new Pen(Color.FromArgb(92, 184, 255), 1.1f))
        {
            g.FillPolygon(fill, d);
            g.DrawPolygon(pen, d);
        }
    }
    private void DrawDarkTab(object? sender, DrawItemEventArgs e)
{
if (e.Index < 0 || e.Index >= tabs.TabPages.Count) return;
Graphics g = e.Graphics;
g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
TabPage page = tabs.TabPages[e.Index];
Rectangle rect = e.Bounds;
bool active = e.Index == tabs.SelectedIndex;
using (var bg = new SolidBrush(active ? BgEditor : BgHeader))
{
g.FillRectangle(bg, rect);
}
if (active)
{
using var accentBrush = new SolidBrush(Accent);
g.FillRectangle(accentBrush, rect.X, rect.Y, rect.Width, 3);
}
using (var border = new Pen(Color.FromArgb(38, 40, 46), 1f))
{
g.DrawLine(border, rect.Right - 1, rect.Y, rect.Right - 1, rect.Bottom);
}
DrawMiniEmblem(g, rect.X + 12, rect.Y + rect.Height / 2); string title = page.Text.Length > 15 ? page.Text.Substring(0, 13) + ".." : page.Text;
TextRenderer.DrawText(
g,
title,
tabs.Font,
new Rectangle(rect.X + 22, rect.Y + 3, rect.Width - 42, rect.Height - 4),
active ? Color.White : Color.FromArgb(158, 170, 190),
TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
);
TextRenderer.DrawText(
g,
"x",
tabs.Font,
new Rectangle(rect.Right - 22, rect.Y + 2, 18, rect.Height - 4),
active ? Color.FromArgb(196, 206, 224) : Color.FromArgb(115, 128, 148),
TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
);
}
private void OnTabMouseDown(object? sender, MouseEventArgs e)
{
for (int i = 0; i < tabs.TabPages.Count; i++)
{
Rectangle rect = tabs.GetTabRect(i);
Rectangle closeBox = new Rectangle(rect.Right - 22, rect.Y + 4, 18, rect.Height - 8);
if (closeBox.Contains(e.Location))
{
tabs.TabPages.RemoveAt(i);
return;
}
}
}
private void OnTabDoubleClick(object? sender, MouseEventArgs e)
{
for (int i = 0; i < tabs.TabPages.Count; i++)
{
if (tabs.GetTabRect(i).Contains(e.Location))
{
tabs.TabPages.RemoveAt(i);
return;
}
}
}
private RichTextBox? GetActiveEditor()
{
if (tabs.SelectedTab != null && tabs.SelectedTab.Controls.Count > 0)
{
return tabs.SelectedTab.Controls[0] as RichTextBox;
}
return null;
}
private void OnDragEnterAny(object? sender, DragEventArgs e)
{
e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
? DragDropEffects.Copy
: DragDropEffects.None;
}
private async void OnDragDropAny(object? sender, DragEventArgs e)
{
if (e.Data?.GetData(DataFormats.FileDrop) is string[] items && items.Length > 0)
{
await LoadPathsAsync(items);
}
}
private async Task PickAnyFilesAsync()
{
using var dialog = new OpenFileDialog
{
Multiselect = true,
Filter = T(
"Все файлы (.)|.|Архивы ZIP (.zip)|.zip|Программы и библиотеки (.exe;.dll)|.exe;.dll|Исходный код (.cs;.cpp;.c;.h;.hpp;.py)|.cs;.cpp;.c;.h;.hpp;.py",
"All files (.)|.|ZIP archives (.zip)|.zip|Binaries (.exe;.dll)|.exe;.dll|Source code (.cs;.cpp;.c;.h;.hpp;.py)|.cs;.cpp;.c;.h;.hpp;.py"
),
FilterIndex = 1
};
if (dialog.ShowDialog(this) == DialogResult.OK)
{
await LoadPathsAsync(dialog.FileNames);
}
}
private async Task PickFolderAsync()
{
using var dialog = new FolderBrowserDialog
{
Description = T(
"Выбери папку с программой, архивами или исходниками",
"Select a folder with binaries, archives, or source files"
),
UseDescriptionForTitle = true
};
if (dialog.ShowDialog(this) == DialogResult.OK)
{
await LoadPathsAsync(new string[] { dialog.SelectedPath });
}
}
private async Task LoadPathsAsync(string[] inputs)
{
var expandedFiles = new List<string>();
foreach (string item in inputs)
{
if (Directory.Exists(item))
{
expandedFiles.AddRange(CollectFolderFiles(item));
}
else if (File.Exists(item) && IsArchiveFile(item))
{
statusLabel.Text = T("  BC.Corp | Распаковка ZIP: ", "  BC.Corp | Extracting ZIP: ") + Path.GetFileName(item) + "...";
try
{
string extractDir = await Task.Run(() => ExtractZipToTemp(item));
expandedFiles.AddRange(CollectFolderFiles(extractDir));
}
catch (Exception ex)
{
statusLabel.Text = T("  Ошибка чтения ZIP: ", "  ZIP read error: ") + ex.Message;
}
}
else if (File.Exists(item))
{
expandedFiles.Add(item);
}
}
if (expandedFiles.Count == 0)
{
statusLabel.Text = T("  Подходящих файлов не найдено", "  No supported files found");
return;
}
VirtualFile? firstOpened = null;
foreach (string path in expandedFiles.Distinct(StringComparer.OrdinalIgnoreCase).Take(60))
{
statusLabel.Text = T("  BC.Corp | Разбираю: ", "  BC.Corp | Inspecting: ") + Path.GetFileName(path) + "...";
FileBundle bundle = await Task.Run(() => SafeInspect(path));
if (!string.IsNullOrEmpty(bundle.DumpDir))
{
lastDumpDir = bundle.DumpDir;
}
loadedBundles.Add(bundle);
firstOpened ??= bundle.Files.FirstOrDefault();
}
RebuildTree();
if (firstOpened != null)
{
OpenInTab(firstOpened);
}
string kind = expandedFiles.Any(f => string.Equals(Path.GetFileName(f), "Assembly-CSharp.dll", StringComparison.OrdinalIgnoreCase))
? "Unity Mono"
: expandedFiles.Any(f => string.Equals(Path.GetFileName(f), "GameAssembly.dll", StringComparison.OrdinalIgnoreCase))
? "Unity IL2CPP"
: loadedBundles.Any(b => b.RootTitle.Contains("(.NET)"))
? ".NET"
: "Native / Source";
statusLabel.Text = T("  BC.Corp | Тип: ", "  BC.Corp | Type: ") + kind
+ T(" | Элементов: ", " | Items: ") + loadedBundles.Count;
}
private static string[] CollectFolderFiles(string root)
{
try
{
return Directory.EnumerateFiles(root, ".", SearchOption.AllDirectories)
.OrderByDescending(f =>
{
string ext = Path.GetExtension(f).ToLowerInvariant();
string fn = Path.GetFileName(f);
if (string.Equals(fn, "Assembly-CSharp.dll", StringComparison.OrdinalIgnoreCase) ||
string.Equals(fn, "Assembly-CSharp-firstpass.dll", StringComparison.OrdinalIgnoreCase))
{
return 5;
}
if (f.IndexOf(@"\Managed", StringComparison.OrdinalIgnoreCase) >= 0 && ext == ".dll")
{
return 4;
}
if (ext == ".dll" || ext == ".exe") return 3;
if (BinaryAndCodeExts.Contains(ext)) return 2;
return 1;
})
.Take(50)
.ToArray();
}
catch
{
return Array.Empty<string>();
}
}
    private static bool IsArchiveFile(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext == ".zip" || ext == ".7z" || ext == ".rar" || ext == ".tar" || ext == ".gz" || ext == ".tgz" || ext == ".bz2" || ext == ".xz";
    }
    private static string ExtractZipToTemp(string zipPath)
{
string name = SanitizeName(Path.GetFileNameWithoutExtension(zipPath));
string target = Path.Combine(Path.GetTempPath(), "BC.Corp_zip", name);
if (Directory.Exists(target))
{
try { Directory.Delete(target, true); } catch { }
}
Directory.CreateDirectory(target);
ZipFile.ExtractToDirectory(zipPath, target, true);
return target;
}
private void RebuildTree()
{
tree.BeginUpdate();
tree.Nodes.Clear();
int filterIndex = viewFilter.SelectedIndex;
string textFilter = treeFilterBox.Text.Trim();
foreach (FileBundle bundle in loadedBundles)
{
string rootIcon = EnsureIconKey(bundle.SourcePath, "bin"); var root = new TreeNode(bundle.RootTitle) { ImageKey = rootIcon, SelectedImageKey = rootIcon }; _ = new TreeNode()
{
ForeColor = Accent
};
var folderMap = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
foreach (VirtualFile vf in bundle.Files)
{
if (!MatchesFilterIndex(vf.LanguageTag, filterIndex)) continue;
if (textFilter.Length > 0 &&
vf.Name.IndexOf(textFilter, StringComparison.OrdinalIgnoreCase) < 0 &&
vf.Folder.IndexOf(textFilter, StringComparison.OrdinalIgnoreCase) < 0 &&
bundle.RootTitle.IndexOf(textFilter, StringComparison.OrdinalIgnoreCase) < 0)
{
continue;
}
TreeNode parent = root;
if (!string.IsNullOrEmpty(vf.Folder))
{
string[] parts = vf.Folder.Split(new char[] { (char)47 }, StringSplitOptions.RemoveEmptyEntries);
string acc = "";
foreach (string part in parts)
{
acc = acc.Length == 0 ? part : acc + "/" + part;
if (!folderMap.TryGetValue(acc, out TreeNode? folderNode))
{
folderNode = new TreeNode(part)
{
ForeColor = Color.FromArgb(242, 206, 118)
};
parent.Nodes.Add(folderNode);
folderMap[acc] = folderNode;
}
parent = folderNode;
}
}
string fk = vf.LanguageTag == "C#" ? "cs" : vf.LanguageTag == "C++" ? "cpp" : vf.LanguageTag == "Python" ? "py" : "info"; parent.Nodes.Add(new TreeNode(vf.Name) { Tag = vf, ImageKey = fk, SelectedImageKey = fk });
}
if (root.Nodes.Count > 0)
{
tree.Nodes.Add(root);
}
}
if (tree.Nodes.Count == 1)
{
tree.Nodes[0].Expand();
}
tree.EndUpdate(); try { ShowScrollBar(tree.Handle, 3, false); } catch { }
}
private static bool MatchesFilterIndex(string tag, int filterIndex)
{
return filterIndex switch
{
1 => tag == "C#",
2 => tag == "C++",
3 => tag == "Python",
4 => tag == "Info",
_ => true
};
}
private void OnTreeSelect(object? sender, TreeViewEventArgs e)
{
if (e.Node?.Tag is VirtualFile vf)
{
OpenInTab(vf);
}
}
private void OpenInTab(VirtualFile vf)
{
string key = vf.Folder + "/" + vf.Name;
foreach (TabPage existing in tabs.TabPages)
{
if (existing.Tag as string == key)
{
tabs.SelectedTab = existing;
return;
}
}
var page = new TabPage(vf.Name)
{
Tag = key,
BackColor = BgEditor
};
var editor = new RichTextBox
{
Dock = DockStyle.Fill,
ReadOnly = true,
WordWrap = false,
ScrollBars = RichTextBoxScrollBars.None,
BackColor = BgEditor,
ForeColor = Color.FromArgb(228, 234, 244),
BorderStyle = BorderStyle.None,
Font = new Font("Consolas", 10.5f),
DetectUrls = false,
Text = vf.Content.Replace("\r\n", "\n")
};
if (vf.LanguageTag != "Info" && editor.TextLength <= 80000)
{
ApplySyntaxColors(editor, vf.LanguageTag);
}
editor.SelectionChanged += (_, _) => { int ln = editor.GetLineFromCharIndex(editor.SelectionStart); int addr = 0x00401000 + ln * 4; statusLabel.Text = "  IDA View  |  " + addr.ToString("X8") + "  |  Ln " + (ln + 1) + " / " + Math.Max(1, editor.Lines.Length) + "  |  " + vf.LanguageTag + "  |  " + vf.Name; }; editor.HandleCreated += (_, _) => { try { SetWindowTheme(editor.Handle, "DarkMode_Explorer", null); ShowScrollBar(editor.Handle, 3, false); } catch { } }; editor.TextChanged += (_, _) => { try { ShowScrollBar(editor.Handle, 3, false); } catch { } }; editor.VScroll += (_, _) => { try { ShowScrollBar(editor.Handle, 3, false); } catch { } }; editor.HScroll += (_, _) => { try { ShowScrollBar(editor.Handle, 3, false); } catch { } }; editor.Resize += (_, _) => { try { ShowScrollBar(editor.Handle, 3, false); } catch { } }; page.Controls.Add(editor);
tabs.TabPages.Add(page);
tabs.SelectedTab = page;
lastSearchIndex = 0;
statusLabel.Text = "  BC.Corp | [" + vf.LanguageTag + "] " + key.TrimStart((char)47) + " | "
+ vf.LineCount + T(" строк | ", " lines | ") + vf.Content.Length + T(" симв.", " chars");
}
private static void ApplySyntaxColors(RichTextBox rtb, string tag)
{
string kwPattern = tag switch
{
"Python" => @"\b(class|def|return|if|elif|else|for|while|import|from|pass|None|True|False)\b",
"C++" => @"\b(struct|class|public|private|protected|void|int|float|double|bool|char|const|return|if|else|for|while|using|namespace|pragma)\b",
_ => @"\b(using|namespace|public|private|internal|protected|static|sealed|class|struct|enum|interface|void|int|string|bool|float|double|var|new|return|if|else|foreach|for|while|switch|case|try|catch|async|await|null|true|false)\b"
};
Color kwColor = Color.FromArgb(86, 156, 214);
Color strColor = Color.FromArgb(206, 145, 120);
Color cmtColor = Color.FromArgb(106, 153, 85);
Color typeColor = Color.FromArgb(78, 201, 176); Color numColor = Color.FromArgb(181, 206, 168); Color dirColor = Color.FromArgb(197, 134, 192); Color callColor = Color.FromArgb(220, 220, 170); string text = rtb.Text;
string dq = ((char)34).ToString();
string strPattern = dq + "[^" + dq + "\n]" + dq;
string cmtPattern = tag == "Python" ? "#[^\n]" : "//[^\n]*";
foreach (Match m in Regex.Matches(text, kwPattern))
{
rtb.Select(m.Index, m.Length);
rtb.SelectionColor = kwColor;
}
foreach (Match m in Regex.Matches(text, strPattern))
{
rtb.Select(m.Index, m.Length);
rtb.SelectionColor = strColor;
}
foreach (Match m in Regex.Matches(text, cmtPattern))
{
rtb.Select(m.Index, m.Length);
rtb.SelectionColor = cmtColor;
}
foreach (Match m in Regex.Matches(text, @"\b(void|int|uint|long|ulong|short|byte|bool|float|double|decimal|char|string|object|Int32|Int64|String|Boolean|Object|Task|List|Dictionary|Vector2|Vector3)\b")) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = typeColor; } foreach (Match m in Regex.Matches(text, @"\b(0x[0-9A-Fa-f]+|\d+(\.\d+)?)\b")) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = numColor; } foreach (Match m in Regex.Matches(text, @"\b([A-Za-z_][A-Za-z0-9_]*)\s*(?=\()")) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = callColor; } foreach (Match m in Regex.Matches(text, @"^\s*#[^\n]*", RegexOptions.Multiline)) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = dirColor; } rtb.Select(0, 0);
rtb.SelectionColor = Color.FromArgb(228, 234, 244);
}
private static FileBundle SafeInspect(string filePath)
{
var info = new FileInfo(filePath);
string ext = info.Extension.ToLowerInvariant();
var files = new List<VirtualFile>();
if (ext != ".exe" && ext != ".dll" && ext != ".pyd")
{
if (info.Length > 4 * 1024 * 1024)
{
string meta = "BC.Corp | File: " + info.Name + "\nSize: " + info.Length.ToString("N0") + " bytes";
files.Add(new VirtualFile("Info", info.Name + ".info.txt", "Info", meta));
return new FileBundle(info.Name, "", files);
}
            if (ext == ".pyc")
            {
                string[] pyAscii = ExtractAsciiStrings(filePath, 4);
                string[] pyUtf16 = ExtractUtf16Strings(filePath, 4);
                string pyBody = "# Python compiled bytecode (.pyc) — extracted identifiers and strings\n" + string.Join("\n", pyAscii.Concat(pyUtf16).Distinct());
                files.Add(new VirtualFile("Python_Bytecode", info.Name + ".py", "Python", pyBody));
                return new FileBundle(info.Name + " (Python .pyc)", "", files) { SourcePath = filePath };
            }
            string tag = ext switch
{
".cs" => "C#",
".cpp" or ".c" or ".h" or ".hpp" => "C++",
".py" or ".pyw" or ".pyi" => "Python",
_ => "Info"
};
string text = SafeReadText(filePath);
files.Add(new VirtualFile("Files", info.Name, tag, text));
return new FileBundle(info.Name, "", files);
}
string outDir = Path.Combine(
info.DirectoryName ?? AppContext.BaseDirectory,
SanitizeName(Path.GetFileNameWithoutExtension(info.Name)) + "_dump"
);
try { Directory.CreateDirectory(outDir); } catch { }
bool hasMetadata = false;
var peInfo = new StringBuilder();
try
{
using FileStream fs = File.OpenRead(filePath);
using var pe = new PEReader(fs);
peInfo.AppendLine("// BC.Corp PE Report");
peInfo.AppendLine("// File: " + info.Name + " (" + info.Length.ToString("N0") + " bytes)");
peInfo.AppendLine("// Machine: " + pe.PEHeaders.CoffHeader.Machine);
peInfo.AppendLine("// Subsystem: " + pe.PEHeaders.PEHeader?.Subsystem);
foreach (SectionHeader sec in pe.PEHeaders.SectionHeaders)
{
peInfo.AppendLine("// Section " + sec.Name.PadRight(8) + " size: " + sec.VirtualSize.ToString("N0"));
}
hasMetadata = pe.HasMetadata;
}
catch (Exception ex)
{
peInfo.AppendLine("// PE warning: " + ex.Message);
}
WriteSafe(Path.Combine(outDir, "PE_Info.txt"), peInfo.ToString());
files.Add(new VirtualFile("Info", "PE_Info.txt", "Info", peInfo.ToString()));
if (hasMetadata)
{
try
{
var settings = new DecompilerSettings { ThrowOnAssemblyResolveErrors = false };
var decompiler = new CSharpDecompiler(filePath, settings);
var types = decompiler.TypeSystem.MainModule.TopLevelTypeDefinitions
.Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal))
.Take(120)
.ToList();
foreach (ITypeDefinition type in types)
{
string ns = string.IsNullOrWhiteSpace(type.Namespace) ? "Global" : type.Namespace.Replace((char)46, (char)47);
string safeName = SanitizeName(type.Name);
string csCode;
try
{
csCode = decompiler.DecompileTypeAsString(type.FullTypeName);
}
catch (Exception ex)
{
csCode = "// Partial type output " + type.FullName + ": " + ex.Message;
}
SaveNested(outDir, "CSharp/" + ns, safeName + ".cs", csCode);
files.Add(new VirtualFile("CSharp/" + ns, safeName + ".cs", "C#", csCode));
string cppHeader = BuildCppHeader(type);
SaveNested(outDir, "Cpp_Headers/" + ns, safeName + ".hpp", cppHeader);
files.Add(new VirtualFile("Cpp_Headers/" + ns, safeName + ".hpp", "C++", cppHeader));
string pyStub = BuildPythonStub(type);
SaveNested(outDir, "Python_Stubs/" + ns, safeName + ".py", pyStub);
files.Add(new VirtualFile("Python_Stubs/" + ns, safeName + ".py", "Python", pyStub));
}
return new FileBundle(info.Name + " (.NET)", outDir, files) { SourcePath = filePath };
}
catch (Exception ex)
{
files.Add(new VirtualFile("Info", "Fallback_Note.txt", "Info", "// Fallback: " + ex.Message));
}
}
string[] ascii = ExtractAsciiStrings(filePath, 6);
string[] utf16 = ExtractUtf16Strings(filePath, 6);
string asciiText = string.Join("\n", ascii);
string utf16Text = string.Join("\n", utf16);
WriteSafe(Path.Combine(outDir, "ASCII_Strings.txt"), asciiText);
WriteSafe(Path.Combine(outDir, "UTF16_Strings.txt"), utf16Text);
files.Add(new VirtualFile("Info", "ASCII_Strings.txt", "Info", asciiText));
files.Add(new VirtualFile("Info", "UTF16_Strings.txt", "Info", utf16Text));
return new FileBundle(info.Name + " (Native)", outDir, files) { SourcePath = filePath };
}
private static string BuildCppHeader(ITypeDefinition type)
{
var sb = new StringBuilder();
sb.AppendLine("#pragma once");
sb.AppendLine("// BC.Corp C++ header projection");
sb.AppendLine("struct " + SanitizeName(type.Name) + " {");
foreach (IField f in type.Fields)
{
sb.AppendLine("    // field: " + f.ReturnType.Name + " " + f.Name + ";");
}
foreach (IMethod m in type.Methods)
{
if (m.IsAccessor) continue;
string args = string.Join(", ", m.Parameters.Select(p => p.Type.Name + " " + p.Name));
sb.AppendLine("    " + m.ReturnType.Name + " " + m.Name + "(" + args + ");");
}
sb.AppendLine("};");
return sb.ToString();
}
private static string BuildPythonStub(ITypeDefinition type)
{
var sb = new StringBuilder();
sb.AppendLine("# BC.Corp Python stub projection");
sb.AppendLine("class " + SanitizeName(type.Name) + ":");
bool any = false;
foreach (IMethod m in type.Methods)
{
if (m.IsAccessor) continue;
any = true;
string args = string.Join(", ", m.Parameters.Select(p => p.Name));
string fullArgs = args.Length == 0 ? "self" : "self, " + args;
sb.AppendLine("    def " + m.Name + "(" + fullArgs + "):  # -> " + m.ReturnType.Name);
sb.AppendLine("        pass");
}
if (!any) sb.AppendLine("    pass");
return sb.ToString();
}
private static void SaveNested(string root, string relDir, string fileName, string content)
{
try
{
string dir = Path.Combine(root, relDir.Replace((char)47, Path.DirectorySeparatorChar));
Directory.CreateDirectory(dir);
File.WriteAllText(Path.Combine(dir, fileName), content, Encoding.UTF8);
}
catch { }
}
private static void WriteSafe(string path, string content)
{
try { File.WriteAllText(path, content, Encoding.UTF8); } catch { }
}
private static string SafeReadText(string path)
{
try { return File.ReadAllText(path, Encoding.UTF8); }
catch (Exception ex) { return "// Read error: " + ex.Message; }
}
private static string SanitizeName(string name)
{
char repl = (char)95;
foreach (char bad in Path.GetInvalidFileNameChars())
{
name = name.Replace(bad, repl);
}
return name.Replace((char)96, repl);
}
private static string[] ExtractAsciiStrings(string filePath, int minLength)
{
byte[] data = File.ReadAllBytes(filePath);
var sb = new StringBuilder();
var lines = new List<string>();
for (int i = 0; i < data.Length; i++)
{
byte b = data[i];
if (b >= 32 && b <= 126) sb.Append((char)b);
else
{
if (sb.Length >= minLength) lines.Add(sb.ToString());
sb.Clear();
}
}
if (sb.Length >= minLength) lines.Add(sb.ToString());
return lines.ToArray();
}
private static string[] ExtractUtf16Strings(string filePath, int minLength)
{
byte[] data = File.ReadAllBytes(filePath);
var sb = new StringBuilder();
var lines = new List<string>();
for (int i = 0; i + 1 < data.Length; i += 2)
{
char ch = BitConverter.ToChar(data, i);
bool printable = (ch >= 32 && ch <= 126) || (ch >= 0x0410 && ch <= 0x044F) || ch == 'Ё' || ch == 'ё';
if (printable) sb.Append(ch);
else
{
if (sb.Length >= minLength) lines.Add(sb.ToString());
sb.Clear();
}
}
if (sb.Length >= minLength) lines.Add(sb.ToString());
return lines.ToArray();
}
}
internal sealed class VirtualFile
{
public string Folder { get; }
public string Name { get; }
public string LanguageTag { get; }
public string Content { get; }
public int LineCount { get; }
public VirtualFile(string folder, string name, string languageTag, string content)
{
Folder = folder;
Name = name;
LanguageTag = languageTag;
Content = content;
LineCount = string.IsNullOrEmpty(content) ? 0 : content.Split((char)10).Length;
}
}
internal sealed class FileBundle
{
public string RootTitle { get; }
public string DumpDir { get; }
    public string SourcePath { get; set; } = "";
public List<VirtualFile> Files { get; }
public FileBundle(string rootTitle, string dumpDir, List<VirtualFile> files)
{
RootTitle = rootTitle;
DumpDir = dumpDir;
Files = files;
}
}
internal sealed class BorderlessTabHook : NativeWindow
{
    private struct RECT { public int Left, Top, Right, Bottom; }
    public BorderlessTabHook(TabControl tc)
    {
        if (tc.IsHandleCreated) AssignHandle(tc.Handle);
        tc.HandleCreated += (_, _) => AssignHandle(tc.Handle);
        tc.HandleDestroyed += (_, _) => ReleaseHandle();
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x1328 && m.LParam != IntPtr.Zero)
        {
            var r = Marshal.PtrToStructure<RECT>(m.LParam);
            r.Left -= 1;
            r.Top += 2;
            r.Right += 1;
            r.Bottom += 1;
            Marshal.StructureToPtr(r, m.LParam, true);
            m.Result = (IntPtr)1;
            return;
        }
        base.WndProc(ref m);
    }
}