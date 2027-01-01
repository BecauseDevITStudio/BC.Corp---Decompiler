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
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.TypeSystem;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var win = new BcCorpWindow();
        if (args != null && args.Length > 0)
        {
            win.Shown += async (_, _) => await win.OpenFromArgsAsync(args);
        }
        Application.Run(win);
    }
}

internal sealed class BcCorpWindow : Form
{
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    [DllImport("user32.dll")]
    private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

    private static readonly Color BgWindow = Color.FromArgb(26, 27, 30);
    private static readonly Color BgHeader = Color.FromArgb(37, 39, 44);
    private static readonly Color BgSidebar = Color.FromArgb(31, 33, 38);
    private static readonly Color BgEditor = Color.FromArgb(30, 31, 34);
    private static readonly Color Accent = Color.FromArgb(86, 156, 214);
    private static readonly Color Border = Color.FromArgb(56, 60, 68);

    private static readonly string ExeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
    private static readonly string EditsDbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BC.Corp", "BC.Corp_edits.json");
    private readonly Dictionary<string, string> editsDb = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private bool isRu = string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "ru", StringComparison.OrdinalIgnoreCase);
    private bool autoSaveOnExit = true;
    private bool treeExpanded = true;
    private string activeArchivePath = "";
    private readonly Dictionary<VirtualFile, string> fileArchives = new Dictionary<VirtualFile, string>();
    private readonly Dictionary<string, string> tempDirArchives = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Encoding> fileEncodings = new Dictionary<string, Encoding>(StringComparer.OrdinalIgnoreCase);
    private bool isBusy;
    private readonly Font editorFont = new Font("Consolas", 10.5f);
    private string activeTabKey = "";
    private readonly List<string> tempDirs = new List<string>();
    private readonly List<FileBundle> loadedBundles = new List<FileBundle>();
    private readonly Dictionary<string, OpenTabEntry> openTabs = new Dictionary<string, OpenTabEntry>(StringComparer.OrdinalIgnoreCase);
    private int lastSearchIndex;

    private readonly Button openBtn;
    private readonly Button folderBtn;
    private readonly Button saveBtn;
    private readonly Button copyBtn;
    private readonly Button expandBtn;
    private readonly Button clearBtn;
    private readonly Button autoSaveBtn;
    private readonly Button goBtn;
    private readonly Button langBtn;
    private readonly ComboBox viewFilter;
    private readonly TextBox smartBox;
    private readonly TextBox treeFilterBox;
    private readonly Label sideTitle;
    private readonly Label statusLabel;
    private readonly TreeView tree;
    private readonly Panel viewport;
    private readonly FlowLayoutPanel tabStrip;
    private readonly Panel editorHost;
    private readonly ImageList treeIcons = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };

    public BcCorpWindow()
    {
        LoadEditsDb();

        Size = new Size(1380, 850);
        MinimumSize = new Size(960, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgWindow;
        ForeColor = Color.FromArgb(228, 234, 244);
        AllowDrop = true;
        KeyPreview = true;

        Icon appIcon = BuildEmblemIcon();
        Icon = appIcon;
        HandleCreated += (_, _) =>
        {
            SendMessage(Handle, 0x0080, IntPtr.Zero, appIcon.Handle);
            SendMessage(Handle, 0x0080, (IntPtr)1, appIcon.Handle);
        };

        Rectangle prevBounds = Bounds;
        FormWindowState prevState = WindowState;
        bool isFull = false;
        KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.S)
            {
                e.SuppressKeyPress = true;
                SaveCurrentTab();
                return;
            }
            if (e.KeyCode == Keys.F11)
            {
                e.SuppressKeyPress = true;
                if (!isFull)
                {
                    prevState = WindowState;
                    prevBounds = Bounds;
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = FormBorderStyle.None;
                    WindowState = FormWindowState.Maximized;
                    isFull = true;
                }
                else
                {
                    FormBorderStyle = FormBorderStyle.Sizable;
                    WindowState = prevState;
                    if (prevState == FormWindowState.Normal) Bounds = prevBounds;
                    isFull = false;
                }
            }
        };

        var topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(10, 10, 10, 8),
            BackColor = BgHeader,
            WrapContents = false
        };

        var badge = new Label
        {
            Text = "BC.Corp",
            AutoSize = true,
            MinimumSize = new Size(84, 32),
            Padding = new Padding(10, 0, 10, 0),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(24, 52, 92),
            ForeColor = Accent,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Margin = new Padding(0, 1, 6, 0)
        };

        openBtn = MakeButton(106, true);
        openBtn.Click += async (_, _) => await PickFilesAsync();

        folderBtn = MakeButton(72, true);
        folderBtn.Click += async (_, _) => await PickFolderAsync();

        saveBtn = MakeButton(92, false);
        saveBtn.Click += (_, _) => SaveCurrentTab();

        copyBtn = MakeButton(92, false);
        copyBtn.Click += (_, _) =>
        {
            RichTextBox rtb = GetActiveEditor();
            if (rtb != null && rtb.Text.Length > 0)
            {
                Clipboard.SetText(rtb.Text);
                statusLabel.Text = T("  BC.Corp | \u0421\u043A\u043E\u043F\u0438\u0440\u043E\u0432\u0430\u043D\u043E", "  BC.Corp | Copied");
            }
        };

        expandBtn = MakeButton(88, false);
        expandBtn.Click += (_, _) =>
        {
            tree.BeginUpdate();
            if (treeExpanded) { tree.CollapseAll(); treeExpanded = false; }
            else { tree.ExpandAll(); treeExpanded = true; }
            tree.EndUpdate();
            expandBtn.Text = treeExpanded
                ? T("\u0421\u0432\u0435\u0440\u043D\u0443\u0442\u044C", "Collapse")
                : T("\u0420\u0430\u0437\u0432\u0435\u0440\u043D\u0443\u0442\u044C", "Expand");
        };

        clearBtn = MakeButton(82, false);
        clearBtn.Click += (_, _) =>
        {
            loadedBundles.Clear();
            activeArchivePath = "";
            tree.Nodes.Clear();
            foreach (var t in openTabs.Values) { t.Editor.Dispose(); t.Header.Dispose(); }
            fileArchives.Clear();
            tempDirArchives.Clear();
            fileEncodings.Clear();
            openTabs.Clear();
            activeTabKey = "";
            tabStrip.Controls.Clear();
            editorHost.Controls.Clear();
            tabStrip.Visible = false;
            editorHost.Visible = false;
            CleanupTempDirs();
            statusLabel.Text = T("  BC.Corp | \u041E\u0447\u0438\u0449\u0435\u043D\u043E | \u041F\u0440\u0430\u0432\u043E\u043A \u0432 \u0431\u0430\u0437\u0435: ", "  BC.Corp | Cleared | Saved edits: ") + editsDb.Count;
        };

        autoSaveBtn = MakeButton(120, false);
        autoSaveBtn.Click += (_, _) =>
        {
            autoSaveOnExit = !autoSaveOnExit;
            UpdateAutoSaveText();
        };

        viewFilter = new ComboBox
        {
            Width = 128,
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
            Width = 220,
            BackColor = BgSidebar,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            Margin = new Padding(4, 7, 5, 0)
        };
        smartBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await RunSmartInputAsync();
            }
        };

        goBtn = MakeButton(82, false);
        goBtn.Click += async (_, _) => await RunSmartInputAsync();

        langBtn = MakeButton(44, false);
        langBtn.Click += (_, _) =>
        {
            isRu = !isRu;
            ApplyLanguage();
            viewport.Invalidate();
        };

        topBar.Controls.AddRange(new Control[]
        {
            badge, openBtn, folderBtn, saveBtn, copyBtn, expandBtn, clearBtn, autoSaveBtn, viewFilter, smartBox, goBtn, langBtn
        });

        statusLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = BgHeader,
            ForeColor = Color.FromArgb(150, 208, 255),
            Font = new Font("Segoe UI", 9f)
        };

        var split = new SplitContainer
        {
Dock = DockStyle.Fill,
Orientation = Orientation.Vertical,
SplitterDistance = 320,
SplitterWidth = 1,
BackColor = BgEditor
};
var sideTop = new Panel
{
Dock = DockStyle.Top,
Height = 76,
Padding = new Padding(12, 12, 12, 8),
BackColor = BgSidebar
};
sideTitle = new Label
{
Dock = DockStyle.Top,
Height = 24,
ForeColor = Color.FromArgb(142, 158, 184),
Font = new Font("Segoe UI", 8f, FontStyle.Bold)
};
treeFilterBox = new TextBox
{
Dock = DockStyle.Bottom,
BackColor = BgEditor,
ForeColor = Color.White,
BorderStyle = BorderStyle.None,
Font = new Font("Segoe UI", 9.5f)
};
treeFilterBox.TextChanged += (_, _) => RebuildTree();
sideTop.Controls.Add(treeFilterBox);
sideTop.Controls.Add(sideTitle);
treeIcons.Images.Add("cs", MakeBadgeIcon(Color.FromArgb(52, 132, 82), "C#"));
treeIcons.Images.Add("cpp", MakeBadgeIcon(Color.FromArgb(58, 114, 186), "C+"));
treeIcons.Images.Add("py", MakeBadgeIcon(Color.FromArgb(182, 142, 46), "PY"));
        treeIcons.Images.Add("rs", MakeBadgeIcon(Color.FromArgb(196, 108, 62), "RS"));
        treeIcons.Images.Add("go", MakeBadgeIcon(Color.FromArgb(56, 168, 196), "GO"));;
treeIcons.Images.Add("info", MakeBadgeIcon(Color.FromArgb(88, 96, 112), "IN"));
var bcBmp = new Bitmap(16, 16);
using (var bg = Graphics.FromImage(bcBmp)) { DrawMiniEmblem(bg, 8, 8); }
treeIcons.Images.Add("bin", bcBmp);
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
ImageList = treeIcons,
AllowDrop = true
};
tree.HandleCreated += (_, _) => { try { SetWindowTheme(tree.Handle, "DarkMode_Explorer", null); ShowScrollBar(tree.Handle, 3, false); } catch { } };
tree.AfterSelect += (_, e) => { if (e.Node?.Tag is VirtualFile vf) OpenInTab(vf); };
tree.DragEnter += OnDragEnterAny;
tree.DragDrop += OnDragDropAny;
viewport = new Panel { Dock = DockStyle.Fill, BackColor = BgEditor, AllowDrop = true };
viewport.Paint += DrawViewport;
viewport.Resize += (_, _) => viewport.Invalidate();
viewport.DragEnter += OnDragEnterAny;
viewport.DragDrop += OnDragDropAny;
tabStrip = new FlowLayoutPanel
{
Dock = DockStyle.Top,
Height = 34,
BackColor = BgHeader,
WrapContents = false,
AutoScroll = false,
Padding = new Padding(0),
Margin = new Padding(0),
Visible = false
};
editorHost = new Panel
{
Dock = DockStyle.Fill,
BackColor = BgEditor,
Padding = new Padding(14, 10, 12, 10),
Visible = false,
AllowDrop = true
};
editorHost.DragEnter += OnDragEnterAny;
editorHost.DragDrop += OnDragDropAny;
viewport.Controls.Add(editorHost);
viewport.Controls.Add(tabStrip);
split.Panel1.Controls.Add(tree);
split.Panel1.Controls.Add(sideTop);
split.Panel2.Controls.Add(viewport);
DragEnter += OnDragEnterAny;
DragDrop += OnDragDropAny;
Controls.Add(split);
Controls.Add(statusLabel);
Controls.Add(topBar);
Shown += (_, _) => split.SplitterDistance = 320;
FormClosing += (_, _) =>
{
if (autoSaveOnExit) SaveAllOpenTabs();
CleanupTempDirs();
            editorFont.Dispose();
};
ApplyLanguage();
}
public Task OpenFromArgsAsync(string[] args) => LoadPathsAsync(args);
private string T(string ru, string en) => isRu ? ru : en;
private void UpdateAutoSaveText()
{
autoSaveBtn.Text = autoSaveOnExit
? T("\u0410\u0432\u0442\u043E\u0441\u043E\u0445\u0440.: \u0412\u041A\u041B", "AutoSave: ON")
: T("\u0410\u0432\u0442\u043E\u0441\u043E\u0445\u0440.: \u0412\u042B\u041A\u041B", "AutoSave: OFF");
}
private void ApplyLanguage()
{
int prev = viewFilter.SelectedIndex >= 0 ? viewFilter.SelectedIndex : 0;
Text = T("BC.Corp \u2014 \u0418\u043D\u0441\u043F\u0435\u043A\u0442\u043E\u0440 \u0438 \u0434\u0435\u043A\u043E\u043C\u043F\u0438\u043B\u044F\u0442\u043E\u0440", "BC.Corp \u2014 Inspector & Decompiler");
openBtn.Text = T("\u0424\u0430\u0439\u043B\u044B / ZIP", "Files / ZIP");
folderBtn.Text = T("\u041F\u0430\u043F\u043A\u0430", "Folder");
saveBtn.Text = T("\u0421\u043E\u0445\u0440\u0430\u043D\u0438\u0442\u044C", "Save");
copyBtn.Text = T("\u041A\u043E\u043F\u0438\u0440\u043E\u0432\u0430\u0442\u044C", "Copy");
expandBtn.Text = treeExpanded
? T("\u0421\u0432\u0435\u0440\u043D\u0443\u0442\u044C", "Collapse")
: T("\u0420\u0430\u0437\u0432\u0435\u0440\u043D\u0443\u0442\u044C", "Expand");
clearBtn.Text = T("\u041E\u0447\u0438\u0441\u0442\u0438\u0442\u044C", "Clear");
goBtn.Text = T("\u041D\u0430\u0439\u0442\u0438", "Go / Find");
langBtn.Text = isRu ? "RU" : "EN";
UpdateAutoSaveText();
sideTitle.Text = T("BC.CORP \u2022 \u041F\u0420\u041E\u0412\u041E\u0414\u041D\u0418\u041A \u0424\u0410\u0419\u041B\u041E\u0412", "BC.CORP \u2022 FILE EXPLORER");
treeFilterBox.PlaceholderText = T("\u0424\u0438\u043B\u044C\u0442\u0440 \u043F\u043E \u0438\u043C\u0435\u043D\u0438...", "Filter by name...");
smartBox.PlaceholderText = T("\u041F\u0443\u0442\u044C \u0438\u043B\u0438 \u043F\u043E\u0438\u0441\u043A...", "Path or search...");
viewFilter.Items.Clear();
viewFilter.Items.AddRange(new object[]
{
T("\u0412\u0441\u0435 \u0440\u0430\u0437\u0434\u0435\u043B\u044B", "All sections"),
"C#",
"C++",
"Python", "Rust", "Go", "Info"
});
viewFilter.SelectedIndex = prev;
statusLabel.Text = T("  BC.Corp | \u0413\u043E\u0442\u043E\u0432\u043E | \u0421\u043E\u0445\u0440\u0430\u043D\u0451\u043D\u043D\u044B\u0445 \u043F\u0440\u0430\u0432\u043E\u043A: ", "  BC.Corp | Ready | Saved edits: ") + editsDb.Count;
}
private void LoadEditsDb()
{
try
{
if (!File.Exists(EditsDbPath)) return;
string json = File.ReadAllText(EditsDbPath, Encoding.UTF8);
var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
if (parsed == null) return;
editsDb.Clear();
foreach (var kv in parsed)
{
editsDb[kv.Key] = kv.Value;
}
}
catch { }
}
private void FlushEditsDb()
{
Directory.CreateDirectory(Path.GetDirectoryName(EditsDbPath)); string tmp = EditsDbPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
string json = JsonSerializer.Serialize(editsDb, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(tmp, json, Encoding.UTF8);
File.Move(tmp, EditsDbPath, true);
}
private static string MakeEditKey(string folder, string name)
{
string f = (folder ?? "").Replace((char)92, (char)47).Trim((char)47);
string n = (name ?? "").Trim();
return string.IsNullOrEmpty(f) ? n : f + "/" + n;
}
private void SaveAllOpenTabs()
{
foreach (OpenTabEntry entry in openTabs.Values.ToArray())
{
SaveEntry(entry);
}
}
private void SaveCurrentTab()
{
if (!string.IsNullOrEmpty(activeTabKey) && openTabs.TryGetValue(activeTabKey, out OpenTabEntry entry))
{
SaveEntry(entry);
}
}
private void SaveEntry(OpenTabEntry entry)
{
VirtualFile vf = entry.File;
string orig = vf.Content ?? ""; string nl = orig.Contains("\r\n") ? "\r\n" : (orig.Contains("\n") ? "\n" : Environment.NewLine); string content = entry.Editor.Text.Replace("\r\n", "\n").Replace("\n", nl);
string key = MakeEditKey(vf.Folder, vf.Name);
try
{
editsDb[key] = content;
FlushEditsDb();
vf.Content = content;
bool isTempExtract = !string.IsNullOrEmpty(vf.DiskPath) && vf.DiskPath.IndexOf("BC.Corp_work", StringComparison.OrdinalIgnoreCase) >= 0; if (!isTempExtract && !string.IsNullOrEmpty(vf.DiskPath) && File.Exists(vf.DiskPath))
{
string ext = Path.GetExtension(vf.DiskPath).ToLowerInvariant();
if (ext != ".exe" && ext != ".dll" && ext != ".pyd")
{
try { Encoding saveEnc = fileEncodings.TryGetValue(vf.DiskPath, out Encoding origEnc) ? origEnc : new UTF8Encoding(false); File.WriteAllText(vf.DiskPath, content, saveEnc); } catch (Exception fex) { statusLabel.Text = " BC.Corp | Disk save error: " + fex.Message; return; }
}
}
string targetZip = fileArchives.TryGetValue(vf, out string boundZip) ? boundZip : activeArchivePath; if (!string.IsNullOrEmpty(targetZip) && File.Exists(targetZip)
&& string.Equals(Path.GetExtension(targetZip), ".zip", StringComparison.OrdinalIgnoreCase))
{
try
{
using var fs = new FileStream(targetZip, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
using var zip = new ZipArchive(fs, ZipArchiveMode.Update, false, Encoding.UTF8);
                    var matches = zip.Entries.Where(e => string.Equals(e.FullName.Replace((char)92, (char)47), vf.Name, StringComparison.OrdinalIgnoreCase) || key.EndsWith("/" + e.FullName.Replace((char)92, (char)47), StringComparison.OrdinalIgnoreCase)).Take(2).ToList(); var old = zip.GetEntry(key) ?? (matches.Count == 1 ? matches[0] : null);
                    if (old != null)
                    {
                        string targetEntry = old.FullName;
                        old.Delete();
                        var created = zip.CreateEntry(targetEntry, CompressionLevel.Optimal);
                        using Stream es = created.Open();
                        using var sw = new StreamWriter(es, new UTF8Encoding(false));
                        sw.Write(content);
                    }
                    else
                    {
                        statusLabel.Text = " BC.Corp | Saved to edits DB (archive entry path not matched): " + key; return;
                    }
}
catch (Exception zex) { statusLabel.Text = " BC.Corp | ZIP error: " + zex.Message; return; }
}
statusLabel.Text = T("  BC.Corp | \u0421\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u043E: ", "  BC.Corp | Saved: ") + key
+ T(" (\u0432\u0441\u0435\u0433\u043E \u043F\u0440\u0430\u0432\u043E\u043A: ", " (total edits: ") + editsDb.Count + ")";
}
catch (Exception ex)
{
statusLabel.Text = "  BC.Corp | Save error: " + ex.Message;
}
}
private void CleanupTempDirs()
{
foreach (string d in tempDirs.ToArray())
{
try
{
if (Directory.Exists(d)) Directory.Delete(d, true);
}
catch { }
}
tempDirs.Clear();
}
private RichTextBox GetActiveEditor()
{
if (!string.IsNullOrEmpty(activeTabKey) && openTabs.TryGetValue(activeTabKey, out OpenTabEntry entry))
{
return entry.Editor;
}
return null;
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
RichTextBox rtb = GetActiveEditor();
if (rtb == null) return;
int idx = rtb.Text.IndexOf(raw, lastSearchIndex, StringComparison.OrdinalIgnoreCase);
if (idx < 0 && lastSearchIndex > 0) idx = rtb.Text.IndexOf(raw, 0, StringComparison.OrdinalIgnoreCase);
if (idx >= 0)
{
rtb.Focus();
rtb.Select(idx, raw.Length);
rtb.ScrollToCaret();
lastSearchIndex = idx + raw.Length;
}
}
private void OnDragEnterAny(object sender, DragEventArgs e)
{
e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
? DragDropEffects.Copy
: DragDropEffects.None;
}
private async void OnDragDropAny(object sender, DragEventArgs e)
{
if (e.Data?.GetData(DataFormats.FileDrop) is string[] items && items.Length > 0)
{
await LoadPathsAsync(items);
}
}
private async Task PickFilesAsync()
{
using var dlg = new OpenFileDialog
{
Multiselect = true,
Filter = "All files (*.*)|*.*"
};
if (dlg.ShowDialog(this) == DialogResult.OK)
{
await LoadPathsAsync(dlg.FileNames);
}
}
private async Task PickFolderAsync()
{
using var dlg = new FolderBrowserDialog { UseDescriptionForTitle = true };
if (dlg.ShowDialog(this) == DialogResult.OK)
{
await LoadPathsAsync(new string[] { dlg.SelectedPath });
}
}
private static bool IsArchive(string path)
{
string ext = Path.GetExtension(path).ToLowerInvariant();
return ext == ".zip" || ext == ".7z" || ext == ".rar" || ext == ".tar" || ext == ".gz" || ext == ".tgz";
}
private async Task LoadPathsAsync(string[] inputs)
    {
        if (isBusy) return;
        isBusy = true;
try
{
var filesToInspect = new List<string>();
foreach (string item in inputs)
{
if (Directory.Exists(item))
{
                activeArchivePath = "";
statusLabel.Text = T("  BC.Corp | \u0421\u043A\u0430\u043D\u0438\u0440\u0443\u044E \u043F\u0430\u043F\u043A\u0443: ", "  BC.Corp | Scanning folder: ") + Path.GetFileName(item) + "...";
filesToInspect.AddRange(CollectFiles(item));
}
else if (File.Exists(item) && IsArchive(item))
{
activeArchivePath = item;
statusLabel.Text = T("  BC.Corp | \u0420\u0430\u0441\u043F\u0430\u043A\u043E\u0432\u044B\u0432\u0430\u044E: ", "  BC.Corp | Extracting: ") + Path.GetFileName(item) + "...";
string tmp = Path.Combine(Path.GetTempPath(), "BC.Corp_work", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tmp);
tempDirs.Add(tmp);
                    tempDirArchives[Path.GetFullPath(tmp) + Path.DirectorySeparatorChar] = item;
await Task.Run(() => ExtractArchive(item, tmp));
filesToInspect.AddRange(CollectFiles(tmp));
}
else if (File.Exists(item))
{
                activeArchivePath = "";
filesToInspect.Add(item);
}
}
if (filesToInspect.Count == 0)
{
statusLabel.Text = T("  BC.Corp | \u0424\u0430\u0439\u043B\u044B \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u044B", "  BC.Corp | No files found");
return;
}
VirtualFile first = null;
foreach (string path in filesToInspect.Distinct(StringComparer.OrdinalIgnoreCase))
{
statusLabel.Text = T("  BC.Corp | \u0420\u0430\u0437\u0431\u0438\u0440\u0430\u044E: ", "  BC.Corp | Inspecting: ") + Path.GetFileName(path) + "...";
FileBundle bundle = await Task.Run(() => InspectFile(path)); string fullP = Path.GetFullPath(path); string srcArch = tempDirArchives.FirstOrDefault(kv => fullP.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase)).Value; if (!string.IsNullOrEmpty(srcArch)) { foreach (var vfItem in bundle.Files) fileArchives[vfItem] = srcArch; }
loadedBundles.Add(bundle);
first ??= bundle.Files.FirstOrDefault();
}
RebuildTree();
if (first != null) OpenInTab(first);
statusLabel.Text = T("  BC.Corp | \u0413\u043E\u0442\u043E\u0432\u043E | \u041E\u0431\u044A\u0435\u043A\u0442\u043E\u0432: ", "  BC.Corp | Done | Loaded: ")
+ loadedBundles.Count + T(" | \u041F\u0440\u0430\u0432\u043E\u043A: ", " | Edits: ") + editsDb.Count;
}
catch (Exception ex)
{
statusLabel.Text = "  BC.Corp | Error: " + ex.Message;
}
        finally { isBusy = false; }
}
private static void ExtractArchive(string archivePath, string dest)
{
if (string.Equals(Path.GetExtension(archivePath), ".zip", StringComparison.OrdinalIgnoreCase))
{
string rootFull = Path.GetFullPath(dest) + Path.DirectorySeparatorChar; long total = 0; int count = 0; using var za = ZipFile.OpenRead(archivePath); foreach (var en in za.Entries) { if (++count > 2000) throw new IOException("Too many files"); string target = Path.GetFullPath(Path.Combine(dest, en.FullName)); if (!target.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)) throw new IOException("Unsafe path"); if (string.IsNullOrEmpty(en.Name)) { Directory.CreateDirectory(target); continue; } Directory.CreateDirectory(Path.GetDirectoryName(target)); using var src = en.Open(); using var dst = File.Create(target); byte[] buf = new byte[81920]; int r; while ((r = src.Read(buf, 0, buf.Length)) > 0) { total += r; if (total > 268435456) throw new IOException("Archive too large"); dst.Write(buf, 0, r); } }
return;
}
string tarPath = Path.Combine(Environment.SystemDirectory, "tar.exe");
        var psi = new ProcessStartInfo(tarPath)
        {
            CreateNoWindow = true,
            UseShellExecute = false
        };
        var listPsi = new ProcessStartInfo(tarPath) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true }; listPsi.ArgumentList.Add("-tvf"); listPsi.ArgumentList.Add(archivePath); using (var lp = Process.Start(listPsi)) { if (lp != null) { string listing = lp.StandardOutput.ReadToEnd(); if (!lp.WaitForExit(15000)) { try { lp.Kill(true); } catch { } throw new TimeoutException("tar list timeout"); } var lines = listing.Split(new[] { (char)13, (char)10 }, StringSplitOptions.RemoveEmptyEntries); if (lines.Length > 2000) throw new IOException("Too many archive entries"); foreach (var ln in lines) { string norm = ln.Replace((char)92, (char)47); string trimmed = ln.TrimStart(); if (trimmed.StartsWith("l") || trimmed.StartsWith("h") || ln.Contains(" -> ") || ln.Contains(" link to ")) throw new IOException("Archive links are blocked: " + ln); string entryPath = trimmed.Split((char)32, StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? ln; string normPath = entryPath.Replace((char)92, (char)47); if (normPath.StartsWith("/") || normPath.Contains(":") || normPath.Split((char)47).Contains("..")) throw new IOException("Unsafe archive path: " + ln); } } } psi.ArgumentList.Add("-xf");
        psi.ArgumentList.Add(archivePath);
        psi.ArgumentList.Add("-C");
        psi.ArgumentList.Add(dest);
        using var proc = Process.Start(psi);
        if (proc != null)
        {
            if (!proc.WaitForExit(30000))
            {
                try { proc.Kill(true); } catch { }
                throw new TimeoutException("tar.exe timed out after 30s");
            }
            if (proc.ExitCode != 0) throw new IOException("tar.exe exit code " + proc.ExitCode);
        }
}
private static string[] CollectFiles(string root)
{
try
{
return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
.OrderByDescending(f =>
{
string ext = Path.GetExtension(f).ToLowerInvariant();
return (ext == ".dll" || ext == ".exe") ? 2 : 1;
})

.ToArray();
}
catch
{
return Array.Empty<string>();
}
}
    private string ReadTextAutoEncoding(string path) { byte[] bytes = File.ReadAllBytes(path); try { string text = new UTF8Encoding(false, true).GetString(bytes); fileEncodings[path] = new UTF8Encoding(false); return text; } catch (DecoderFallbackException) { Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); var cp1251 = Encoding.GetEncoding(1251); fileEncodings[path] = cp1251; return cp1251.GetString(bytes); } }
    private FileBundle InspectFile(string filePath)
{
var info = new FileInfo(filePath);
string ext = info.Extension.ToLowerInvariant();
var list = new List<VirtualFile>();
if (ext != ".exe" && ext != ".dll" && ext != ".pyd")
{
string tag = ext switch
{
".cs" => "C#",
".cpp" or ".c" or ".h" or ".hpp" => "C++",
".py" or ".pyw" or ".pyi" => "Python", ".rs" => "Rust", ".go" => "Go",
_ => "Info"
};
string body = info.Length > 4 * 1024 * 1024
? "Binary file: " + info.Name + " (" + info.Length.ToString("N0") + " bytes)"
: ReadTextAutoEncoding(filePath);
string pathHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(filePath.ToLowerInvariant()))).Substring(0, 8); string folderTag = "Files/" + pathHash; string key = MakeEditKey(folderTag, info.Name); if (editsDb.TryGetValue(key, out string savedBody)) body = savedBody; list.Add(new VirtualFile(folderTag, info.Name, tag, body) { DiskPath = filePath });
return new FileBundle(info.Name, list);
}
bool hasMeta = false;
var peText = new StringBuilder();
try
{
using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
using var pe = new PEReader(fs);
peText.AppendLine("// File: " + info.Name + " (" + info.Length.ToString("N0") + " bytes)");
peText.AppendLine("// Machine: " + pe.PEHeaders.CoffHeader.Machine);
hasMeta = pe.HasMetadata;
}
catch (Exception ex)
{
peText.AppendLine("// PE: " + ex.Message);
}
list.Add(new VirtualFile("Info", "PE_Info.txt", "Info", peText.ToString()));
if (hasMeta)
{
try
{
var dec = new CSharpDecompiler(filePath, new DecompilerSettings { ThrowOnAssemblyResolveErrors = false });
var types = dec.TypeSystem.MainModule.TopLevelTypeDefinitions
.Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal))

.ToList();
foreach (ITypeDefinition t in types)
{
string ns = string.IsNullOrWhiteSpace(t.Namespace) ? "Global" : t.Namespace.Replace((char)46, (char)47);
string safe = SanitizeName(t.Name) + (t.TypeParameterCount > 0 ? "_" + t.TypeParameterCount : ""); string folder = "CSharp/" + SanitizeName(info.Name) + "/" + ns;
string fileName = safe + ".cs";
string key = MakeEditKey(folder, fileName);
string code = editsDb.TryGetValue(key, out string savedCs)
? savedCs
: dec.DecompileTypeAsString(t.FullTypeName);
list.Add(new VirtualFile(folder, fileName, "C#", code));
}
return new FileBundle(info.Name + " (.NET)", list);
}
catch (Exception dex) { list.Add(new VirtualFile("Info", "Decompile_Error.txt", "Info", dex.ToString())); }
}
        try
        {
            if (info.Length > 134217728) throw new IOException("PE exceeds 128 MB"); byte[] rawBytes = File.ReadAllBytes(filePath);
            using var fs2 = new MemoryStream(rawBytes);
            using var pe2 = new PEReader(fs2);
            var headers = pe2.PEHeaders;

            var report = new StringBuilder();
            report.AppendLine("File: " + info.Name);
            report.AppendLine("Size: " + info.Length.ToString("N0") + " bytes");
            report.AppendLine("Machine: " + headers.CoffHeader.Machine);
            report.AppendLine("Subsystem: " + headers.PEHeader.Subsystem);
            report.AppendLine("ImageBase: 0x" + headers.PEHeader.ImageBase.ToString("X"));
            report.AppendLine("EntryPoint RVA: 0x" + headers.PEHeader.AddressOfEntryPoint.ToString("X"));
            report.AppendLine();
            report.AppendLine("[Sections]");
            foreach (var s in headers.SectionHeaders)
            {
                report.AppendLine($"{s.Name,-10} VirtualAddr=0x{s.VirtualAddress:X8} VirtualSize=0x{s.VirtualSize:X8} RawSize=0x{s.SizeOfRawData:X8}");
            }
            list.Add(new VirtualFile("Info", "PE_Headers.txt", "Info", report.ToString()));

                        var importedDlls = new List<string>();
            var impDir = headers.PEHeader.ImportTableDirectory; var delayDir = headers.PEHeader.DelayImportTableDirectory;
            
            int RvaToOffset(int rva) { foreach (var sec in headers.SectionHeaders) { int rel = rva - sec.VirtualAddress; if (rel >= 0 && rel < sec.SizeOfRawData) { int rawOff = sec.PointerToRawData + rel; if (rawOff >= 0 && rawOff < rawBytes.Length) return rawOff; } } return -1; } string ReadCString(int off) { if (off < 0 || off >= rawBytes.Length) return ""; int limit = Math.Min(rawBytes.Length, off + 260); int end = Array.IndexOf(rawBytes, (byte)0, off, limit - off); if (end < 0) end = limit; string str = Encoding.ASCII.GetString(rawBytes, off, end - off); return str.All(c => c >= 0x21 && c <= 0x7E && c != (char)63) ? str : ""; }
                int descOff = RvaToOffset(impDir.RelativeVirtualAddress);
                int impEnd = (descOff >= 0 && impDir.Size > 0) ? (int)Math.Min((long)rawBytes.Length, (long)descOff + impDir.Size) : rawBytes.Length; while (descOff >= 0 && descOff + 20 <= impEnd)
                {
                    int nameRva = BitConverter.ToInt32(rawBytes, descOff + 12);
                    if (nameRva == 0) break;
                    string dll = ReadCString(RvaToOffset(nameRva));
                    if (!string.IsNullOrWhiteSpace(dll)) importedDlls.Add(dll);
                    descOff += 20;
                }
            if (delayDir.RelativeVirtualAddress > 0) { int dOff = RvaToOffset(delayDir.RelativeVirtualAddress); int dEnd = (dOff >= 0 && delayDir.Size > 0) ? (int)Math.Min((long)rawBytes.Length, (long)dOff + delayDir.Size) : rawBytes.Length; while (dOff >= 0 && dOff + 32 <= dEnd) { int dNameRva = BitConverter.ToInt32(rawBytes, dOff + 4); if (dNameRva == 0) break; string dDll = ReadCString(RvaToOffset(dNameRva)); if (!string.IsNullOrWhiteSpace(dDll)) importedDlls.Add(dDll); dOff += 32; } }
            if (importedDlls.Count > 0)
            {
                list.Add(new VirtualFile("Info", "Referenced_DLLs.txt", "Info", string.Join(Environment.NewLine, importedDlls.Distinct(StringComparer.OrdinalIgnoreCase))));
            }
            string ascii = Encoding.Latin1.GetString(rawBytes);var strings = Regex.Matches(ascii, @"[\x20-\x7E]{6,100}")
                .Select(m => m.Value)
                .Distinct()
                
                .ToList();
            if (strings.Count > 0)
            {
                list.Add(new VirtualFile("Info", "ASCII_Strings.txt", "Info", string.Join(Environment.NewLine, strings)));
            }
            string utf16 = Encoding.Unicode.GetString(rawBytes);
            var uniStrings = Regex.Matches(utf16, @"[\x20-\x7E]{6,120}")
                .Select(m => m.Value)
                .Distinct()
                .Take(2000)
                .ToList();
            if (uniStrings.Count > 0)
            {
                list.Add(new VirtualFile("Info", "UTF16_Strings.txt", "Info", string.Join(Environment.NewLine, uniStrings)));
            }
        }
        catch (Exception ex)
        {
            list.Add(new VirtualFile("Info", "PE_Error.txt", "Info", ex.Message));
        }

        return new FileBundle(info.Name + " (Native PE)", list);
}
private void RebuildTree()
{
tree.BeginUpdate();
tree.Nodes.Clear();
string q = treeFilterBox.Text.Trim();
int fi = viewFilter.SelectedIndex;
foreach (FileBundle b in loadedBundles)
{
var root = new TreeNode(b.Title) { ForeColor = Accent, ImageKey = "bin", SelectedImageKey = "bin" };
var map = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
foreach (VirtualFile vf in b.Files)
{
if (fi == 1 && vf.LanguageTag != "C#") continue;
if (fi == 2 && vf.LanguageTag != "C++") continue;
if (fi == 3 && vf.LanguageTag != "Python") continue;
if (fi == 4 && vf.LanguageTag != "Rust") continue; if (fi == 5 && vf.LanguageTag != "Go") continue; if (fi == 6 && vf.LanguageTag != "Info") continue;
if (q.Length > 0 && vf.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 && b.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
TreeNode cur = root;
if (!string.IsNullOrEmpty(vf.Folder))
{
string acc = "";
foreach (string part in vf.Folder.Split(new char[] { (char)47 }, StringSplitOptions.RemoveEmptyEntries))
{
acc = acc.Length == 0 ? part : acc + "/" + part;
if (!map.TryGetValue(acc, out TreeNode fn))
{
fn = new TreeNode(part) { ForeColor = Color.FromArgb(242, 206, 118) };
cur.Nodes.Add(fn);
map[acc] = fn;
}
cur = fn;
}
}
string ik = vf.LanguageTag == "C#" ? "cs" : vf.LanguageTag == "C++" ? "cpp" : vf.LanguageTag == "Python" ? "py" : vf.LanguageTag == "Rust" ? "rs" : vf.LanguageTag == "Go" ? "go" : "info";
cur.Nodes.Add(new TreeNode(vf.Name) { Tag = vf, ImageKey = ik, SelectedImageKey = ik });
}
if (root.Nodes.Count > 0) tree.Nodes.Add(root);
}
if (tree.Nodes.Count == 1) tree.Nodes[0].Expand();
tree.EndUpdate();
try { ShowScrollBar(tree.Handle, 3, false); } catch { }
}
private void OpenInTab(VirtualFile vf)
{
string key = MakeEditKey(vf.Folder, vf.Name);
if (editsDb.TryGetValue(key, out string saved))
{
vf.Content = saved;
}
if (openTabs.TryGetValue(key, out OpenTabEntry existing))
{
ActivateTab(key);
return;
}
var editor = new RichTextBox
{
Dock = DockStyle.Fill,
ReadOnly = false,
TabStop = true,
WordWrap = false,
ScrollBars = RichTextBoxScrollBars.None,
BackColor = BgEditor,
ForeColor = Color.FromArgb(212, 212, 212),
BorderStyle = BorderStyle.None,
Font = editorFont,
DetectUrls = false,
Tag = vf,
Text = (vf.Content ?? "").Replace("\r\n", "\n")
};
editor.MouseDown += (_, _) => editor.Focus();
editor.MouseWheel += (_, me) =>
{
int step = me.Delta > 0 ? -3 : 3;
SendMessage(editor.Handle, 0x00B6, IntPtr.Zero, (IntPtr)step);
};
editor.HandleCreated += (_, _) =>
{
try { SetWindowTheme(editor.Handle, "DarkMode_Explorer", null); ShowScrollBar(editor.Handle, 3, false); } catch { }
};
if (vf.LanguageTag != "Info")
{
ApplySyntaxColors(editor, vf.LanguageTag); var recolorTimer = new System.Windows.Forms.Timer { Interval = 350 }; recolorTimer.Tick += (_, _) => { recolorTimer.Stop(); int pos = editor.SelectionStart; int len = editor.SelectionLength; ApplySyntaxColors(editor, vf.LanguageTag); editor.Select(pos, len); }; editor.TextChanged += (_, _) => { recolorTimer.Stop(); recolorTimer.Start(); }; editor.Disposed += (_, _) => recolorTimer.Dispose();
}
var header = new Panel
{
Width = 178,
Height = 34,
BackColor = BgEditor,
Margin = new Padding(0, 0, 1, 0),
Cursor = Cursors.Hand,
Tag = key
};
header.Paint += (_, pe) =>
{
    using var tabFont = new Font("Segoe UI", 9f);
bool isAct = (header.Tag as string) == activeTabKey;
pe.Graphics.Clear(isAct ? BgEditor : BgHeader);
if (isAct)
{
using var ab = new SolidBrush(Accent);
pe.Graphics.FillRectangle(ab, 0, 0, header.Width, 3);
}
DrawMiniEmblem(pe.Graphics, 13, header.Height / 2);
string shortTitle = vf.Name.Length > 15 ? vf.Name.Substring(0, 13) + ".." : vf.Name;
TextRenderer.DrawText(
pe.Graphics,
shortTitle,
tabFont,
new Rectangle(24, 2, header.Width - 46, header.Height - 4),
isAct ? Color.White : Color.FromArgb(162, 174, 194),
TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
);
TextRenderer.DrawText(
pe.Graphics,
"x",
tabFont,
new Rectangle(header.Width - 22, 2, 18, header.Height - 4),
Color.FromArgb(170, 180, 198),
TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
);
};
header.MouseDown += (_, e) =>
{
if (e.X >= header.Width - 22)
{
CloseTab(key);
}
else
{
ActivateTab(key);
}
};
openTabs[key] = new OpenTabEntry(key, vf, header, editor);
tabStrip.Controls.Add(header);
ActivateTab(key);
}
private void ActivateTab(string key)
{
if (!openTabs.TryGetValue(key, out OpenTabEntry target)) return;
activeTabKey = key;
tabStrip.Visible = true;
editorHost.Visible = true;
editorHost.Controls.Clear();
editorHost.Controls.Add(target.Editor);
foreach (OpenTabEntry item in openTabs.Values)
{
item.Header.Invalidate();
}
lastSearchIndex = 0;
statusLabel.Text = "  BC.Corp | " + key + " | " + target.Editor.Lines.Length + " lines";
}
private void CloseTab(string key)
{
if (!openTabs.TryGetValue(key, out OpenTabEntry entry)) return;
if (autoSaveOnExit) SaveEntry(entry);
openTabs.Remove(key);
tabStrip.Controls.Remove(entry.Header);
        entry.Editor.Dispose();
        entry.Header.Dispose();
if (openTabs.Count == 0)
{
activeTabKey = "";
editorHost.Controls.Clear();
tabStrip.Visible = false;
editorHost.Visible = false;
viewport.Invalidate();
}
else
{
ActivateTab(openTabs.Keys.First());
}
}
private static void ApplySyntaxColors(RichTextBox rtb, string tag)
{
if (rtb.TextLength > 150000) return; string text = rtb.Text;
rtb.SuspendLayout();
rtb.SelectAll();
rtb.SelectionColor = Color.FromArgb(212, 212, 212);
Color kw = Color.FromArgb(86, 156, 214);
Color tp = Color.FromArgb(78, 201, 176);
Color st = Color.FromArgb(206, 145, 120);
Color cm = Color.FromArgb(106, 153, 85);
string kwRx = tag == "Python" ? @"\b(class|def|return|if|elif|else|for|while|import|from|pass|None|True|False|self)\b" : tag == "Rust" ? @"\b(fn|let|mut|pub|struct|enum|impl|trait|match|use|mod|crate|self|Self|return|if|else|for|while|loop|async|await|Some|None|Ok|Err)\b" : tag == "Go" ? @"\b(package|import|func|var|const|type|struct|interface|return|if|else|for|range|switch|case|go|defer|chan|map|nil|true|false)\b" : @"\b(using|namespace|public|private|internal|protected|static|sealed|class|struct|enum|interface|void|var|new|return|if|else|foreach|for|while|try|catch|async|await|null|true|false)\b";
string tpRx = @"\b(int|uint|long|short|byte|bool|float|double|char|string|object|IntPtr|Guid|Task)\b";
string dq = ((char)34).ToString();
string stRx = dq + "[^" + dq + "\r\n]*" + dq;
string cmRx = tag == "Python" ? @"#[^\r\n]*" : @"//[^\r\n]*";
foreach (Match m in Regex.Matches(text, tpRx)) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = tp; }
foreach (Match m in Regex.Matches(text, kwRx)) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = kw; }
foreach (Match m in Regex.Matches(text, stRx)) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = st; }
foreach (Match m in Regex.Matches(text, cmRx)) { rtb.Select(m.Index, m.Length); rtb.SelectionColor = cm; }
rtb.Select(0, 0);
rtb.ResumeLayout();
}
private void DrawViewport(object sender, PaintEventArgs pe)
{
Graphics g = pe.Graphics;
g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
int w = viewport.Width;
int h = viewport.Height;
g.Clear(Color.FromArgb(20, 22, 27));
using (var gp = new Pen(Color.FromArgb(29, 32, 39), 1f))
{
for (int x = 0; x < w; x += 36) g.DrawLine(gp, x, 0, x, h);
for (int y = 0; y < h; y += 36) g.DrawLine(gp, 0, y, w, y);
}
int cx = w / 2;
int cy = h / 2 - 18;
using (var r1 = new Pen(Color.FromArgb(46, 98, 162), 1.5f)) g.DrawEllipse(r1, cx - 84, cy - 84, 168, 168);
using (var r2 = new Pen(Color.FromArgb(72, 166, 255), 2f)) g.DrawEllipse(r2, cx - 58, cy - 58, 116, 116);
Point[] dm = new Point[] { new Point(cx, cy - 42), new Point(cx + 42, cy), new Point(cx, cy + 42), new Point(cx - 42, cy) };
using (var df = new SolidBrush(Color.FromArgb(28, 56, 96)))
using (var dp = new Pen(Color.FromArgb(92, 184, 255), 2.2f)) { g.FillPolygon(df, dm); g.DrawPolygon(dp, dm); }
using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
using var fLogo = new Font("Consolas", 16f, FontStyle.Bold);
using var fTitle = new Font("Segoe UI", 13.5f, FontStyle.Bold);
using var fSub = new Font("Segoe UI", 9.5f);
using var bWhite = new SolidBrush(Color.FromArgb(236, 244, 255));
using var bTitle = new SolidBrush(Color.FromArgb(204, 220, 240));
using var bSub = new SolidBrush(Color.FromArgb(118, 144, 178));
g.DrawString("BC", fLogo, bWhite, new RectangleF(cx - 40, cy - 18, 80, 36), sf);
g.DrawString(isRu ? "BC.CORP // \u0418\u041D\u0421\u041F\u0415\u041A\u0422\u041E\u0420 \u0414\u0412\u0418\u0416\u041A\u0410" : "BC.CORP // ENGINE INSPECTOR", fTitle, bTitle, new RectangleF(0, cy + 96, w, 32), sf);
g.DrawString(isRu ? "DOTNET  |  \u041D\u0410\u0422\u0418\u0412\u041D\u042B\u0419 PE  |  PYTHON  |  \u0410\u0420\u0425\u0418\u0412\u042B" : "DOTNET  |  NATIVE PE  |  PYTHON  |  ARCHIVES", fSub, bSub, new RectangleF(0, cy + 130, w, 24), sf);
}
private static Button MakeButton(int minWidth, bool primary)
{
var btn = new Button
{
AutoSize = true,
AutoSizeMode = AutoSizeMode.GrowAndShrink,
MinimumSize = new Size(minWidth, 32),
Padding = new Padding(8, 0, 8, 0),
FlatStyle = FlatStyle.Flat,
BackColor = primary ? Color.FromArgb(34, 102, 194) : Color.FromArgb(30, 39, 54),
ForeColor = Color.White,
Font = new Font("Segoe UI", 8.8f, primary ? FontStyle.Bold : FontStyle.Regular),
Cursor = Cursors.Hand,
Margin = new Padding(0, 1, 5, 0)
};
btn.FlatAppearance.BorderColor = primary ? Accent : Border;
btn.FlatAppearance.BorderSize = 1;
return btn;
}
private static void DrawMiniEmblem(Graphics g, int cx, int cy)
{
g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
using (var ring = new Pen(Color.FromArgb(72, 166, 255), 1.2f)) g.DrawEllipse(ring, cx - 6, cy - 6, 12, 12);
Point[] d = new Point[] { new Point(cx, cy - 5), new Point(cx + 5, cy), new Point(cx, cy + 5), new Point(cx - 5, cy) };
using (var fill = new SolidBrush(Color.FromArgb(28, 56, 96)))
using (var pen = new Pen(Color.FromArgb(92, 184, 255), 1.1f)) { g.FillPolygon(fill, d); g.DrawPolygon(pen, d); }
}
private static Bitmap MakeBadgeIcon(Color bg, string label)
{
var bmp = new Bitmap(16, 16);
using Graphics g = Graphics.FromImage(bmp);
using (var br = new SolidBrush(bg)) g.FillRectangle(br, 1, 2, 14, 12);
using var f = new Font("Segoe UI", 6.2f, FontStyle.Bold);
TextRenderer.DrawText(g, label, f, new Rectangle(0, 1, 16, 14), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
return bmp;
}
private static Icon BuildEmblemIcon()
{
using var bmp = new Bitmap(64, 64);
using (Graphics g = Graphics.FromImage(bmp))
{
g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
g.Clear(Color.FromArgb(20, 22, 27));
using (var r1 = new Pen(Color.FromArgb(46, 98, 162), 2f)) g.DrawEllipse(r1, 3, 3, 58, 58);
using (var r2 = new Pen(Color.FromArgb(72, 166, 255), 2.5f)) g.DrawEllipse(r2, 9, 9, 46, 46);
Point[] d = new Point[] { new Point(32, 10), new Point(54, 32), new Point(32, 54), new Point(10, 32) };
using (var fill = new SolidBrush(Color.FromArgb(28, 56, 96)))
using (var pen = new Pen(Color.FromArgb(92, 184, 255), 2.2f)) { g.FillPolygon(fill, d); g.DrawPolygon(pen, d); }
using var f = new Font("Consolas", 13.5f, FontStyle.Bold);
TextRenderer.DrawText(g, "BC", f, new Rectangle(0, 1, 64, 62), Color.FromArgb(236, 244, 255), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
}
return (Icon)Icon.FromHandle(bmp.GetHicon()).Clone();
}
private static string SanitizeName(string name)
{
foreach (char bad in Path.GetInvalidFileNameChars()) name = name.Replace(bad, (char)95);
return name.Replace((char)96, (char)95);
}
}
internal sealed class OpenTabEntry
{
public string Key { get; }
public VirtualFile File { get; }
public Panel Header { get; }
public RichTextBox Editor { get; }
public OpenTabEntry(string key, VirtualFile file, Panel header, RichTextBox editor)
{
Key = key;
File = file;
Header = header;
Editor = editor;
}
}
internal sealed class VirtualFile
{
public string Folder { get; }
public string Name { get; }
public string LanguageTag { get; }
public string Content { get; set; }
public string DiskPath { get; set; } = "";
public VirtualFile(string folder, string name, string languageTag, string content)
{
Folder = folder;
Name = name;
LanguageTag = languageTag;
Content = content;
}
}
internal sealed class FileBundle
{
public string Title { get; }
public List<VirtualFile> Files { get; }
public FileBundle(string title, List<VirtualFile> files)
{
Title = title;
Files = files;
}
}
