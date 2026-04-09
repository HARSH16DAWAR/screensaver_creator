using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

public class ScreensaverCreator : Form
{
    // ── controls ──────────────────────────────────────────────────────────────
    private TextBox     txtImagePath, txtOutputDir, txtFilename;
    private Button      btnBrowseImage, btnBrowseOutput, btnBuild, btnOpenFolder;
    private PictureBox  picPreview;
    private Label       lblPreviewHint;
    private RichTextBox rtbLog;
    private ProgressBar progressBar;

    // ── state ─────────────────────────────────────────────────────────────────
    private string _baseDir;

    public ScreensaverCreator()
    {
        _baseDir = AppDomain.CurrentDomain.BaseDirectory;
        BuildUI();
        Log("Ready. Select an image and output location, then click Build Screensaver.",
            Color.FromArgb(160, 180, 160));
    }

    // ── UI construction ───────────────────────────────────────────────────────
    private void BuildUI()
    {
        Text            = "Screensaver Creator";
        Size            = new Size(680, 740);
        MinimumSize     = new Size(680, 740);
        StartPosition   = FormStartPosition.CenterScreen;
        BackColor       = Color.FromArgb(245, 245, 248);
        Font            = new Font("Segoe UI", 9f);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox     = false;

        // ── Header ────────────────────────────────────────────────────────────
        var lblTitle = new Label {
            Text      = "Screensaver Creator",
            Font      = new Font("Segoe UI", 16f, FontStyle.Bold),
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
            Size      = new Size(616, 1),
            BackColor = Color.FromArgb(210, 210, 220)
        };

        // ── Step 1 — Image ────────────────────────────────────────────────────
        var card1 = MakeCard(new Point(24, 92), new Size(616, 210));

        card1.Controls.Add(MakeStepLabel("Step 1  \u2014  Select Image", new Point(16, 14)));
        card1.Controls.Add(MakeFieldLabel("Image file  (JPEG, PNG, BMP, TIFF, GIF)", new Point(16, 44)));

        txtImagePath = new TextBox {
            Location  = new Point(16, 62),
            Size      = new Size(466, 23),
            ReadOnly  = true,
            BackColor = Color.White,
            Text      = ""
        };
        card1.Controls.Add(txtImagePath);

        btnBrowseImage = MakeButton("Browse...", new Point(492, 61), new Size(100, 25));
        btnBrowseImage.Click += BrowseImage_Click;
        card1.Controls.Add(btnBrowseImage);

        picPreview = new PictureBox {
            Location    = new Point(16, 100),
            Size        = new Size(580, 90),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode    = PictureBoxSizeMode.Zoom,
            BackColor   = Color.FromArgb(220, 220, 228)
        };
        card1.Controls.Add(picPreview);

        lblPreviewHint = new Label {
            Text      = "Image preview will appear here",
            ForeColor = Color.FromArgb(160, 160, 170),
            Font      = new Font("Segoe UI", 8.5f),
            Location  = new Point(200, 140),
            AutoSize  = true
        };
        card1.Controls.Add(lblPreviewHint);

        // ── Step 2 — Output ───────────────────────────────────────────────────
        var card2 = MakeCard(new Point(24, 320), new Size(616, 120));

        card2.Controls.Add(MakeStepLabel("Step 2  \u2014  Output Location", new Point(16, 14)));
        card2.Controls.Add(MakeFieldLabel("Output folder", new Point(16, 44)));

        txtOutputDir = new TextBox {
            Location  = new Point(16, 62),
            Size      = new Size(350, 23),
            ReadOnly  = true,
            BackColor = Color.White
        };
        card2.Controls.Add(txtOutputDir);

        btnBrowseOutput = MakeButton("Browse...", new Point(376, 61), new Size(100, 25));
        btnBrowseOutput.Click += BrowseOutput_Click;
        card2.Controls.Add(btnBrowseOutput);

        card2.Controls.Add(MakeFieldLabel("Filename", new Point(486, 44)));

        txtFilename = new TextBox {
            Location  = new Point(486, 62),
            Size      = new Size(110, 23),
            Text      = "screensaver.scr",
            BackColor = Color.White
        };
        card2.Controls.Add(txtFilename);

        // ── Build card ────────────────────────────────────────────────────────
        var card3 = MakeCard(new Point(24, 458), new Size(616, 232));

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
        card3.Controls.Add(btnBuild);

        btnOpenFolder = new Button {
            Text      = "Open Output Folder",
            Location  = new Point(188, 14),
            Size      = new Size(152, 36),
            BackColor = Color.FromArgb(240, 240, 244),
            ForeColor = Color.FromArgb(50, 100, 200),
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 9f),
            Cursor    = Cursors.Hand,
            Visible   = false
        };
        btnOpenFolder.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 200);
        btnOpenFolder.Click += OpenFolder_Click;
        card3.Controls.Add(btnOpenFolder);

        progressBar = new ProgressBar {
            Location = new Point(16, 60),
            Size     = new Size(580, 6),
            Style    = ProgressBarStyle.Marquee,
            Visible  = false
        };
        card3.Controls.Add(progressBar);

        rtbLog = new RichTextBox {
            Location    = new Point(16, 76),
            Size        = new Size(580, 140),
            BackColor   = Color.FromArgb(28, 28, 36),
            ForeColor   = Color.FromArgb(180, 210, 180),
            Font        = new Font("Consolas", 8.5f),
            ReadOnly    = true,
            BorderStyle = BorderStyle.None,
            ScrollBars  = RichTextBoxScrollBars.Vertical
        };
        card3.Controls.Add(rtbLog);

        Controls.AddRange(new Control[] { lblTitle, lblSub, divider, card1, card2, card3 });
    }

    // ── factory helpers ───────────────────────────────────────────────────────
    private Panel MakeCard(Point loc, Size sz)
    {
        var p = new Panel {
            Location  = loc,
            Size      = sz,
            BackColor = Color.White
        };
        p.Paint += CardPaint;
        Controls.Add(p);
        return p;
    }

    private void CardPaint(object sender, PaintEventArgs e)
    {
        var p = (Panel)sender;
        ControlPaint.DrawBorder(e.Graphics, p.ClientRectangle,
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
        var dlg = new OpenFileDialog {
            Title  = "Select an image",
            Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.tif;*.gif|All files|*.*"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        txtImagePath.Text = dlg.FileName;

        try {
            picPreview.Image = Image.FromFile(dlg.FileName);
            lblPreviewHint.Visible = false;
        } catch {
            picPreview.Image = null;
            lblPreviewHint.Visible = true;
        }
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

    private void OpenFolder_Click(object sender, EventArgs e)
    {
        Process.Start("explorer.exe", txtOutputDir.Text);
    }

    private async void BuildBtn_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtImagePath.Text) || !File.Exists(txtImagePath.Text)) {
            Error("Please select a valid image file.");
            return;
        }
        if (string.IsNullOrWhiteSpace(txtOutputDir.Text) || !Directory.Exists(txtOutputDir.Text)) {
            Error("Please select a valid output folder.");
            return;
        }

        string filename = txtFilename.Text.Trim();
        if (string.IsNullOrWhiteSpace(filename)) { Error("Please enter a filename."); return; }
        if (!filename.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) filename += ".scr";

        string srcCpp = Path.Combine(_baseDir, "screensaver.cpp");
        string srcH   = Path.Combine(_baseDir, "resource.h");
        if (!File.Exists(srcCpp) || !File.Exists(srcH)) {
            Error("screensaver.cpp / resource.h not found next to this application.");
            return;
        }

        SetBuilding(true);
        rtbLog.Clear();
        btnOpenFolder.Visible = false;

        string imagePath  = txtImagePath.Text;
        string outputPath = Path.Combine(txtOutputDir.Text, filename);

        bool success = await Task.Run(delegate { return RunBuild(imagePath, outputPath, srcCpp); });

        SetBuilding(false);
        if (success) {
            Log("\nDone!  " + outputPath, Color.FromArgb(100, 220, 100));
            btnOpenFolder.Visible = true;
        }
    }

    // ── build logic (background thread) ──────────────────────────────────────
    private bool RunBuild(string imagePath, string outputPath, string srcCpp)
    {
        string tmpImage = Path.Combine(_baseDir, "_embedded_image.tmp");
        string tmpRc    = Path.Combine(_baseDir, "_resource.rc");
        string tmpObj   = Path.Combine(_baseDir, "_resource.o");

        try {
            Log("[1/4] Copying image...");
            File.Copy(imagePath, tmpImage, true);

            Log("[2/4] Generating resource script...");
            File.WriteAllText(tmpRc,
                "#include \"resource.h\"\r\nIDR_IMAGE RCDATA \"_embedded_image.tmp\"\r\n");

            Log("[3/4] Compiling resource...");
            if (!Exec("windres", "\"" + tmpRc + "\" -o \"" + tmpObj + "\"", _baseDir))
                return false;

            Log("[4/4] Compiling screensaver...");
            string args =
                "-O2 -std=c++14 \"" + srcCpp + "\" \"" + tmpObj + "\" -o \"" + outputPath + "\" " +
                "-lgdiplus -lgdi32 -lole32 -luuid -lshell32 " +
                "-mwindows -static -static-libgcc -static-libstdc++";
            if (!Exec("g++", args, _baseDir))
                return false;

            return true;
        } catch (Exception ex) {
            Error("Exception: " + ex.Message);
            return false;
        } finally {
            TryDelete(tmpImage);
            TryDelete(tmpRc);
            TryDelete(tmpObj);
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
            if (!string.IsNullOrWhiteSpace(stderr)) {
                LogRaw(stderr.TrimEnd(),
                    p.ExitCode != 0
                        ? Color.FromArgb(255, 100, 100)
                        : Color.FromArgb(200, 180, 100));
            }

            if (p.ExitCode != 0) {
                Error(tool + " exited with code " + p.ExitCode);
                return false;
            }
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
        if (rtbLog.InvokeRequired) {
            rtbLog.Invoke(new Action(delegate { LogRaw(msg, color); }));
            return;
        }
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
        txtFilename.Enabled     = !building;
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
