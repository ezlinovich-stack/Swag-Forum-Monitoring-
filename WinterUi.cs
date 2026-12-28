using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

public static class WinterArt
{
    public static readonly Color Navy = Color.FromArgb(9, 28, 54);
    public static readonly Color Gold = Color.FromArgb(255, 209, 102);
    public static readonly Color Ice = Color.FromArgb(159, 193, 234);
    public static readonly Color IceText = Color.FromArgb(214, 231, 252);

    public static void DrawSnowflake(Graphics g, float cx, float cy, float r, Color color, int alpha)
    {
        using (var pen = new Pen(Color.FromArgb(alpha, color), Math.Max(1f, r / 5.5f)))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            for (int i = 0; i < 6; i++)
            {
                double a = Math.PI / 3.0 * i + Math.PI / 6.0;
                float dx = (float)Math.Cos(a);
                float dy = (float)Math.Sin(a);
                float ex = cx + dx * r;
                float ey = cy + dy * r;
                float mx = cx + dx * r * 0.62f;
                float my = cy + dy * r * 0.62f;
                g.DrawLine(pen, cx, cy, ex, ey);
                float br = r * 0.3f;
                double a1 = a + Math.PI / 4.0;
                double a2 = a - Math.PI / 4.0;
                g.DrawLine(pen, mx, my, mx + (float)Math.Cos(a1) * br, my + (float)Math.Sin(a1) * br);
                g.DrawLine(pen, mx, my, mx + (float)Math.Cos(a2) * br, my + (float)Math.Sin(a2) * br);
            }
        }
    }

    public static void PaintSnow(Graphics g, Rectangle area, int seed, int count, float minR, float maxR, int maxAlpha)
    {
        if (area.Width <= 4 || area.Height <= 4)
        {
            return;
        }
        var rnd = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = area.Left + (float)rnd.NextDouble() * area.Width;
            float y = area.Top + (float)rnd.NextDouble() * area.Height;
            float r = minR + (float)rnd.NextDouble() * (maxR - minR);
            int a = 26 + rnd.Next(Math.Max(1, maxAlpha - 26));
            if (rnd.Next(2) == 0)
            {
                DrawSnowflake(g, x, y, r, Color.White, a);
            }
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(a, Color.White)))
                {
                    g.FillEllipse(b, x - r * 0.32f, y - r * 0.32f, r * 0.64f, r * 0.64f);
                }
            }
        }
    }

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Icon CreateIcon()
    {
        using (var bmp = new Bitmap(32, 32))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var path = RoundedRect(new RectangleF(0.5f, 0.5f, 31f, 31f), 8f))
                using (var b = new LinearGradientBrush(new RectangleF(0f, 0f, 32f, 32f), Color.FromArgb(28, 82, 140), Color.FromArgb(7, 22, 44), 90f))
                {
                    g.FillPath(b, path);
                }
                using (var pen = new Pen(Gold, 1.4f))
                using (var path = RoundedRect(new RectangleF(1.3f, 1.3f, 29.4f, 29.4f), 7.2f))
                {
                    g.DrawPath(pen, path);
                }
                DrawSnowflake(g, 16f, 16f, 10.2f, Color.White, 255);
                using (var dot = new SolidBrush(Gold))
                {
                    g.FillEllipse(dot, 14.3f, 14.3f, 3.4f, 3.4f);
                }
            }
            IntPtr h = bmp.GetHicon();
            return Icon.FromHandle(h);
        }
    }
}

public class SnowField
{
    private class Flake
    {
        public float X;
        public float Y;
        public float R;
        public float Speed;
        public float Phase;
        public float Sway;
        public int Alpha;
        public bool Star;
    }

    private readonly List<Flake> _flakes = new List<Flake>();
    private readonly Random _rnd;
    private readonly float _minR;
    private readonly float _maxR;
    private readonly float _minSpeed;
    private readonly float _maxSpeed;
    private readonly float _minSway;
    private readonly float _maxSway;
    private readonly int _minAlpha;
    private readonly int _maxAlpha;
    private float _t;

    public SnowField(int count, int seed, float minR, float maxR, float minSpeed, float maxSpeed, int minAlpha, int maxAlpha, float minSway, float maxSway)
    {
        _rnd = new Random(seed);
        _minR = minR;
        _maxR = maxR;
        _minSpeed = minSpeed;
        _maxSpeed = maxSpeed;
        _minAlpha = minAlpha;
        _maxAlpha = maxAlpha;
        _minSway = minSway;
        _maxSway = maxSway;
        for (int i = 0; i < count; i++)
        {
            var f = new Flake();
            f.R = _minR + (float)_rnd.NextDouble() * (_maxR - _minR);
            f.Speed = _minSpeed + (float)_rnd.NextDouble() * (_maxSpeed - _minSpeed);
            f.Phase = (float)(_rnd.NextDouble() * Math.PI * 2.0);
            f.Sway = _minSway + (float)_rnd.NextDouble() * (_maxSway - _minSway);
            f.Alpha = _minAlpha + _rnd.Next(Math.Max(1, _maxAlpha - _minAlpha + 1));
            f.Star = f.R >= 2.25f;
            f.X = (float)_rnd.NextDouble() * 1000f;
            f.Y = (float)_rnd.NextDouble() * 600f;
            _flakes.Add(f);
        }
    }

    public int Count
    {
        get { return _flakes.Count; }
    }

    public void Respread(float width, float height)
    {
        if (width <= 1f || height <= 1f)
        {
            return;
        }
        foreach (var f in _flakes)
        {
            f.X = (float)_rnd.NextDouble() * width;
            f.Y = (float)_rnd.NextDouble() * height;
        }
    }

    public void Step(float width, float height)
    {
        _t += 0.03f;
        float w = Math.Max(1f, width);
        foreach (var f in _flakes)
        {
            f.Y += f.Speed;
            if (f.Y > height + 10f)
            {
                f.Y = -10f - (float)_rnd.NextDouble() * 26f;
                f.X = (float)_rnd.NextDouble() * w;
            }
        }
    }

    public void Draw(Graphics g, float width, float height)
    {
        var vb = g.VisibleClipBounds;
        foreach (var f in _flakes)
        {
            float x = f.X + (float)Math.Sin(f.Phase + f.Y / 42f + _t * 0.9f) * f.Sway;
            if (f.Y < vb.Top - 12f || f.Y > vb.Bottom + 12f || x < vb.Left - 14f || x > vb.Right + 14f)
            {
                continue;
            }
            if (f.Star)
            {
                WinterArt.DrawSnowflake(g, x, f.Y, f.R * 1.3f, Color.White, f.Alpha);
            }
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(f.Alpha, Color.White)))
                {
                    g.FillEllipse(b, x - f.R, f.Y - f.R, f.R * 2f, f.R * 2f);
                }
            }
        }
    }
}

public class WinterHeader : Panel
{
    private readonly SnowField _snow = new SnowField(16, 2031, 1.2f, 3.4f, 0.28f, 0.78f, 35, 95, 4f, 10f);
    private readonly Timer _timer;

    public WinterHeader()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = WinterArt.Navy;
        Height = 112;
        _timer = new Timer { Interval = 45 };
        _timer.Tick += (s, e) =>
        {
            _snow.Step(Width, Height);
            Invalidate();
        };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _snow.Respread(Width, Height);
        _timer.Start();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        try
        {
            _timer.Stop();
        }
        catch
        {
        }
        base.OnHandleDestroyed(e);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        if (Width > 20 && Height > 20)
        {
            _snow.Respread(Width, Height);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                _timer.Stop();
                _timer.Dispose();
            }
            catch
            {
            }
        }
        base.Dispose(disposing);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = ClientRectangle;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new LinearGradientBrush(new Rectangle(0, 0, rect.Width, rect.Height),
            Color.FromArgb(7, 22, 44), Color.FromArgb(20, 62, 108), 25f))
        {
            g.FillRectangle(brush, rect);
        }

        WinterArt.PaintSnow(g, new Rectangle(0, 0, rect.Width, rect.Height - 18), 2027, 18, 5f, 13f, 95);
        _snow.Draw(g, rect.Width, rect.Height - 14);

        using (var wire = new Pen(Color.FromArgb(130, 190, 220, 255), 1.2f))
        {
            PointF prev = new PointF(0, rect.Height - 10);
            for (int x = 6; x <= rect.Width; x += 8)
            {
                float y = rect.Height - 10 + (float)Math.Sin(x / 46.0 + 0.8) * 4.2f;
                PointF cur = new PointF(x, y);
                g.DrawLine(wire, prev, cur);
                prev = cur;
            }
        }
        Color[] bulbs =
        {
            Color.FromArgb(255, 82, 82), Color.FromArgb(255, 209, 102), Color.FromArgb(94, 234, 212),
            Color.FromArgb(147, 197, 253), Color.FromArgb(255, 255, 255)
        };
        int idx = 0;
        for (int x = 18; x < rect.Width - 8; x += 34)
        {
            float y = rect.Height - 10 + (float)Math.Sin(x / 46.0 + 0.8) * 4.2f;
            Color c = bulbs[idx % bulbs.Length];
            idx++;
            using (var glow = new SolidBrush(Color.FromArgb(55, c)))
            {
                g.FillEllipse(glow, x - 6.5f, y - 6.5f, 13f, 13f);
            }
            using (var b = new SolidBrush(c))
            {
                g.FillEllipse(b, x - 3f, y - 3f, 6f, 6f);
            }
        }

        using (var white = new SolidBrush(Color.White))
        using (var gold = new SolidBrush(WinterArt.Gold))
        using (var ice = new SolidBrush(Color.FromArgb(188, 214, 245)))
        using (var fTitle = new Font("Georgia", 17F, FontStyle.Bold))
        using (var fSub = new Font("Georgia", 11.5F, FontStyle.Bold))
        using (var fCap = new Font("Georgia", 9.8F, FontStyle.Bold | FontStyle.Italic))
        using (var fHint = new Font("Segoe UI", 8.8F, FontStyle.Bold))
        {
            const string t1 = "Arizona Swag";
            const string t2 = "  ·  новые жалобы";
            g.DrawString(t1, fTitle, white, 20f, 2f);
            float w1 = g.MeasureString(t1, fTitle).Width;
            g.DrawString(t2, fSub, gold, 20f + w1, 12f);
            g.DrawString("монитор новых тем форума  ·  жалобы на администрацию и игроков", fHint, ice, 22f, 45f);

            const string cap = "Created by Ezlinovich";
            SizeF cs = g.MeasureString(cap, fCap);
            float capX = rect.Width - cs.Width - 16f;
            WinterArt.DrawSnowflake(g, capX - 11f, 17f, 6f, WinterArt.Gold, 235);
            g.DrawString(cap, fCap, gold, capX, 7f);
        }
    }
}

public class WinterBoard : Panel
{
    public class Card
    {
        public string Title = "";
        public int Count;
        public ListView ListView;
        public Rectangle CardRect;
    }

    public readonly Card CardLeft = new Card();
    public readonly Card CardRight = new Card();

    private readonly SnowField _snow = new SnowField(60, 2029, 1.4f, 4.4f, 0.35f, 1.0f, 40, 120, 6f, 18f);
    private readonly Font _cardTitleFont = new Font("Georgia", 11F, FontStyle.Bold);
    private readonly Font _countFont = new Font("Segoe UI", 10F, FontStyle.Bold);
    private readonly Timer _timer;
    private Bitmap _bgCache;

    public WinterBoard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(9, 28, 54);
        _timer = new Timer { Interval = 45 };
        _timer.Tick += (s, e) =>
        {
            _snow.Step(Width, Height);
            Invalidate();
        };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _snow.Respread(Width, Height);
        _timer.Start();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        try
        {
            _timer.Stop();
        }
        catch
        {
        }
        base.OnHandleDestroyed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                _timer.Stop();
                _timer.Dispose();
            }
            catch
            {
            }
            if (_bgCache != null)
            {
                _bgCache.Dispose();
                _bgCache = null;
            }
            _cardTitleFont.Dispose();
            _countFont.Dispose();
        }
        base.Dispose(disposing);
    }

    public void Relayout()
    {
        LayoutCards();
        Invalidate();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        LayoutCards();
        if (_bgCache != null)
        {
            _bgCache.Dispose();
            _bgCache = null;
        }
        if (Width > 20 && Height > 20)
        {
            _snow.Respread(Width, Height);
        }
    }

    private void LayoutCards()
    {
        int pad = 14;
        int gap = 14;
        int total = ClientSize.Width - pad * 2 - gap;
        int w = Math.Max(120, total / 2);
        int top = 12;
        int bottom = ClientSize.Height - 12;
        if (bottom - top < 120)
        {
            bottom = top + 120;
        }
        CardLeft.CardRect = new Rectangle(pad, top, w, bottom - top);
        CardRight.CardRect = new Rectangle(pad + w + gap, top, Math.Max(120, ClientSize.Width - (pad + w + gap) - pad), bottom - top);
        PositionList(CardLeft);
        PositionList(CardRight);
    }

    private void PositionList(Card c)
    {
        if (c.ListView == null)
        {
            return;
        }
        var r = c.CardRect;
        c.ListView.Bounds = new Rectangle(r.X + 9, r.Y + 52, Math.Max(60, r.Width - 18), Math.Max(40, r.Height - 61));
    }

    private void EnsureBgCache()
    {
        int w = Math.Max(1, Width);
        int h = Math.Max(1, Height);
        if (_bgCache != null && _bgCache.Width == w && _bgCache.Height == h)
        {
            return;
        }
        if (_bgCache != null)
        {
            _bgCache.Dispose();
            _bgCache = null;
        }
        _bgCache = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(_bgCache))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(15, 48, 88), Color.FromArgb(5, 17, 35), 90f))
            {
                g.FillRectangle(b, 0, 0, w, h);
            }
            WinterArt.PaintSnow(g, new Rectangle(0, 0, w, h), 777, 30, 6f, 16f, 75);
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = ClientRectangle;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        EnsureBgCache();
        g.DrawImage(_bgCache, 0, 0);
        _snow.Draw(g, Width, Height);
        DrawCard(g, CardLeft);
        DrawCard(g, CardRight);
        DrawCardSnow(g, CardLeft);
        DrawCardSnow(g, CardRight);
    }

    private void DrawCard(Graphics g, Card c)
    {
        if (c == null || c.CardRect.Width <= 10 || c.CardRect.Height <= 10)
        {
            return;
        }
        var r = c.CardRect;

        using (var sh = WinterArt.RoundedRect(new RectangleF(r.X + 3f, r.Y + 4f, r.Width, r.Height), 14f))
        using (var sb = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
        {
            g.FillPath(sb, sh);
        }

        using (var card = WinterArt.RoundedRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 12f))
        using (var wb = new SolidBrush(Color.FromArgb(250, 252, 255)))
        {
            g.FillPath(wb, card);
        }

        using (var clip = WinterArt.RoundedRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 12f))
        {
            var state = g.Save();
            g.SetClip(clip, CombineMode.Intersect);
            using (var hb = new LinearGradientBrush(new RectangleF(r.X, r.Y, Math.Max(1, r.Width), 46f),
                Color.FromArgb(13, 46, 88), Color.FromArgb(34, 92, 158), 0f))
            {
                g.FillRectangle(hb, r.X, r.Y, r.Width, 46f);
            }
            WinterArt.PaintSnow(g, new Rectangle(r.X, r.Y, r.Width, 46), 31 + c.Title.Length, 6, 3.5f, 7.5f, 70);
            using (var line = new Pen(WinterArt.Gold, 2f))
            {
                g.DrawLine(line, r.X, r.Y + 46f, r.Right, r.Y + 46f);
            }
            g.Restore(state);
        }

        WinterArt.DrawSnowflake(g, r.X + 23f, r.Y + 23f, 7.5f, WinterArt.Gold, 255);

        using (var white = new SolidBrush(Color.White))
        {
            g.DrawString(c.Title, _cardTitleFont, white, r.X + 38f, r.Y + 10f);
        }
        using (var gold = new SolidBrush(WinterArt.Gold))
        {
            string cnt = "новых: " + c.Count;
            SizeF sz = g.MeasureString(cnt, _countFont);
            g.DrawString(cnt, _countFont, gold, r.Right - sz.Width - 14f, r.Y + 11f);
        }

        using (var card = WinterArt.RoundedRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 12f))
        using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
        {
            g.DrawPath(pen, card);
        }
    }

    private void DrawCardSnow(Graphics g, Card c)
    {
        if (c == null || c.CardRect.Width <= 10 || c.CardRect.Height <= 10)
        {
            return;
        }
        var r = c.CardRect;
        var state = g.Save();
        using (var clip = WinterArt.RoundedRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 12f))
        {
            g.SetClip(clip, CombineMode.Intersect);
            g.SetClip(new Rectangle(r.X, r.Y, r.Width, 45), CombineMode.Intersect);
            _snow.Draw(g, Width, Height);
        }
        g.Restore(state);
    }
}
