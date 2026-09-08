// One-shot generator for Assets/app.ico — a flat Fluent-style tomato.
// Usage: dotnet run -- <output.ico>
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

var outDir = args.Length > 0 ? args[0] : ".";
int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };

// stage badge colors (null = plain tomato)
var variants = new Dictionary<string, Color?>
{
    ["app.ico"] = null,
    ["app-short.ico"] = Color.FromRgb(0x4C, 0xAE, 0x60),  // short break: green
    ["app-long.ico"] = Color.FromRgb(0x3B, 0x82, 0xC4),   // long break: blue
    ["app-paused.ico"] = Color.FromRgb(0x8A, 0x8A, 0x8A), // paused: gray
};

var thread = new Thread(() =>
{
    foreach (var (file, badge) in variants)
    {
        var path = Path.Combine(outDir, file);
        // classic BMP entries for small sizes (best shell compatibility), PNG only for 256
        var entries = sizes.Select(s => s >= 256 ? RenderPng(s, badge) : RenderBmpEntry(s, badge)).ToArray();
        WriteIco(path, sizes, entries);
        Console.WriteLine($"Wrote {path} ({new FileInfo(path).Length} bytes, {sizes.Length} sizes)");
    }
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();

static RenderTargetBitmap RenderBitmap(int size, Color? badge)
{
    var visual = new DrawingVisual();
    using (var dc = visual.RenderOpen())
    {
        var detailed = size >= 24; // tiny sizes keep only body + leaf
        dc.PushTransform(new ScaleTransform(size / 100.0, size / 100.0));

        // body: soft vertical gradient for flat-but-not-dead shading
        var body = new LinearGradientBrush(
            Color.FromRgb(0xEF, 0x63, 0x50),
            Color.FromRgb(0xD8, 0x45, 0x2F),
            new Point(0.5, 0), new Point(0.5, 1));
        body.Freeze();
        dc.DrawEllipse(body, null, new Point(50, 58), 39, 35);

        // leaves: four rotated green ellipses fanned around the stem point
        var green = new SolidColorBrush(Color.FromRgb(0x4C, 0xAE, 0x60));
        green.Freeze();
        var stemPoint = new Point(50, 27);
        double[] angles = detailed ? new[] { -64.0, -22, 22, 64 } : new[] { -40.0, 40 };
        foreach (var angle in angles)
        {
            dc.PushTransform(new RotateTransform(angle, stemPoint.X, stemPoint.Y));
            dc.DrawEllipse(green, null, new Point(stemPoint.X, stemPoint.Y + 11), 6.5, 13);
            dc.Pop();
        }

        if (detailed)
        {
            // stem
            dc.DrawRoundedRectangle(green, null, new Rect(47.4, 14, 5.2, 14), 2.6, 2.6);
            // highlight
            var shine = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));
            shine.Freeze();
            dc.PushTransform(new RotateTransform(-30, 34, 46));
            dc.DrawEllipse(shine, null, new Point(34, 46), 9, 5);
            dc.Pop();
        }
        // stage badge: bottom-right dot with a white keyline for contrast
        if (badge is { } badgeColor)
        {
            var badgeBrush = new SolidColorBrush(badgeColor);
            badgeBrush.Freeze();
            var keyline = new Pen(Brushes.White, detailed ? 5 : 8);
            keyline.Freeze();
            var r = detailed ? 17.0 : 22.0;
            dc.DrawEllipse(badgeBrush, keyline, new Point(78, 78), r, r);
        }
        dc.Pop();
    }

    var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
    bmp.Render(visual);
    return bmp;
}

static byte[] RenderPng(int size, Color? badge)
{
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(RenderBitmap(size, badge)));
    using var ms = new MemoryStream();
    encoder.Save(ms);
    return ms.ToArray();
}

// classic ICO entry: BITMAPINFOHEADER + straight-alpha BGRA rows (bottom-up) + empty AND mask
static byte[] RenderBmpEntry(int size, Color? badge)
{
    var source = new FormatConvertedBitmap(RenderBitmap(size, badge), PixelFormats.Bgra32, null, 0);
    var stride = size * 4;
    var pixels = new byte[stride * size];
    source.CopyPixels(pixels, stride, 0);

    var maskStride = (size + 31) / 32 * 4;
    using var ms = new MemoryStream();
    using var w = new BinaryWriter(ms);
    w.Write(40);                    // BITMAPINFOHEADER size
    w.Write(size);
    w.Write(size * 2);              // height doubled: XOR + AND mask
    w.Write((ushort)1); w.Write((ushort)32);
    w.Write(0);                     // BI_RGB
    w.Write(stride * size + maskStride * size);
    w.Write(0); w.Write(0); w.Write(0); w.Write(0);
    for (var y = size - 1; y >= 0; y--)             // bottom-up rows
        w.Write(pixels, y * stride, stride);
    w.Write(new byte[maskStride * size]);           // AND mask: all opaque (alpha rules)
    return ms.ToArray();
}

static void WriteIco(string path, int[] sizes, byte[][] pngs)
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    using var fs = new FileStream(path, FileMode.Create);
    using var w = new BinaryWriter(fs);
    w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
    var offset = 6 + 16 * sizes.Length;
    for (var i = 0; i < sizes.Length; i++)
    {
        w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); // width (0 = 256)
        w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); // height
        w.Write((byte)0); w.Write((byte)0);              // palette, reserved
        w.Write((ushort)1); w.Write((ushort)32);         // planes, bpp
        w.Write(pngs[i].Length);
        w.Write(offset);
        offset += pngs[i].Length;
    }
    foreach (var png in pngs) w.Write(png);
}
