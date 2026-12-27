using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;

public class ScreensaverCreator : Form
{
    // ── mode ──────────────────────────────────────────────────────────────────
    private enum Mode { SingleImage, AnimatedGif, Slideshow }
    private Mode _mode = Mode.SingleImage;

    // ── controls ──────────────────────────────────────────────────────────────
    // header
    private Panel       panelStep1, panelStep2, panelBuild;

    // mode selector
    private RadioButton rbSingle, rbGif, rbSlideshow;

    // single / GIF
    private TextBox     txtImagePath;
    private Button      btnBrowseImage;
    private PictureBox  picPreview;
    private Label       lblPreviewHint;

    // slideshow
    private ListBox     lstSlides;
    private Button      btnAddSlides, btnRemoveSlide, btnMoveUp, btnMoveDown;
    private NumericUpDown nudDuration;
    private Label       lblDurationUnit;

    // output
    private TextBox     txtOutputDir, txtFilename;
    private Button      btnBrowseOutput;

    // build
    private Button      btnBuild, btnOpenFolder;
    private ProgressBar progressBar;
    private RichTextBox rtbLog;

    // ── state ─────────────────────────────────────────────────────────────────
    private string _baseDir;

    public ScreensaverCreator()
    {
        _baseDir = AppDomain.CurrentDomain.BaseDirectory;
        BuildUI();
        ApplyMode();
        Log("Ready. Choose a mode, select your image(s), pick an output folder, then click Build.",
            Color.FromArgb(160, 180, 160));
    }

    // ── UI construction ───────────────────────────────────────────────────────
    private void BuildUI()
    {
        Text            = "Screensaver Creator";
        Size            = new Size(700, 800);
        MinimumSize     = new Size(700, 800);
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = Color.FromArgb(245, 245, 248);
        Font            = new Font("Segoe UI", 9f);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox     = false;

        // ── Header ────────────────────────────────────────────────────────────
        var lblTitle = new Label {
            Text     = "Screensaver Creator",
            Font     = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 30, 60),
            Location  = new Point(24, 20),
            AutoSize  = true
        };
        var lblSub = new Label {
            Text      = "Embed an image into a portable Windows screensaver (.scr)",
            Font      = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(100, 100, 120),
            Location  = new Point(26, 52),
            AutoSize  = true
        };
        var divider = new Panel {
            Location  = new Point(24, 76),
            Size      = new Size(636, 1),
            BackColor = Color.FromArgb(210, 210, 220)
        };

        // ── Step 1 card ───────────────────────────────────────────────────────
        panelStep1 = MakeCard(new Point(24, 90), new Size(636, 300));
        panelStep1.Controls.Add(MakeStepLabel("Step 1  —  Select Image", new Point(16, 14)));

        // mode radio buttons
        rbSingle    = MakeRadio("Single Image",   new Point(16, 44));
        rbGif       = MakeRadio("Animated GIF",   new Point(146, 44));
        rbSlideshow = MakeRadio("Slideshow",       new Point(276, 44));
        rbSingle.Checked = true;
        rbSingle.CheckedChanged    += (s, e) => { if (rbSingle.Checked)    { _mode = Mode.SingleImage; ApplyMode(); } };
        rbGif.CheckedChanged       += (s, e) => { if (rbGif.Checked)       { _mode = Mode.AnimatedGif; ApplyMode(); } };
        rbSlideshow.CheckedChanged += (s, e) => { if (rbSlideshow.Checked) { _mode = Mode.Slideshow;   ApplyMode(); } };
        panelStep1.Controls.AddRange(new Control[] { rbSingle, rbGif, rbSlideshow });

        // ── Single / GIF section ──────────────────────────────────────────────
        panelStep1.Controls.Add(MakeFieldLabel("Image file", new Point(16, 72)));

        txtImagePath = new TextBox {
            Location  = new Point(16, 90),
            Size      = new Size(500, 23),
            ReadOnly  = true,
            BackColor = Color.White
        };
        panelStep1.Controls.Add(txtImagePath);

        btnBrowseImage = MakeButton("Browse...", new Point(526, 89), new Size(90, 25));
        btnBrowseImage.Click += BrowseImage_Click;
        panelStep1.Controls.Add(btnBrowseImage);

        picPreview = new PictureBox {
            Location    = new Point(16, 124),
            Size        = new Size(600, 158),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode    = PictureBoxSizeMode.Zoom,
            BackColor   = Color.FromArgb(220, 220, 228)
        };
        panelStep1.Controls.Add(picPreview);

        lblPreviewHint = new Label {
            Text      = "Image preview will appear here",
            ForeColor = Color.FromArgb(160, 160, 170),
            Font      = new Font("Segoe UI", 8.5f),
            Location  = new Point(210, 196),
            AutoSize  = true
        };
        panelStep1.Controls.Add(lblPreviewHint);

        // ── Slideshow section ─────────────────────────────────────────────────
        panelStep1.Controls.Add(MakeFieldLabel("Images  (drag to reorder with ↑↓)", new Point(16, 72)));

        lstSlides = new ListBox {
            Location      = new Point(16, 90),
            Size          = new Size(500, 158),
            BackColor     = Color.White,
            IntegralHeight = false,
            ScrollAlwaysVisible = false
        };
        panelStep1.Controls.Add(lstSlides);

        btnAddSlides = MakeButton("Add Images", new Point(526, 90), new Size(96, 26));
        btnAddSlides.Click += AddSlides_Click;
        panelStep1.Controls.Add(btnAddSlides);

        btnRemoveSlide = MakeButton("Remove", new Point(526, 122), new Size(96, 26));
        btnRemoveSlide.Click += (s, e) => {
            if (lstSlides.SelectedIndex >= 0) lstSlides.Items.RemoveAt(lstSlides.SelectedIndex);
        };
        panelStep1.Controls.Add(btnRemoveSlide);

        btnMoveUp = MakeButton("↑  Up", new Point(526, 162), new Size(96, 26));
        btnMoveUp.Click += (s, e) => MoveSlide(-1);
        panelStep1.Controls.Add(btnMoveUp);

        btnMoveDown = MakeButton("↓  Down", new Point(526, 194), new Size(96, 26));
        btnMoveDown.Click += (s, e) => MoveSlide(1);
        panelStep1.Controls.Add(btnMoveDown);

        // duration row
        panelStep1.Controls.Add(MakeFieldLabel("Seconds per slide", new Point(16, 258)));

        nudDuration = new NumericUpDown {
            Location  = new Point(16, 274),
            Size      = new Size(64, 23),
            Minimum   = 1,
            Maximum   = 3600,
            Value     = 5,
            BackColor = Color.White
        };
        panelStep1.Controls.Add(nudDuration);

        lblDurationUnit = new Label {
            Text      = "seconds",
            ForeColor = Color.FromArgb(100, 100, 120),
            Location  = new Point(88, 277),
            AutoSize  = true
        };
        panelStep1.Controls.Add(lblDurationUnit);

        // ── Step 2 card ───────────────────────────────────────────────────────
        panelStep2 = MakeCard(new Point(24, 406), new Size(636, 120));
        panelStep2.Controls.Add(MakeStepLabel("Step 2  —  Output Location", new Point(16, 14)));
        panelStep2.Controls.Add(MakeFieldLabel("Output folder", new Point(16, 44)));

        txtOutputDir = new TextBox {
            Location  = new Point(16, 62),
            Size      = new Size(370, 23),
            ReadOnly  = true,
            BackColor = Color.White
        };
        panelStep2.Controls.Add(txtOutputDir);

        btnBrowseOutput = MakeButton("Browse...", new Point(396, 61), new Size(90, 25));
        btnBrowseOutput.Click += BrowseOutput_Click;
        panelStep2.Controls.Add(btnBrowseOutput);

        panelStep2.Controls.Add(MakeFieldLabel("Filename", new Point(500, 44)));

        txtFilename = new TextBox {
            Location  = new Point(500, 62),
            Size      = new Size(116, 23),
            Text      = "screensaver.scr",
            BackColor = Color.White
        };
        panelStep2.Controls.Add(txtFilename);

        // ── Build card ────────────────────────────────────────────────────────
        panelBuild = MakeCard(new Point(24, 542), new Size(636, 216));

        btnBuild = new Button {
            Text      = "Build Screensaver",
            Location  = new Point(16, 14),
            Size      = new Size(160, 36),
            BackColor = Color.FromArgb(50, 100, 200),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor    = Cursors.Hand
        };
        btnBuild.FlatAppearance.BorderSize = 0;
        btnBuild.Click += BuildBtn_Click;
        panelBuild.Controls.Add(btnBuild);

        btnOpenFolder = new Button {
            Text      = "Open Output Folder",
            Location  = new Point(188, 14),
            Size      = new Size(154, 36),
            BackColor = Color.FromArgb(240, 240, 244),
            ForeColor = Color.FromArgb(50, 100, 200),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 9f),
            Cursor    = Cursors.Hand,
            Visible   = false
        };
        btnOpenFolder.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 200);
        btnOpenFolder.Click += (s, e) => Process.Start("explorer.exe", txtOutputDir.Text);
        panelBuild.Controls.Add(btnOpenFolder);

        progressBar = new ProgressBar {
            Location = new Point(16, 60),
            Size     = new Size(600, 6),
            Style    = ProgressBarStyle.Marquee,
            Visible  = false
        };
        panelBuild.Controls.Add(progressBar);

        rtbLog = new RichTextBox {
            Location    = new Point(16, 76),
            Size        = new Size(600, 124),
            BackColor   = Color.FromArgb(28, 28, 36),
            ForeColor   = Color.FromArgb(180, 210, 180),
            Font        = new Font("Consolas", 8.5f),
            ReadOnly    = true,
            BorderStyle = BorderStyle.None,
            ScrollBars  = RichTextBoxScrollBars.Vertical
        };
        panelBuild.Controls.Add(rtbLog);

        Controls.AddRange(new Control[] { lblTitle, lblSub, divider, panelStep1, panelStep2, panelBuild });
    }

    // ── show/hide controls based on selected mode ─────────────────────────────
    private void ApplyMode()
    {
        bool single    = _mode == Mode.SingleImage;
        bool gif       = _mode == Mode.AnimatedGif;
        bool slideshow = _mode == Mode.Slideshow;

        // single / GIF controls
        txtImagePath.Visible   = single || gif;
        btnBrowseImage.Visible = single || gif;
        picPreview.Visible     = single || gif;
        lblPreviewHint.Visible = single || gif;

        // slideshow controls
        lstSlides.Visible      = slideshow;
        btnAddSlides.Visible   = slideshow;
        btnRemoveSlide.Visible = slideshow;
        btnMoveUp.Visible      = slideshow;
        btnMoveDown.Visible    = slideshow;
        nudDuration.Visible    = slideshow;
        lblDurationUnit.Visible = slideshow;

        // field label in Step 1 — swap text
        foreach (Control c in panelStep1.Controls) {
            var lbl = c as Label;
            if (lbl == null) continue;
            if (lbl.Text == "Image file" || lbl.Text.StartsWith("Images")) {
                lbl.Text = slideshow ? "Images  (use ↑↓ to reorder)" : "Image file";
                break;
            }
        }
    }

    // ── slide list helpers ────────────────────────────────────────────────────
    private void MoveSlide(int delta)
    {
        int idx = lstSlides.SelectedIndex;
        int newIdx = idx + delta;
        if (idx < 0 || newIdx < 0 || newIdx >= lstSlides.Items.Count) return;
        object item = lstSlides.Items[idx];
        lstSlides.Items.RemoveAt(idx);
        lstSlides.Items.Insert(newIdx, item);
        lstSlides.SelectedIndex = newIdx;
    }

    // ── factory helpers ───────────────────────────────────────────────────────
    private Panel MakeCard(Point loc, Size sz)
    {
        var p = new Panel { Location = loc, Size = sz, BackColor = Color.White };
        p.Paint += CardPaint;
        Controls.Add(p);
        return p;
    }

    private void CardPaint(object sender, PaintEventArgs e)
    {
        ControlPaint.DrawBorder(e.Graphics, ((Panel)sender).ClientRectangle,
            Color.FromArgb(210, 210, 220), ButtonBorderStyle.Solid);
    }

    private static Label MakeStepLabel(string text, Point loc)
    {
        return new Label {
            Text      = text,
            Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(50, 100, 200),
            Location  = loc,
            AutoSize  = true
        };
    }

    private static Label MakeFieldLabel(string text, Point loc)
    {
        return new Label {
            Text      = text,
            ForeColor = Color.FromArgb(80, 80, 100),
            Font      = new Font("Segoe UI", 8.5f),
            Location  = loc,
            AutoSize  = true
        };
    }

    private static RadioButton MakeRadio(string text, Point loc)
    {
        return new RadioButton {
            Text      = text,
            Location  = loc,
            AutoSize  = true,
            Font      = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(40, 40, 80),
            Cursor    = Cursors.Hand
        };
    }

    private static Button MakeButton(string text, Point loc, Size sz)
    {
        var b = new Button {
            Text      = text,
            Location  = loc,
            Size      = sz,
            BackColor = Color.FromArgb(240, 240, 244),
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 200);
        return b;
    }

    // ── event handlers ────────────────────────────────────────────────────────
    private void BrowseImage_Click(object sender, EventArgs e)
    {
        string filter = _mode == Mode.AnimatedGif
            ? "Animated GIF|*.gif|All files|*.*"
            : "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.tif;*.gif;*.webp|All files|*.*";

        var dlg = new OpenFileDialog { Title = "Select an image", Filter = filter };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        txtImagePath.Text = dlg.FileName;
        try {
            picPreview.Image = IsWebP(dlg.FileName)
                ? Image.FromStream(WebPToPng(dlg.FileName, false))
                : Image.FromFile(dlg.FileName);
            lblPreviewHint.Visible = false;
        } catch (Exception ex) {
            if (IsWebP(dlg.FileName)) Error(ex.Message);
            picPreview.Image = null;
            lblPreviewHint.Visible = true;
        }
    }

    private void AddSlides_Click(object sender, EventArgs e)
    {
        var dlg = new OpenFileDialog {
            Title      = "Select images for slideshow",
            Filter     = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.tif;*.webp|All files|*.*",
            Multiselect = true
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        foreach (string f in dlg.FileNames) lstSlides.Items.Add(f);
    }

    private void BrowseOutput_Click(object sender, EventArgs e)
    {
        var dlg = new FolderBrowserDialog {
            Description         = "Select output folder",
            ShowNewFolderButton = true
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        txtOutputDir.Text = dlg.SelectedPath;
    }

    private async void BuildBtn_Click(object sender, EventArgs e)
    {
        // ── validate ──────────────────────────────────────────────────────────
        List<string> imagePaths = new List<string>();

        if (_mode == Mode.Slideshow) {
            if (lstSlides.Items.Count < 2) { Error("Add at least 2 images for a slideshow."); return; }
            foreach (object item in lstSlides.Items) {
                string path = item.ToString();
                if (!File.Exists(path)) { Error("File not found: " + path); return; }
                imagePaths.Add(path);
            }
        } else {
            if (string.IsNullOrWhiteSpace(txtImagePath.Text) || !File.Exists(txtImagePath.Text)) {
                Error("Please select a valid image file."); return;
            }
            imagePaths.Add(txtImagePath.Text);
        }

        if (string.IsNullOrWhiteSpace(txtOutputDir.Text) || !Directory.Exists(txtOutputDir.Text)) {
            Error("Please select a valid output folder."); return;
        }

        string filename = txtFilename.Text.Trim();
        if (string.IsNullOrWhiteSpace(filename)) { Error("Please enter a filename."); return; }
        if (!filename.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) filename += ".scr";

        string srcCpp = Path.Combine(_baseDir, "screensaver.cpp");
        string srcH   = Path.Combine(_baseDir, "resource.h");
        if (!File.Exists(srcCpp) || !File.Exists(srcH)) {
            Error("screensaver.cpp / resource.h not found next to this application."); return;
        }

        // ── build ─────────────────────────────────────────────────────────────
        SetBuilding(true);
        rtbLog.Clear();
        btnOpenFolder.Visible = false;

        string outputPath  = Path.Combine(txtOutputDir.Text, filename);
        uint   slideDurMs  = _mode == Mode.Slideshow ? (uint)nudDuration.Value * 1000 : 5000;
        List<string> paths = imagePaths;

        bool success = await Task.Run(delegate { return RunBuild(paths, outputPath, srcCpp, slideDurMs); });

        SetBuilding(false);
        if (success) {
            Log("\nDone!  " + outputPath, Color.FromArgb(100, 220, 100));
            btnOpenFolder.Visible = true;
        }
    }

    // ── build logic (background thread) ──────────────────────────────────────
    private bool RunBuild(List<string> imagePaths, string outputPath, string srcCpp, uint slideDurMs)
    {
        var tmpFiles = new List<string>();
        string tmpRc  = Path.Combine(_baseDir, "_resource.rc");
        string tmpObj = Path.Combine(_baseDir, "_resource.o");

        try {
            Log("[1/4] Preparing " + imagePaths.Count + " image(s)...");
            var rcLines = new System.Text.StringBuilder();
            rcLines.AppendLine("#include \"resource.h\"");

            int id = 101;
            foreach (string imgPath in imagePaths) {
                string tmp = Path.Combine(_baseDir, "_img_" + id + ".tmp");
                tmpFiles.Add(tmp);
                if (IsWebP(imgPath)) WebPToPng(imgPath, true).Dispose(); // validate only
                File.Copy(imgPath, tmp, true);
                rcLines.AppendLine(id + " RCDATA \"" + "_img_" + id + ".tmp" + "\"");
                id++;
            }
            File.WriteAllText(tmpRc, rcLines.ToString());

            Log("[2/4] Generating resource script...");

            Log("[3/4] Compiling resource...");
            if (!Exec("windres", "\"" + tmpRc + "\" -o \"" + tmpObj + "\"", _baseDir))
                return false;

            Log("[4/4] Compiling screensaver...");
            // pass slide duration as a compile-time define
            string slideDefine = "-DSLIDE_DURATION_MS=" + slideDurMs + "u";
            string args =
                "-O2 -std=c++14 " + slideDefine + " \"" + srcCpp + "\" \"" + tmpObj + "\" -o \"" + outputPath + "\" " +
                "-lgdiplus -lgdi32 -lole32 -luuid -lshell32 " +
                "-mwindows -s -static -static-libgcc -static-libstdc++";
            if (!Exec("g++", args, _baseDir))
                return false;

            return true;
        } catch (Exception ex) {
            Error("Exception: " + ex.Message);
            return false;
        } finally {
            TryDelete(tmpRc);
            TryDelete(tmpObj);
            foreach (string f in tmpFiles) TryDelete(f);
        }
    }

    // ── WebP support ──────────────────────────────────────────────────────────
    // The original WebP bytes are embedded in the .scr to keep it small. This
    // in-memory conversion is only for the preview and to validate the file.
    private static bool IsWebP(string path)
    {
        return Path.GetExtension(path).Equals(".webp", StringComparison.OrdinalIgnoreCase);
    }

    private MemoryStream WebPToPng(string path, bool warnIfAnimated)
    {
        try {
            System.Windows.Media.Imaging.BitmapDecoder decoder;
            using (var input = File.OpenRead(path))
                decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(input,
                    System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                    System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);

            if (warnIfAnimated && decoder.Frames.Count > 1)
                Log("  Animated WebP: only the first frame is shown. Convert it to GIF to keep the animation.",
                    Color.FromArgb(200, 180, 100));

            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(
                decoder.Frames[0], null, null, null));
            var png = new MemoryStream();
            encoder.Save(png);
            png.Position = 0;
            return png;
        } catch (Exception ex) {
            throw new InvalidOperationException("Could not decode " + Path.GetFileName(path) + ": " + ex.Message +
                " Check that the file is valid and that WebP Image Extensions (Microsoft Store) is installed.", ex);
        }
    }

    private bool Exec(string tool, string args, string workDir)
    {
        var psi = new ProcessStartInfo {
            FileName               = tool,
            Arguments              = args,
            WorkingDirectory       = workDir,
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            CreateNoWindow         = true
        };
        try {
            var p = Process.Start(psi);
            string stdout = p.StandardOutput.ReadToEnd();
            string stderr = p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (!string.IsNullOrWhiteSpace(stdout)) Log(stdout.TrimEnd());
            if (!string.IsNullOrWhiteSpace(stderr))
                LogRaw(stderr.TrimEnd(), p.ExitCode != 0
                    ? Color.FromArgb(255, 100, 100)
                    : Color.FromArgb(200, 180, 100));
            if (p.ExitCode != 0) { Error(tool + " exited with code " + p.ExitCode); return false; }
            return true;
        } catch (Exception ex) {
            Error("Could not run '" + tool + "': " + ex.Message);
            Error("Make sure MinGW-w64 is installed and on your PATH.");
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    // ── logging ───────────────────────────────────────────────────────────────
    private void Log(string msg, Color? color = null)
    {
        LogRaw(msg, color.HasValue ? color.Value : Color.FromArgb(180, 210, 180));
    }

    private void Error(string msg) { LogRaw(msg, Color.FromArgb(255, 100, 100)); }

    private void LogRaw(string msg, Color color)
    {
        if (rtbLog.InvokeRequired) { rtbLog.Invoke(new Action(delegate { LogRaw(msg, color); })); return; }
        rtbLog.SelectionStart  = rtbLog.TextLength;
        rtbLog.SelectionLength = 0;
        rtbLog.SelectionColor  = color;
        rtbLog.AppendText(msg + "\n");
        rtbLog.SelectionColor  = rtbLog.ForeColor;
        rtbLog.ScrollToCaret();
    }

    // ── UI state ──────────────────────────────────────────────────────────────
    private void SetBuilding(bool building)
    {
        if (InvokeRequired) { Invoke(new Action(delegate { SetBuilding(building); })); return; }
        btnBuild.Enabled        = !building;
        btnBrowseImage.Enabled  = !building;
        btnBrowseOutput.Enabled = !building;
        btnAddSlides.Enabled    = !building;
        txtFilename.Enabled     = !building;
        rbSingle.Enabled        = !building;
        rbGif.Enabled           = !building;
        rbSlideshow.Enabled     = !building;
        progressBar.Visible     = building;
    }

    // ── entry point ───────────────────────────────────────────────────────────
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new ScreensaverCreator());
    }
}
