namespace Rucha.App.Services;

/// <summary>Flat vector-ish toolbar / list glyphs drawn with GDI+ (no asset pack).</summary>
public static class UiIcons
{
    public static readonly Color Teal = Color.FromArgb(15, 158, 140);
    public static readonly Color Amber = Color.FromArgb(234, 120, 40);
    public static readonly Color Sky = Color.FromArgb(37, 99, 235);
    public static readonly Color Rose = Color.FromArgb(220, 70, 70);
    public static readonly Color Slate = Color.FromArgb(71, 85, 105);

    public const int Toolbar = 0;
    public const int Open = 0;
    public const int Recent = 1;
    public const int Extract = 2;
    public const int Batch = 3;
    public const int Compress = 4;
    public const int Add = 5;
    public const int Delete = 6;
    public const int Test = 7;
    public const int Encrypt = 8;
    public const int Decrypt = 9;
    public const int Settings = 10;
    public const int About = 11;

    public const int ListFolder = 0;
    public const int ListFile = 1;
    public const int ListArchive = 2;

    public static ImageList CreateToolbarList(int size = 24)
    {
        var list = new ImageList
        {
            ColorDepth = ColorDepth.Depth32Bit,
            ImageSize = new Size(size, size),
        };
        list.Images.Add(Draw(size, DrawOpen));
        list.Images.Add(Draw(size, DrawClock));
        list.Images.Add(Draw(size, DrawExtract));
        list.Images.Add(Draw(size, DrawBatch));
        list.Images.Add(Draw(size, DrawCompress));
        list.Images.Add(Draw(size, DrawPlus));
        list.Images.Add(Draw(size, DrawTrash));
        list.Images.Add(Draw(size, DrawCheck));
        list.Images.Add(Draw(size, DrawLock));
        list.Images.Add(Draw(size, DrawUnlock));
        list.Images.Add(Draw(size, DrawGear));
        list.Images.Add(Draw(size, DrawInfo));
        return list;
    }

    public static ImageList CreateListIcons(int size = 20)
    {
        var list = new ImageList
        {
            ColorDepth = ColorDepth.Depth32Bit,
            ImageSize = new Size(size, size),
        };
        list.Images.Add(Draw(size, (g, s) => DrawFolder(g, s)));
        list.Images.Add(Draw(size, (g, s) => DrawDoc(g, s)));
        list.Images.Add(Draw(size, DrawCompress));
        return list;
    }

    public static Image HeroAction(Action<Graphics, int> painter, int size = 48)
        => Draw(size, painter);

    public static void DrawOpen(Graphics g, int s) => DrawFolder(g, s, Teal);
    public static void DrawExtract(Graphics g, int s) => DrawArrowBox(g, s, Teal, down: true);
    public static void DrawCompress(Graphics g, int s) => DrawZip(g, s, Teal);
    public static void DrawLock(Graphics g, int s) => DrawPadlock(g, s, Amber, locked: true);
    public static void DrawUnlock(Graphics g, int s) => DrawPadlock(g, s, Amber, locked: false);
    public static void DrawPlus(Graphics g, int s) => DrawGlyphPlus(g, s, Sky);
    public static void DrawTrash(Graphics g, int s) => DrawGlyphTrash(g, s, Rose);
    public static void DrawCheck(Graphics g, int s) => DrawGlyphCheck(g, s, Teal);
    public static void DrawClock(Graphics g, int s) => DrawGlyphClock(g, s, Slate);
    public static void DrawBatch(Graphics g, int s) => DrawStack(g, s, Sky);
    public static void DrawGear(Graphics g, int s) => DrawGlyphGear(g, s, Slate);
    public static void DrawInfo(Graphics g, int s) => DrawGlyphInfo(g, s, Sky);

    private static int Clamp(int v) => Math.Clamp(v, 0, 255);

    private static Image Draw(int size, Action<Graphics, int> paint)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        paint(g, size);
        return bmp;
    }

    private static void DrawFolder(Graphics g, int s, Color? fill = null)
    {
        var c = fill ?? Color.FromArgb(245, 186, 72);
        var m = s * 0.12f;
        using var brush = new SolidBrush(c);
        using var dark = new SolidBrush(Color.FromArgb(220, Clamp(c.R - 30), Clamp(c.G - 30), Clamp(c.B - 20)));
        g.FillRectangle(dark, m, m + s * 0.18f, s * 0.38f, s * 0.16f);
        g.FillRoundedRect(brush, m, m + s * 0.28f, s - 2 * m, s * 0.52f, s * 0.08f);
    }

    private static void DrawDoc(Graphics g, int s)
    {
        var m = s * 0.18f;
        using var paper = new SolidBrush(Color.FromArgb(226, 232, 240));
        using var fold = new SolidBrush(Color.FromArgb(148, 163, 184));
        using var line = new Pen(Color.FromArgb(100, 116, 139), Math.Max(1f, s * 0.06f));
        g.FillRoundedRect(paper, m, m, s - 2 * m, s - 2 * m, s * 0.08f);
        var pts = new[]
        {
            new PointF(s - m - s * 0.22f, m),
            new PointF(s - m, m + s * 0.22f),
            new PointF(s - m - s * 0.22f, m + s * 0.22f),
        };
        g.FillPolygon(fold, pts);
        var y = m + s * 0.42f;
        for (var i = 0; i < 3; i++)
        {
            g.DrawLine(line, m + s * 0.16f, y, s - m - s * 0.16f, y);
            y += s * 0.14f;
        }
    }

    private static void DrawZip(Graphics g, int s, Color c)
    {
        var m = s * 0.14f;
        using var body = new SolidBrush(c);
        using var zip = new Pen(Color.White, Math.Max(1.5f, s * 0.08f));
        g.FillRoundedRect(body, m, m + s * 0.08f, s - 2 * m, s - 2 * m - s * 0.08f, s * 0.12f);
        g.DrawLine(zip, s * 0.5f, m + s * 0.18f, s * 0.5f, s - m - s * 0.12f);
        using var pull = new SolidBrush(Color.White);
        g.FillEllipse(pull, s * 0.5f - s * 0.08f, m + s * 0.12f, s * 0.16f, s * 0.16f);
    }

    private static void DrawArrowBox(Graphics g, int s, Color c, bool down)
    {
        var m = s * 0.16f;
        using var box = new Pen(c, Math.Max(1.5f, s * 0.08f));
        using var fill = new SolidBrush(c);
        g.DrawRoundedRect(box, m, m + s * 0.28f, s - 2 * m, s * 0.48f, s * 0.08f);
        var mid = s * 0.5f;
        if (down)
        {
            g.FillPolygon(fill, new[]
            {
                new PointF(mid, m + s * 0.08f),
                new PointF(mid - s * 0.16f, m + s * 0.28f),
                new PointF(mid + s * 0.16f, m + s * 0.28f),
            });
            using var stem = new Pen(c, Math.Max(1.5f, s * 0.1f));
            g.DrawLine(stem, mid, m + s * 0.28f, mid, m + s * 0.55f);
        }
    }

    private static void DrawPadlock(Graphics g, int s, Color c, bool locked)
    {
        var m = s * 0.18f;
        using var body = new SolidBrush(c);
        using var shackle = new Pen(c, Math.Max(1.8f, s * 0.1f));
        g.FillRoundedRect(body, m, m + s * 0.38f, s - 2 * m, s * 0.42f, s * 0.1f);
        var cx = s * 0.5f;
        var top = m + (locked ? 0 : -s * 0.06f);
        g.DrawArc(shackle, cx - s * 0.22f, top, s * 0.44f, s * 0.44f, 200, 140);
        using var key = new SolidBrush(Color.White);
        g.FillEllipse(key, cx - s * 0.06f, m + s * 0.5f, s * 0.12f, s * 0.12f);
    }

    private static void DrawGlyphPlus(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(2f, s * 0.12f));
        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
        var m = s * 0.28f;
        g.DrawLine(pen, s * 0.5f, m, s * 0.5f, s - m);
        g.DrawLine(pen, m, s * 0.5f, s - m, s * 0.5f);
    }

    private static void DrawGlyphTrash(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.6f, s * 0.08f));
        var m = s * 0.2f;
        g.DrawLine(pen, m, m + s * 0.18f, s - m, m + s * 0.18f);
        g.DrawLine(pen, s * 0.38f, m + s * 0.08f, s * 0.62f, m + s * 0.08f);
        g.DrawRectangle(pen, m + s * 0.08f, m + s * 0.22f, s - 2 * m - s * 0.16f, s * 0.5f);
    }

    private static void DrawGlyphCheck(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(2f, s * 0.12f));
        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
        g.DrawLines(pen, new[]
        {
            new PointF(s * 0.22f, s * 0.52f),
            new PointF(s * 0.42f, s * 0.72f),
            new PointF(s * 0.78f, s * 0.28f),
        });
    }

    private static void DrawGlyphClock(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.6f, s * 0.08f));
        var m = s * 0.14f;
        g.DrawEllipse(pen, m, m, s - 2 * m, s - 2 * m);
        g.DrawLine(pen, s * 0.5f, s * 0.5f, s * 0.5f, m + s * 0.18f);
        g.DrawLine(pen, s * 0.5f, s * 0.5f, s * 0.68f, s * 0.58f);
    }

    private static void DrawStack(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.5f, s * 0.07f));
        var m = s * 0.18f;
        for (var i = 0; i < 3; i++)
        {
            var o = i * s * 0.1f;
            g.DrawRoundedRect(pen, m + o, m + s * 0.28f - o, s * 0.55f, s * 0.38f, s * 0.06f);
        }
    }

    private static void DrawGlyphGear(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.5f, s * 0.08f));
        using var brush = new SolidBrush(c);
        var cx = s * 0.5f;
        var cy = s * 0.5f;
        g.DrawEllipse(pen, cx - s * 0.22f, cy - s * 0.22f, s * 0.44f, s * 0.44f);
        g.FillEllipse(brush, cx - s * 0.08f, cy - s * 0.08f, s * 0.16f, s * 0.16f);
        for (var i = 0; i < 6; i++)
        {
            var a = i * Math.PI / 3;
            var x1 = cx + (float)Math.Cos(a) * s * 0.28f;
            var y1 = cy + (float)Math.Sin(a) * s * 0.28f;
            var x2 = cx + (float)Math.Cos(a) * s * 0.42f;
            var y2 = cy + (float)Math.Sin(a) * s * 0.42f;
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private static void DrawGlyphInfo(Graphics g, int s, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.6f, s * 0.08f));
        using var brush = new SolidBrush(c);
        var m = s * 0.14f;
        g.DrawEllipse(pen, m, m, s - 2 * m, s - 2 * m);
        g.FillEllipse(brush, s * 0.5f - s * 0.05f, m + s * 0.22f, s * 0.1f, s * 0.1f);
        g.DrawLine(pen, s * 0.5f, m + s * 0.4f, s * 0.5f, s - m - s * 0.18f);
    }
}

internal static class GraphicsRoundExt
{
    public static void FillRoundedRect(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
    {
        using var path = RoundPath(x, y, w, h, r);
        g.FillPath(brush, path);
    }

    public static void DrawRoundedRect(this Graphics g, Pen pen, float x, float y, float w, float h, float r)
    {
        using var path = RoundPath(x, y, w, h, r);
        g.DrawPath(pen, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundPath(float x, float y, float w, float h, float r)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        r = Math.Max(1f, Math.Min(r, Math.Min(w, h) / 2f));
        path.AddArc(x, y, r * 2, r * 2, 180, 90);
        path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
        path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        return path;
    }
}
