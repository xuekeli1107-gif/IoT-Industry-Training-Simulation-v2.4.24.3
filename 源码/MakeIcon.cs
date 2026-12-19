// 生成应用图标：六边形蓝紫渐变 + 深色圆角底板，输出多尺寸 app.ico
// 用法：编译后运行，参数为输出目录（默认当前目录）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class IconGen {
  static int Main(string[] args){
    string outDir = args.Length > 0 ? args[0] : ".";
    int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
    var datas = new List<byte[]>();
    foreach(int sz in sizes){
      using(var bmp = Render(sz)){
        datas.Add(sz >= 256 ? ToPng(bmp) : ToDib(bmp));
        bmp.Save(Path.Combine(outDir, "app-icon-" + sz + ".png"), ImageFormat.Png);
      }
    }
    WriteIco(Path.Combine(outDir, "app.ico"), sizes, datas);
    Console.WriteLine("app.ico written");
    return 0;
  }

  static Bitmap Render(int sz){
    var bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb);
    using(var g = Graphics.FromImage(bmp)){
      g.Clear(Color.Transparent);
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.PixelOffsetMode = PixelOffsetMode.HighQuality;
      float m = Math.Max(0.5f, sz * 0.018f);
      var tile = new RectangleF(m, m, sz - 2 * m, sz - 2 * m);
      float rad = sz * 0.22f;

      // 底板渐变
      using(var path = D.Round(tile.X, tile.Y, tile.Width, tile.Height, rad)){
        using(var br = new LinearGradientBrush(tile, Color.FromArgb(18, 46, 86), Color.FromArgb(5, 11, 22), 55f))
          g.FillPath(br, path);
        // 内部光晕
        var state = g.Save();
        g.SetClip(path);
        D.RadialGlow(g, new RectangleF(tile.X - tile.Width * 0.3f, tile.Y - tile.Height * 0.35f, tile.Width * 1.3f, tile.Height * 1.3f),
          Color.FromArgb(70, 22, 136, 255), Color.FromArgb(0, 22, 136, 255));
        D.RadialGlow(g, new RectangleF(tile.X + tile.Width * 0.25f, tile.Y + tile.Height * 0.35f, tile.Width * 1.1f, tile.Height * 1.1f),
          Color.FromArgb(48, 145, 70, 255), Color.FromArgb(0, 145, 70, 255));
        g.Restore(state);
      }
      using(var pen = new Pen(Color.FromArgb(190, 42, 84, 138), Math.Max(1f, sz * 0.025f)))
      using(var path = D.Round(tile.X, tile.Y, tile.Width, tile.Height, rad))
        g.DrawPath(pen, path);

      if(sz >= 64){
        float box = sz * 0.74f;
        Ico.Logo(g, new RectangleF((sz - box) / 2f, (sz - box) / 2f, box, box), sz >= 128);
      } else {
        DrawSimplified(g, sz);
      }
    }
    return bmp;
  }

  static void DrawSimplified(Graphics g, int sz){
    float cx = sz / 2f, cy = sz / 2f;
    float R = sz * 0.315f;
    var hex = new PointF[6];
    for(int i = 0; i < 6; i++){
      double a = Math.PI / 180.0 * (-90 + i * 60);
      hex[i] = new PointF(cx + (float)Math.Cos(a) * R, cy + (float)Math.Sin(a) * R);
    }
    var bounds = new RectangleF(cx - R, cy - R, R * 2, R * 2);
    using(var br = new LinearGradientBrush(bounds, Color.FromArgb(28, 146, 255), Color.FromArgb(154, 80, 255), 45f))
      g.FillPolygon(br, hex);
    using(var pen = new Pen(Color.FromArgb(210, 160, 230, 255), Math.Max(1f, sz * 0.035f)))
      g.DrawPolygon(pen, hex);

    if(sz <= 24){
      // 小尺寸：白色对勾，最易辨认
      float w = Math.Max(1.4f, sz * 0.085f);
      using(var pen = new Pen(Color.White, w)){
        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
        g.DrawLines(pen, new PointF[]{
          new PointF(cx - R * 0.42f, cy + R * 0.02f),
          new PointF(cx - R * 0.10f, cy + R * 0.32f),
          new PointF(cx + R * 0.46f, cy - R * 0.32f)
        });
      }
    } else {
      // 32–48：简化芯片图案（粗线），呼应大图标的 chip
      float half = sz * 0.095f;
      float w = Math.Max(1.2f, sz * 0.05f);
      using(var pen = new Pen(Color.FromArgb(245, 235, 248, 255), w)){
        pen.LineJoin = LineJoin.Round;
        using(var p = D.Round(cx - half, cy - half, half * 2, half * 2, sz * 0.04f))
          g.DrawPath(pen, p);
        float pin = sz * 0.055f;
        g.DrawLine(pen, cx - half * 0.45f, cy - half - pin, cx - half * 0.45f, cy - half);
        g.DrawLine(pen, cx + half * 0.45f, cy - half - pin, cx + half * 0.45f, cy - half);
        g.DrawLine(pen, cx - half * 0.45f, cy + half, cx - half * 0.45f, cy + half + pin);
        g.DrawLine(pen, cx + half * 0.45f, cy + half, cx + half * 0.45f, cy + half + pin);
        g.DrawLine(pen, cx - half - pin, cy, cx - half, cy);
        g.DrawLine(pen, cx + half, cy, cx + half + pin, cy);
      }
    }
  }

  static byte[] ToPng(Bitmap bmp){
    using(var ms = new MemoryStream()){
      bmp.Save(ms, ImageFormat.Png);
      return ms.ToArray();
    }
  }

  // 32bpp BITMAPINFOHEADER + 自底向上 BGRA 像素 + AND 掩码
  static byte[] ToDib(Bitmap bmp){
    int w = bmp.Width, h = bmp.Height;
    int maskStride = ((w + 31) / 32) * 4;
    using(var ms = new MemoryStream())
    using(var bw = new BinaryWriter(ms)){
      bw.Write((int)40);
      bw.Write(w);
      bw.Write(h * 2);
      bw.Write((short)1);
      bw.Write((short)32);
      bw.Write(0);
      bw.Write(w * h * 4 + maskStride * h);
      bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
      for(int y = h - 1; y >= 0; y--){
        for(int x = 0; x < w; x++){
          Color c = bmp.GetPixel(x, y);
          bw.Write(c.B); bw.Write(c.G); bw.Write(c.R); bw.Write(c.A);
        }
      }
      for(int y = h - 1; y >= 0; y--){
        var row = new byte[maskStride];
        for(int x = 0; x < w; x++){
          Color c = bmp.GetPixel(x, y);
          if(c.A < 128) row[x / 8] |= (byte)(1 << (7 - (x % 8)));
        }
        bw.Write(row);
      }
      return ms.ToArray();
    }
  }

  static void WriteIco(string path, int[] sizes, List<byte[]> datas){
    int count = sizes.Length;
    int offset = 6 + count * 16;
    using(var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
    using(var bw = new BinaryWriter(fs)){
      bw.Write((short)0);
      bw.Write((short)1);
      bw.Write((short)count);
      for(int i = 0; i < count; i++){
        int sz = sizes[i];
        bw.Write((byte)(sz >= 256 ? 0 : sz));
        bw.Write((byte)(sz >= 256 ? 0 : sz));
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((short)1);
        bw.Write((short)32);
        bw.Write(datas[i].Length);
        bw.Write(offset);
        offset += datas[i].Length;
      }
      for(int i = 0; i < count; i++) bw.Write(datas[i]);
    }
  }
}
