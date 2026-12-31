using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace VpnWifiShareInstaller
{
    internal static class Ui
    {
        public static float ScaleFactor = 1f;
        public static int S(int px) { return (int)Math.Round(px * ScaleFactor); }
        public static float F(float px) { return px * ScaleFactor; }
    }

    internal class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Transparent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowOnly;
            Padding = new Padding(Ui.S(16), Ui.S(14), Ui.S(16), Ui.S(14));
            Resize += delegate { Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Clear the whole client area before drawing so stale rounded borders
            // can never accumulate into stacked lines when the card height changes.
            g.Clear(Color.FromArgb(245, 246, 248));
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Rounded(r, Ui.S(8)))
            using (SolidBrush b = new SolidBrush(Color.White))
            using (Pen p = new Pen(Color.FromArgb(229, 231, 235)))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            base.OnPaint(e);
        }

        internal static GraphicsPath Rounded(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class RoundButton : Button
    {
        public bool Primary;
        public RoundButton(bool primary) : base()
        {
            Primary = primary;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            Padding = new Padding(Ui.S(14), Ui.S(7), Ui.S(14), Ui.S(7));
            AutoSize = false;
            Height = Ui.S(34);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Color bg = Primary ? Color.FromArgb(22, 119, 255) : Color.White;
            Color border = Primary ? Color.FromArgb(22, 119, 255) : Color.FromArgb(229, 231, 235);
            Color fg = Primary ? Color.White : Color.FromArgb(31, 41, 55);
            if (!Enabled) { bg = Color.FromArgb(243, 244, 246); border = Color.FromArgb(229, 231, 235); fg = Color.FromArgb(156, 163, 175); }
            else if (ClientRectangle.Contains(PointToClient(MousePosition)))
            {
                if (Primary) bg = Color.FromArgb(64, 150, 255);
                else bg = Color.FromArgb(243, 244, 246);
            }
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CardPanel.Rounded(r, Ui.S(7)))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen p = new Pen(border))
            {
                g.FillPath(b, path);
                if (!Primary) g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal class NoticeLabel : Label
    {
        public NoticeLabel()
        {
            BackColor = Color.FromArgb(240, 245, 255);
            Padding = new Padding(Ui.S(16), Ui.S(12), Ui.S(14), Ui.S(12));
            ForeColor = Color.FromArgb(31, 41, 55);
            Font = new Font("Segoe UI", Ui.F(9.5f));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CardPanel.Rounded(r, Ui.S(7)))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 245, 255)))
            using (Pen p = new Pen(Color.FromArgb(186, 224, 255)))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(Padding.Left, Padding.Top, Width - Padding.Left - Padding.Right, Height - Padding.Vertical),
                ForeColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }

    internal class StatusBadge : Control
    {
        public StatusBadge()
        {
            Size = new Size(Ui.S(54), Ui.S(54));
            BackColor = Color.White;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(245, 246, 248));
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath outer = CardPanel.Rounded(r, r.Width / 2))
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(226, 240, 255)))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(22, 119, 255)))
            using (Pen pen = new Pen(Color.White, Ui.F(2.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.FillPath(halo, outer);
                int inset = Ui.S(5);
                Rectangle inner = new Rectangle(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2);
                using (GraphicsPath circle = CardPanel.Rounded(inner, inner.Width / 2))
                {
                    g.FillPath(fill, circle);
                }
                float sx = Width * 0.30f, sy = Height * 0.52f;
                g.DrawLines(pen, new PointF[] {
                    new PointF(sx, sy),
                    new PointF(Width * 0.44f, Height * 0.65f),
                    new PointF(Width * 0.71f, Height * 0.36f)
                });
            }
            base.OnPaint(e);
        }
    }

    internal sealed class SetupForm : Form
    {
        readonly Options _opts;
        readonly InstalledInfo _installed;
        readonly bool _uninstall;
        readonly int _versionCmp;
        bool _busy, _done, _relocated, _relayouting, _uiReady;
        string _warnings;
        int _page;
        string _installDir;
        bool _machine;

        Label _title, _subtitle, _welcomeHead, _welcomeDesc, _licenseHead, _licenseDesc, _doneNote;
        NoticeLabel _already;
        Label _pathHead, _pathDesc, _progressHead, _progressStatus, _doneHead, _doneDesc, _footer;
        RoundButton _langBtn, _installBtn, _uninstallBtn, _browseBtn, _backBtn, _cancelBtn, _launchBtn, _closeBtn, _doneCloseBtn;
        CheckBox _desktop, _startMenu, _launch, _purge;
        TextBox _pathBox;
        ProgressBar _bar;
        Panel _root, _header, _body, _footerBar, _btnRow, _doneContent, _doneActions, _badgeRow, _doneCard;
        Panel _pageWelcome, _pageOptions, _pageProgress, _pageDone;
        CardPanel _errCard;
        Label _errText;
        PictureBox _logoPic;
        StatusBadge _doneBadge;

        public SetupForm(Options o)
        {
            _opts = o;
            _uninstall = o.Uninstall;
            _installed = Engine.FindInstalled();
            _versionCmp = _installed == null ? 1 : Engine.CompareVersions(BuildInfo.Version, _installed.Version);
            _machine = _installed != null ? _installed.Machine : Engine.MachineScope(o);
            _installDir = _installed != null && !string.IsNullOrEmpty(_installed.Dir)
                ? _installed.Dir : Engine.DefaultDir(_machine);

            using (Graphics g = CreateGraphics()) Ui.ScaleFactor = g.DpiX / 96f;
            Text = "VpnWifiShare Setup";
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(Ui.S(680), Ui.S(650));
            MinimumSize = new Size(Ui.S(520), Ui.S(460));
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Segoe UI", Ui.F(9.5f));
            ForeColor = Color.FromArgb(31, 41, 55);
            ShowInTaskbar = true;
            BuildUi();
            _uiReady = true;
            ApplyTexts();
            ShowPage(0);
            Relayout();
        }

        void BuildUi()
        {
            bool[] savedOpts = Engine.ReadInstalledOptions(_installDir);
            _root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Ui.S(20), Ui.S(16), Ui.S(20), Ui.S(14)), BackColor = Color.FromArgb(245, 246, 248) };
            Controls.Add(_root);

            // Dock order matters: Top/Bottom must be added AFTER Fill so they
            // reserve their space before the Fill panel expands.
            _header = new Panel { Dock = DockStyle.Top, Height = Ui.S(82) };
            _header.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.Clear(Color.White);
                using (SolidBrush line = new SolidBrush(Color.FromArgb(229, 231, 235)))
                    pe.Graphics.FillRectangle(line, 0, _header.Height - 1, _header.Width, 1);
            };
            Image logo = Engine.Logo();
            if (logo != null)
            {
                _logoPic = new PictureBox { Image = logo, Size = new Size(Ui.S(48), Ui.S(48)), Location = new Point(Ui.S(18), Ui.S(17)), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
                _header.Controls.Add(_logoPic);
            }
            _title = new Label { ForeColor = Color.FromArgb(31, 41, 55), BackColor = Color.Transparent, Font = new Font("Segoe UI", Ui.F(16f), FontStyle.Bold), Location = new Point(Ui.S(78), Ui.S(14)), AutoSize = true };
            _subtitle = new Label { ForeColor = Color.FromArgb(107, 114, 128), BackColor = Color.Transparent, Font = new Font("Segoe UI", Ui.F(9.5f)), Location = new Point(Ui.S(78), Ui.S(44)), AutoSize = true };
            _langBtn = new RoundButton(false) { Text = "中文 / EN", Size = new Size(Ui.S(90), Ui.S(30)), Font = new Font("Segoe UI", Ui.F(9f), FontStyle.Bold) };
            _langBtn.Click += delegate { Loc.Lang = Loc.Lang == "zh" ? "en" : "zh"; ApplyTexts(); ShowPage(_page); Relayout(); };
            _header.Controls.AddRange(new Control[] { _title, _subtitle, _langBtn });

            _body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, Ui.S(16), Ui.S(14), Ui.S(8)), AutoScroll = true, BackColor = Color.FromArgb(245, 246, 248) };
            _root.Controls.Add(_body);
            _root.Controls.Add(_header);

            _pageWelcome = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            _pageOptions = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            _pageProgress = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            _pageDone = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            _body.Controls.AddRange(new Control[] { _pageDone, _pageProgress, _pageOptions, _pageWelcome });

            // Page 0: welcome + license
            var wc = new CardPanel { Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Ui.S(12)) };
            _welcomeHead = new Label { Font = new Font("Segoe UI", Ui.F(11.5f), FontStyle.Bold), Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, Ui.S(6)) };
            _welcomeDesc = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.FromArgb(31, 41, 55) };
            wc.Controls.Add(_welcomeDesc);
            wc.Controls.Add(_welcomeHead);
            var lc = new CardPanel { Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Ui.S(12)) };
            _licenseHead = new Label { Font = new Font("Segoe UI", Ui.F(11.5f), FontStyle.Bold), Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, Ui.S(6)) };
            _licenseDesc = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.FromArgb(107, 114, 128), Font = new Font("Segoe UI", Ui.F(9f)) };
            lc.Controls.Add(_licenseDesc);
            lc.Controls.Add(_licenseHead);
            _already = new NoticeLabel { Dock = DockStyle.Top, AutoSize = true, Visible = false, Margin = new Padding(0, 0, 0, Ui.S(12)) };
            _pageWelcome.Controls.AddRange(new Control[] { _already, lc, wc });

            // Page 1: path + options
            var pc = new CardPanel { Dock = DockStyle.Top };
            _pathHead = new Label { Font = new Font("Segoe UI", Ui.F(11.5f), FontStyle.Bold), Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, Ui.S(6)) };
            _pathDesc = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.FromArgb(107, 114, 128), Font = new Font("Segoe UI", Ui.F(9f)), Margin = new Padding(0, 0, 0, Ui.S(10)) };
            var pathRow = new Panel { Dock = DockStyle.Top, Height = Ui.S(36), Margin = new Padding(0, 0, 0, Ui.S(6)) };
            _pathBox = new TextBox { Dock = DockStyle.Fill, Text = _installDir, Font = new Font("Segoe UI", Ui.F(9.5f)) };
            _browseBtn = new RoundButton(false) { Dock = DockStyle.Right, Width = Ui.S(88), Margin = new Padding(Ui.S(8), 0, 0, 0) };
            _browseBtn.Click += Browse_Click;
            pathRow.Controls.AddRange(new Control[] { _pathBox, _browseBtn });

            _desktop = new CheckBox { Dock = DockStyle.Top, AutoSize = true, Height = Ui.S(28), Checked = savedOpts[0], Margin = new Padding(0, Ui.S(8), 0, 0) };
            _startMenu = new CheckBox { Dock = DockStyle.Top, AutoSize = true, Height = Ui.S(28), Checked = savedOpts[1] };
            _launch = new CheckBox { Dock = DockStyle.Top, AutoSize = true, Height = Ui.S(28), Checked = false };
            _purge = new CheckBox { Dock = DockStyle.Top, AutoSize = true, Height = Ui.S(28), Checked = false, Visible = false };
            pc.Controls.AddRange(new Control[] { _purge, _launch, _startMenu, _desktop, pathRow, _pathDesc, _pathHead });
            _pageOptions.Controls.Add(pc);

            // Page 2: progress
            var gcard = new CardPanel { Dock = DockStyle.Top };
            _progressHead = new Label { Font = new Font("Segoe UI", Ui.F(12f), FontStyle.Bold), ForeColor = Color.FromArgb(22, 119, 255), Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, Ui.S(10)) };
            _bar = new ProgressBar { Dock = DockStyle.Top, Height = Ui.S(18), Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30 };
            _progressStatus = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.FromArgb(107, 114, 128), Margin = new Padding(0, Ui.S(10), 0, 0) };
            gcard.Controls.AddRange(new Control[] { _progressStatus, _bar, _progressHead });
            _pageProgress.Controls.Add(gcard);

            // Page 3: done — centered success card, adapts to any window size
            _doneCard = new CardPanel { Dock = DockStyle.Top, AutoSize = false };
            _doneContent = new Panel { BackColor = Color.Transparent };
            _badgeRow = new Panel { Dock = DockStyle.Top, Height = Ui.S(56), Margin = new Padding(0, 0, 0, Ui.S(4)), BackColor = Color.Transparent };
            _doneBadge = new StatusBadge();
            _badgeRow.Controls.Add(_doneBadge);
            _doneHead = new Label { Font = new Font("Segoe UI", Ui.F(16f), FontStyle.Bold), ForeColor = Color.FromArgb(31, 41, 55),
                Dock = DockStyle.Top, AutoSize = false, Height = Ui.S(28), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, Ui.S(6)) };
            _doneDesc = new Label { Dock = DockStyle.Top, AutoSize = false, Height = Ui.S(60), ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.TopCenter, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, Ui.S(12)) };
            _doneActions = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false, Height = Ui.S(38), Margin = new Padding(0, 0, 0, Ui.S(18)), BackColor = Color.Transparent };
            _launchBtn = new RoundButton(true) { Margin = new Padding(0, 0, Ui.S(10), 0) };
            _launchBtn.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(Path.Combine(_installDir, Engine.AppExe)) { WorkingDirectory = _installDir, UseShellExecute = true }); }
                catch { }
            };
            _doneCloseBtn = new RoundButton(false);
            _doneCloseBtn.Click += delegate { Close(); };
            _doneActions.Controls.AddRange(new Control[] { _launchBtn, _doneCloseBtn });
            _doneNote = new Label { Dock = DockStyle.Top, AutoSize = false, Height = Ui.S(22), ForeColor = Color.FromArgb(107, 114, 128),
                Font = new Font("Segoe UI", Ui.F(8.5f)), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
            _doneContent.Controls.AddRange(new Control[] { _doneNote, _doneActions, _doneDesc, _doneHead, _badgeRow });
            _doneCard.Controls.Add(_doneContent);
            _pageDone.Controls.Add(_doneCard);

            // Error banner pinned at top of body, visible at any window size
            _errCard = new CardPanel { Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Ui.S(10)), Visible = false };
            _errText = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.FromArgb(185, 28, 28) };
            _errCard.Controls.Add(_errText);
            _body.Controls.Add(_errCard);

            // Footer bar with auto-sized height
            _footerBar = new Panel { Dock = DockStyle.Bottom, Height = Ui.S(76), BackColor = Color.FromArgb(245, 246, 248) };
            _footerBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (SolidBrush line = new SolidBrush(Color.FromArgb(229, 231, 235)))
                    pe.Graphics.FillRectangle(line, 0, 0, _footerBar.Width, 1);
            };
            _root.Controls.Add(_footerBar);
            _btnRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, Ui.S(8), 0, 0), BackColor = Color.Transparent };
            _footerBar.Controls.Add(_btnRow);
            _footer = new Label { Dock = DockStyle.Bottom, Height = Ui.S(20), ForeColor = Color.FromArgb(107, 114, 128), Font = new Font("Segoe UI", Ui.F(8.5f)), AutoEllipsis = true };
            _footerBar.Controls.Add(_footer);

            _closeBtn = new RoundButton(false);
            _closeBtn.Click += delegate { Close(); };
            _cancelBtn = new RoundButton(false);
            _cancelBtn.Click += delegate { Close(); };
            _backBtn = new RoundButton(false);
            _backBtn.Click += delegate { ShowPage(_page - 1); };
            _uninstallBtn = new RoundButton(false);
            _uninstallBtn.Click += delegate { StartUninstall(); };
            _installBtn = new RoundButton(true);
            _installBtn.Click += Primary_Click;
            _btnRow.Controls.AddRange(new Control[] { _closeBtn, _cancelBtn, _backBtn, _uninstallBtn, _installBtn });
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WinRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out WinRect rect);

        public void PreviewDone()
        {
            _done = true;
            _busy = false;
            ShowPage(3);
            ApplyTexts();
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        public void RenderTo(string path)
        {
            bool prevTop = TopMost;
            TopMost = true;
            SetForegroundWindow(Handle);
            BringToFront();
            Application.DoEvents();
            Thread.Sleep(120);
            WinRect r;
            GetWindowRect(Handle, out r);
            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(r.Left, r.Top, 0, 0, bmp.Size);
                bmp.Save(path, ImageFormat.Png);
            }
            TopMost = prevTop;
        }

        void SizeButton(RoundButton b)
        {
            Size sz = TextRenderer.MeasureText(b.Text, b.Font, Size.Empty, TextFormatFlags.NoPadding);
            b.Width = Math.Max(Ui.S(78), sz.Width + b.Padding.Horizontal + Ui.S(8));
            b.Height = Ui.S(34);
        }

        void Relayout()
        {
            if (!_uiReady || _relayouting) return;
            _relayouting = true;
            try
            {
                int rootW = _root.Width - _root.Padding.Horizontal;
                int innerW = Math.Max(Ui.S(160), rootW - Ui.S(32));

                SizeButton(_langBtn);
                _langBtn.Left = Math.Max(Ui.S(130), _header.Width - _langBtn.Width - Ui.S(18));
                int left = _logoPic != null ? _logoPic.Right + Ui.S(14) : Ui.S(18);
                int avail = Math.Max(Ui.S(120), _langBtn.Left - Ui.S(12) - left);
                _title.Left = left;
                _title.Top = Ui.S(14);
                _subtitle.Left = left;
                _title.MaximumSize = new Size(avail, 0);
                _subtitle.MaximumSize = new Size(avail, 0);
                _subtitle.Top = _title.Bottom + Ui.S(4);
                Size subPref = _subtitle.GetPreferredSize(new Size(avail, 0));
                _header.Height = Math.Max(Ui.S(82), _subtitle.Top + Math.Max(_subtitle.Height, subPref.Height) + Ui.S(12));
                _langBtn.Top = (_header.Height - _langBtn.Height) / 2;
                if (_logoPic != null) _logoPic.Top = (_header.Height - _logoPic.Height) / 2;

                _welcomeDesc.MaximumSize = new Size(innerW, 0);
                _licenseDesc.MaximumSize = new Size(innerW, 0);
                _pathDesc.MaximumSize = new Size(innerW, 0);
                int alreadyW = Math.Max(Ui.S(160), rootW - Ui.S(28));
                _already.MinimumSize = new Size(alreadyW, 0);
                _already.MaximumSize = new Size(alreadyW, 0);
                _errText.MaximumSize = new Size(innerW, 0);

                SizeButton(_closeBtn);
                SizeButton(_cancelBtn);
                SizeButton(_backBtn);
                SizeButton(_uninstallBtn);
                SizeButton(_installBtn);
                SizeButton(_launchBtn);
                SizeButton(_doneCloseBtn);

                int doneW = Math.Max(Ui.S(200), Math.Min(innerW - Ui.S(20), Ui.S(440)));
                _doneContent.Width = doneW;
                _doneHead.Width = doneW;
                _doneNote.Width = doneW;
                _doneDesc.Width = doneW;
                _doneDesc.Height = Math.Max(Ui.S(40), _doneDesc.GetPreferredSize(new Size(doneW, 0)).Height + Ui.S(4));
                _doneBadge.Left = (_badgeRow.Width - _doneBadge.Width) / 2;
                _doneBadge.Top = (_badgeRow.Height - _doneBadge.Height) / 2;
                int buttonsW = 0;
                foreach (Control c in _doneActions.Controls) if (c.Visible) buttonsW += c.Width + c.Margin.Horizontal;
                int pad = Math.Max(0, (doneW - buttonsW) / 2);
                _doneActions.Padding = new Padding(pad, 0, 0, 0);

                int contentH = 0;
                foreach (Control c in _doneContent.Controls) if (c.Visible) contentH += c.Height + c.Margin.Vertical;
                _doneContent.Height = contentH;
                int pageH = _pageDone.ClientSize.Height;
                bool needsScroll = contentH + Ui.S(32) > pageH;
                _doneCard.Height = needsScroll ? contentH + Ui.S(32) : pageH;
                _doneContent.Left = Math.Max(Ui.S(8), (_doneCard.ClientSize.Width - doneW) / 2);
                int top = needsScroll ? Ui.S(12) : (pageH - contentH) / 2 - Ui.S(8);
                _doneContent.Top = Math.Max(Ui.S(12), top);
                _pageDone.AutoScrollMinSize = needsScroll ? new Size(0, _doneCard.Height + Ui.S(8)) : Size.Empty;
                _footerBar.Height = Ui.S(34) + Ui.S(8) + Ui.S(20) + Ui.S(14);
            }
            finally { _relayouting = false; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        void ApplyTexts()
        {
            Text = Loc.T("title");
            _title.Text = "VpnWifiShare " + BuildInfo.Version;
            _subtitle.Text = Loc.T("subtitle");
            _welcomeHead.Text = Loc.T("welcome_head");
            _welcomeDesc.Text = Loc.F("welcome_desc", BuildInfo.Version);
            _licenseHead.Text = Loc.T("license_head");
            _licenseDesc.Text = Loc.T("license_desc");
            if (_installed == null) _already.Text = "";
            else if (_versionCmp > 0) _already.Text = Loc.F("already_update", _installed.Version, _installed.Dir, BuildInfo.Version);
            else if (_versionCmp < 0) _already.Text = Loc.F("already_downgrade", _installed.Version, _installed.Dir, BuildInfo.Version);
            else _already.Text = Loc.F("already", _installed.Version, _installed.Dir);
            _already.Visible = !_uninstall && _installed != null;
            _pathHead.Text = Loc.T("path_head");
            _pathDesc.Text = Loc.T("path_desc");
            _browseBtn.Text = Loc.T("browse");
            _desktop.Text = Loc.T("opt_desktop");
            _startMenu.Text = Loc.T("opt_startmenu");
            _launch.Text = Loc.T("opt_launch");
            _purge.Text = Loc.T("opt_purge");
            _progressHead.Text = Loc.T("progress_head");
            _doneHead.Text = _uninstall ? Loc.T("uninstall_done_head")
                : (_done && _versionCmp > 0 && _installed != null ? Loc.T("done_update_head") : Loc.T("done_head"));
            _doneDesc.Text = _uninstall ? Loc.T("uninstall_done_desc")
                : (_done && _versionCmp > 0 && _installed != null
                    ? Loc.F("done_update", _installed.Version, BuildInfo.Version, _installDir)
                    : Loc.F("done_desc", BuildInfo.Version, _installDir));
            if (!string.IsNullOrEmpty(_warnings))
                _doneDesc.Text += "\n\n" + Loc.T("warn_shortcuts") + "\n" + _warnings;
            _launchBtn.Text = Loc.T("launch");
            _doneCloseBtn.Text = Loc.T("close");
            _doneNote.Text = Loc.T("done_note");
            _footer.Text = Loc.T("footer");

            _installBtn.Text = _uninstall ? Loc.T("uninstall")
                : (_installed == null ? Loc.T("install") : (_versionCmp > 0 ? Loc.T("update") : Loc.T("repair")));
            _uninstallBtn.Text = Loc.T("uninstall");
            _uninstallBtn.Visible = !_uninstall && _installed != null;
            _backBtn.Text = Loc.T("back");
            _cancelBtn.Text = Loc.T("cancel");
            _closeBtn.Text = Loc.T("close");
            if (_done && !_busy)
            {
                _launchBtn.Visible = !_uninstall;
                _doneCloseBtn.Visible = true;
                _closeBtn.Visible = false;
                _cancelBtn.Visible = false;
                _installBtn.Visible = false;
                _uninstallBtn.Visible = false;
                _backBtn.Visible = false;
            }
            Relayout();
        }

        void ShowPage(int page)
        {
            _page = page;
            _errCard.Visible = false;
            _pageWelcome.Visible = page == 0;
            _pageOptions.Visible = page == 1;
            _pageProgress.Visible = page == 2;
            _pageDone.Visible = page == 3;
            _installBtn.Visible = page < 2;
            _uninstallBtn.Visible = page == 0 && !_uninstall && _installed != null;
            _backBtn.Visible = page == 1;
            _cancelBtn.Visible = page < 3;
            _closeBtn.Visible = false;
            _doneCloseBtn.Visible = page == 3;
            _launchBtn.Visible = page == 3 && !_uninstall;
            if (page == 0) _installBtn.Text = _uninstall ? Loc.T("uninstall")
                : (_installed == null ? Loc.T("install") : (_versionCmp > 0 ? Loc.T("update") : Loc.T("repair")));
            if (page == 1) _installBtn.Text = _uninstall ? Loc.T("uninstall")
                : (_installed == null ? Loc.T("install") : (_versionCmp > 0 ? Loc.T("update") : Loc.T("install")));
            Relayout();
            foreach (Panel p in new[] { _pageWelcome, _pageOptions, _pageProgress, _pageDone })
                if (p.Visible && p.AutoScrollPosition != Point.Empty) p.AutoScrollPosition = Point.Empty;
        }

        void Browse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = Loc.T("path_head");
                dlg.SelectedPath = Directory.Exists(_pathBox.Text) ? _pathBox.Text : Engine.DefaultDir(_machine);
                dlg.ShowNewFolderButton = true;
                if (dlg.ShowDialog(this) == DialogResult.OK) _pathBox.Text = dlg.SelectedPath;
            }
        }

        void Primary_Click(object sender, EventArgs e)
        {
            if (_uninstall) { StartUninstall(); return; }
            if (_page == 0) { ShowPage(1); return; }
            if (_page == 1)
            {
                try { _installDir = Engine.NormalizeDir(_pathBox.Text); }
                catch (Exception ex) { ShowError(ex.Message); return; }
                _pathBox.Text = _installDir;
                _doneDesc.Text = Loc.F("done_desc", BuildInfo.Version, _installDir);
                StartInstall();
            }
        }

        void StartUninstall()
        {
            if (MessageBox.Show(Loc.F("confirm_uninstall", _installed == null ? _installDir : _installed.Dir),
                Loc.T("title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            _busy = true;
            ShowPage(2);
            _progressStatus.Text = Loc.T("state_uninstall");
            bool purge = _purge.Checked || _opts.Purge;
            InstalledInfo info = _installed;
            RunWorker(delegate
            {
                return Engine.Uninstall(info, new Options { Uninstall = true, Purge = purge, PerUser = _opts.PerUser, Dir = _installDir },
                    delegate(string msg) { BeginInvoke(new Action<string>(SetStatus), msg); });
            });
        }

        void StartInstall()
        {
            _busy = true;
            ShowPage(2);
            _progressStatus.Text = Loc.T("state_init");
            string dir = _installDir;
            bool machine = _installed != null ? _installed.Machine : (!_opts.PerUser && Engine.IsAdmin());
            bool desktop = _desktop.Checked;
            bool startMenu = _startMenu.Checked;
            bool launch = _launch.Checked;
            RunWorker(delegate
            {
                string warnings;
                Engine.Install(dir, machine, desktop, startMenu, launch,
                    delegate(string msg) { BeginInvoke(new Action<string>(SetStatus), msg); }, out warnings);
                if (!string.IsNullOrEmpty(warnings))
                    BeginInvoke(new Action<string>(SetWarning), warnings);
                return false;
            });
        }

        void RunWorker(Func<bool> work)
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    _relocated = work();
                    if (!_relocated) BeginInvoke(new Action(OnFinished));
                    else BeginInvoke(new Action(Close));
                }
                catch (Exception ex)
                {
                    string msg = ex is SetupException && ((SetupException)ex).MessageKey != null
                        ? Loc.T(((SetupException)ex).MessageKey) : ex.Message;
                    BeginInvoke(new Action<string>(ShowError), msg);
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        void SetStatus(string msg) { _progressStatus.Text = msg; }
        void SetWarning(string msg) { _warnings = msg; }

        void OnFinished()
        {
            _busy = false;
            _done = true;
            ShowPage(3);
            ApplyTexts();
        }

        void ShowError(string msg)
        {
            _busy = false;
            ShowPage(_uninstall ? 0 : 1);
            _errText.Text = Loc.T("error_head") + ": " + msg;
            _errCard.Visible = true;
            _progressStatus.Text = "";
            Relayout();
        }
    }
}
