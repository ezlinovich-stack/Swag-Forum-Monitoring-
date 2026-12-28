using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class NotificationForm : Form
{
    public const int CardWidth = 440;
    public const int CardHeight = 150;
    private const int LifeMs = 15000;
    private const int FadeMs = 260;

    private readonly string _section;
    private readonly string _title;
    private readonly string _author;
    private readonly string _timeText;
    private readonly string _url;
    private readonly SnowField _snow = new SnowField(36, 2028, 1.2f, 4.2f, 0.45f, 1.55f, 55, 170, 4f, 14f);
    private readonly Timer _timer;
    private DateTime _shownAt;
    private DateTime _lifeStart;
    private int _finalX;
    private int _targetY;
    private bool _hover;
    private bool _introDone;
    private Rectangle _closeRect;

    public NotificationForm(string section, string title, string author, string timeText, string url)
    {
        _section = section ?? "";
        _title = title ?? "";
        _author = author ?? "";
        _timeText = timeText ?? "";
        _url = url ?? "";

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(CardWidth, CardHeight);
        BackColor = WinterArt.Navy;
        Opacity = 0.01;
        KeyPreview = true;
        Cursor = Cursors.Hand;
        _closeRect = new Rectangle(CardWidth - 40, 4, 36, 34);
        _snow.Respread(CardWidth, CardHeight);
        ApplyRegion();

        _timer = new Timer { Interval = 30 };
        _timer.Tick += (s, e) => Tick();
    }

    protected override bool ShowWithoutActivation
    {
        get { return true; }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;
            return cp;
        }
    }

    public void ShowAt(Point target)
    {
        _finalX = target.X;
        _targetY = target.Y;
        Left = _finalX + 40;
        Top = _targetY;
        _shownAt = DateTime.Now;
        _lifeStart = DateTime.Now;
        Show();
        _timer.Start();
    }

    public void SetTarget(Point target, bool animate)
    {
        _finalX = target.X;
        _targetY = target.Y;
        if (!animate)
        {
            Left = _finalX;
            Top = _targetY;
        }
    }

    private void Tick()
    {
        DateTime now = DateTime.Now;
        double elapsed = (now - _shownAt).TotalMilliseconds;
        if (elapsed < FadeMs)
        {
            double u = elapsed / FadeMs;
            double e = 1.0 - Math.Pow(1.0 - u, 3.0);
            Opacity = Math.Min(1.0, 0.08 + 0.92 * e);
            Left = _finalX + (int)Math.Round((1.0 - e) * 40.0);
            Top = _targetY;
        }
        else
        {
            if (!_introDone || Opacity < 1.0)
            {
                _introDone = true;
                Opacity = 1.0;
                Left = _finalX;
            }
            if (Top != _targetY)
            {
                int d = _targetY - Top;
                if (Math.Abs(d) <= 4)
                {
                    Top = _targetY;
                }
                else
                {
                    Top += Math.Sign(d) * Math.Max(3, Math.Abs(d) / 4);
                }
            }
        }

        if (_hover)
        {
            _lifeStart = now;
        }
        else if ((now - _lifeStart).TotalMilliseconds > LifeMs)
        {
            Close();
            return;
        }

        _snow.Step(Width, Height);
        Invalidate();
    }

    private void ApplyRegion()
    {
        if (Width <= 0 || Height <= 0)
        {
            return;
        }
        using (var path = WinterArt.RoundedRect(new RectangleF(0f, 0f, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null)
            {
                old.Dispose();
            }
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplyRegion();
    }

    private static string FitText(Graphics g, string text, Font font, float maxWidth)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        if (g.MeasureString(text, font).Width <= maxWidth)
        {
            return text;
        }
        string t = text;
        while (t.Length > 3)
        {
            t = t.Substring(0, t.Length - 2);
            if (g.MeasureString(t.TrimEnd() + "…", font).Width <= maxWidth)
            {
                break;
            }
        }
        return t.TrimEnd() + "…";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = ClientRectangle;
        if (rect.Width < 12 || rect.Height < 12)
        {
            return;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var path = WinterArt.RoundedRect(new RectangleF(0f, 0f, Width, Height), 16f))
        {
            var state = g.Save();
            g.SetClip(path, CombineMode.Intersect);

            using (var bg = new LinearGradientBrush(new RectangleF(0f, 0f, Width, Height),
                Color.FromArgb(8, 27, 54), Color.FromArgb(21, 66, 114), 90f))
            {
                g.FillRectangle(bg, rect);
            }

            WinterArt.PaintSnow(g, rect, 2028, 6, 8f, 16f, 50);
            _snow.Draw(g, Width, Height);

            using (var drift = new GraphicsPath())
            {
                drift.AddBezier(0f, Height - 12f, Width * 0.26f, Height - 32f, Width * 0.56f, Height - 2f, Width, Height - 20f);
                drift.AddLine(Width, Height, 0, Height);
                drift.CloseFigure();
                using (var db = new SolidBrush(Color.FromArgb(28, Color.White)))
                {
                    g.FillPath(db, drift);
                }
            }

            WinterArt.DrawSnowflake(g, 30f, 25f, 8.5f, WinterArt.Gold, 255);
            using (var dot = new SolidBrush(WinterArt.Gold))
            {
                g.FillEllipse(dot, 28.4f, 23.4f, 3.2f, 3.2f);
            }

            using (var gold = new SolidBrush(WinterArt.Gold))
            using (var white = new SolidBrush(Color.White))
            using (var ice = new SolidBrush(Color.FromArgb(190, 216, 246)))
            using (var capFont = new Font("Georgia", 9.5F, FontStyle.Bold))
            using (var secFont = new Font("Segoe UI", 8.8F, FontStyle.Bold))
            using (var titleFont = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (var smallFont = new Font("Segoe UI", 8.6F, FontStyle.Bold))
            using (var hintFont = new Font("Segoe UI", 8.8F, FontStyle.Bold))
            {
                g.DrawString("НОВАЯ ЖАЛОБА", capFont, gold, 49f, 12f);

                using (var secDot = new SolidBrush(WinterArt.Gold))
                {
                    g.FillEllipse(secDot, 20f, 42f, 5.5f, 5.5f);
                }
                g.DrawString(FitText(g, _section, secFont, Width - 70f), secFont, ice, 32f, 35f);

                g.DrawString(FitText(g, _title, titleFont, Width - 40f), titleFont, white, 20f, 56f);

                string meta = "";
                if (!string.IsNullOrEmpty(_author))
                {
                    meta = "Автор: " + _author;
                }
                if (!string.IsNullOrEmpty(_timeText))
                {
                    meta += (meta.Length > 0 ? "  ·  " : "") + _timeText;
                }
                g.DrawString(FitText(g, meta, smallFont, Width - 40f), smallFont, ice, 20f, 93f);

                using (var line = new Pen(Color.FromArgb(70, 255, 209, 102), 1f))
                {
                    g.DrawLine(line, 18f, Height - 33f, Width - 18f, Height - 33f);
                }
                g.DrawString("Нажмите, чтобы открыть тему  →", hintFont, gold, 20f, Height - 27f);
            }

            using (var pen = new Pen(Color.FromArgb(205, 190, 220, 250), 2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width - 27f;
                float cy = 21f;
                g.DrawLine(pen, cx - 5f, cy - 5f, cx + 5f, cy + 5f);
                g.DrawLine(pen, cx - 5f, cy + 5f, cx + 5f, cy - 5f);
            }

            g.Restore(state);
        }

        using (var border = new Pen(WinterArt.Gold, 1.6f))
        using (var path = WinterArt.RoundedRect(new RectangleF(0.9f, 0.9f, Width - 1.8f, Height - 1.8f), 15.4f))
        {
            g.DrawPath(border, path);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }
        if (_closeRect.Contains(e.Location))
        {
            Close();
            return;
        }
        OpenUrl();
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape)
        {
            Close();
        }
    }

    private void OpenUrl()
    {
        try
        {
            if (!string.IsNullOrEmpty(_url))
            {
                Process.Start(new ProcessStartInfo(_url) { UseShellExecute = true });
            }
        }
        catch
        {
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        try
        {
            _timer.Stop();
            _timer.Dispose();
        }
        catch
        {
        }
        base.OnFormClosing(e);
    }
}
