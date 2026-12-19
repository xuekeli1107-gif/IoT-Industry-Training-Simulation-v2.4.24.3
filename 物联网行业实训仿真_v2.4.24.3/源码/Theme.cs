// 新大陆物联网实训仿真系统 · 授权助手 v4
// 设计系统：配色、字体、绘图工具、矢量图标（无外部依赖）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

enum LogLevel { Info, Ok, Warn, Error, Debug }

static class Pal {
  public static readonly Color Bg        = Color.FromArgb(5, 11, 22);
  public static readonly Color PanelBg   = Color.FromArgb(8, 20, 38);
  public static readonly Color Card      = Color.FromArgb(13, 27, 48);
  public static readonly Color DeepBlue  = Color.FromArgb(16, 42, 76);
  public static readonly Color Blue      = Color.FromArgb(22, 136, 255);
  public static readonly Color Cyan      = Color.FromArgb(0, 217, 255);
  public static readonly Color Purple    = Color.FromArgb(145, 70, 255);
  public static readonly Color Green     = Color.FromArgb(32, 230, 160);
  public static readonly Color Orange    = Color.FromArgb(255, 154, 53);
  public static readonly Color Red       = Color.FromArgb(255, 82, 107);
  public static readonly Color Text      = Color.FromArgb(241, 245, 255);
  public static readonly Color Sub       = Color.FromArgb(141, 165, 194);
  public static readonly Color Faint     = Color.FromArgb(96, 120, 150);
  public static readonly Color Border    = Color.FromArgb(27, 53, 85);
  public static readonly Color InputBg   = Color.FromArgb(6, 14, 27);
  public static readonly Color TermBg    = Color.FromArgb(4, 9, 18);

  public const string FontName = "Microsoft YaHei UI";

  static readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();
  public static Font F(float pt, FontStyle style = FontStyle.Regular){
    string k = pt.ToString("0.##") + "|" + (int)style;
    Font f;
    if(!_fonts.TryGetValue(k, out f)){
      f = new Font(FontName, pt, style, GraphicsUnit.Point);
      _fonts[k] = f;
    }
    return f;
  }
  static readonly Dictionary<string, Font> _monos = new Dictionary<string, Font>();
  public static Font Mono(float pt, FontStyle style = FontStyle.Regular){
    string k = pt.ToString("0.##") + "|" + (int)style;
    Font f;
    if(!_monos.TryGetValue(k, out f)){
      f = new Font("Consolas", pt, style, GraphicsUnit.Point);
      _monos[k] = f;
    }
    return f;
  }
  public static Color A(Color c, int alpha){
    if(alpha < 0) alpha = 0;
    if(alpha > 255) alpha = 255;
    return Color.FromArgb(alpha, c.R, c.G, c.B);
  }
  public static Color Mix(Color a, Color b, float t){
    if(t < 0) t = 0;
    if(t > 1) t = 1;
    return Color.FromArgb(
      (int)Math.Round(a.R + (b.R - a.R) * t),
      (int)Math.Round(a.G + (b.G - a.G) * t),
      (int)Math.Round(a.B + (b.B - a.B) * t));
  }
}

static class LogStyle {
  public static string Tag(LogLevel lv){
    switch(lv){
      case LogLevel.Ok: return "OK";
      case LogLevel.Warn: return "WARN";
      case LogLevel.Error: return "ERROR";
      case LogLevel.Debug: return "DEBUG";
      default: return "INFO";
    }
  }
  public static Color ColorOf(LogLevel lv){
    switch(lv){
      case LogLevel.Ok: return Pal.Green;
      case LogLevel.Warn: return Pal.Orange;
      case LogLevel.Error: return Pal.Red;
      case LogLevel.Debug: return Color.FromArgb(180, 150, 255);
      default: return Pal.Cyan;
    }
  }
  public static Color MessageColor(LogLevel lv){
    switch(lv){
      case LogLevel.Ok: return Color.FromArgb(190, 247, 228);
      case LogLevel.Warn: return Color.FromArgb(255, 214, 166);
      case LogLevel.Error: return Color.FromArgb(255, 176, 188);
      case LogLevel.Debug: return Color.FromArgb(214, 198, 255);
      default: return Pal.Text;
    }
  }
}

/// 绘图工具（GDI+）
static class D {
  public static GraphicsPath Round(float x, float y, float w, float h, float r){
    var p = new GraphicsPath();
    if(w <= 0 || h <= 0) return p;
    float d = Math.Min(r * 2f, Math.Min(w, h));
    if(d <= 0.1f){ p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
    p.AddArc(x, y, d, d, 180, 90);
    p.AddArc(x + w - d, y, d, d, 270, 90);
    p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
    p.AddArc(x, y + h - d, d, d, 90, 90);
    p.CloseFigure();
    return p;
  }

  public static void FillRound(Graphics g, RectangleF r, float rad, Color c){
    if(r.Width <= 0 || r.Height <= 0) return;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    using(var path = Round(r.X, r.Y, r.Width, r.Height, rad))
    using(var br = new SolidBrush(c))
      g.FillPath(br, path);
  }

  public static void FillGradRound(Graphics g, RectangleF r, float rad, Color c1, Color c2, float angle){
    if(r.Width <= 0 || r.Height <= 0) return;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var rr = new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
    using(var path = Round(r.X, r.Y, r.Width, r.Height, rad))
    using(var br = new LinearGradientBrush(rr, c1, c2, angle))
      g.FillPath(br, path);
  }

  public static void StrokeRound(Graphics g, RectangleF r, float rad, Color c, float width = 1f){
    if(r.Width <= 0 || r.Height <= 0) return;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    using(var path = Round(r.X, r.Y, r.Width, r.Height, rad))
    using(var pen = new Pen(c, width))
      g.DrawPath(pen, path);
  }

  public static void StrokeRoundGrad(Graphics g, RectangleF r, float rad, Color c1, Color c2, float width, float angle){
    if(r.Width <= 0 || r.Height <= 0) return;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var rr = new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
    using(var path = Round(r.X, r.Y, r.Width, r.Height, rad))
    using(var br = new LinearGradientBrush(rr, c1, c2, angle))
    using(var pen = new Pen(br, width))
      g.DrawPath(pen, path);
  }

  public static void Glow(Graphics g, RectangleF r, float rad, Color c, int spread, int alpha){
    for(int i = spread; i >= 1; i--){
      var rr = new RectangleF(r.X - i, r.Y - i, r.Width + i * 2f, r.Height + i * 2f);
      using(var path = Round(rr.X, rr.Y, rr.Width, rr.Height, rad + i))
      using(var pen = new Pen(Color.FromArgb(Math.Max(1, alpha / i), c.R, c.G, c.B), 1.2f))
        g.DrawPath(pen, path);
    }
  }

  public static void RadialGlow(Graphics g, RectangleF rect, Color center, Color edge){
    if(rect.Width <= 1 || rect.Height <= 1) return;
    using(var path = new GraphicsPath()){
      path.AddEllipse(rect);
      using(var br = new PathGradientBrush(path)){
        br.CenterPoint = new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
        br.CenterColor = center;
        br.SurroundColors = new Color[]{ edge };
        g.FillPath(br, path);
      }
    }
  }

  public static void Text(Graphics g, string s, Font f, Color c, RectangleF r,
      StringAlignment ha = StringAlignment.Near, StringAlignment va = StringAlignment.Center,
      bool wrap = false, bool ellipsis = false){
    if(string.IsNullOrEmpty(s) || r.Width <= 0 || r.Height <= 0) return;
    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    using(var br = new SolidBrush(c))
    using(var sf = new StringFormat()){
      sf.Alignment = ha;
      sf.LineAlignment = va;
      if(wrap){
        sf.FormatFlags = 0;
      } else {
        sf.FormatFlags = StringFormatFlags.NoWrap;
      }
      if(ellipsis) sf.Trimming = StringTrimming.EllipsisCharacter;
      g.DrawString(s, f, br, r, sf);
    }
  }
}

/// 线性矢量图标（24×24 网格，可缩放），不依赖图标字体
static class Ico {
  static PointF[] P(params float[] a){
    var pts = new PointF[a.Length / 2];
    for(int i = 0; i < pts.Length; i++) pts[i] = new PointF(a[i * 2], a[i * 2 + 1]);
    return pts;
  }

  public static void Draw(Graphics g, string kind, RectangleF box, Color color, float stroke = 1.7f){
    if(string.IsNullOrEmpty(kind)) return;
    var st = g.Save();
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    float s = Math.Min(box.Width, box.Height) / 24f;
    g.TranslateTransform(box.X + (box.Width - 24f * s) / 2f, box.Y + (box.Height - 24f * s) / 2f);
    g.ScaleTransform(s, s);
    using(var pen = new Pen(color, stroke))
    using(var br = new SolidBrush(color)){
      pen.StartCap = LineCap.Round;
      pen.EndCap = LineCap.Round;
      pen.LineJoin = LineJoin.Round;
      switch(kind){
        case "home":
          g.DrawLines(pen, P(3, 11, 12, 4, 21, 11));
          g.DrawLines(pen, P(5, 10, 5, 20, 19, 20, 19, 10));
          g.DrawLines(pen, P(10, 20, 10, 14, 14, 14, 14, 20));
          break;
        case "play":
          g.DrawEllipse(pen, 3, 3, 18, 18);
          g.FillPolygon(br, P(10, 8, 16, 12, 10, 16));
          break;
        case "stop":
          g.DrawEllipse(pen, 3, 3, 18, 18);
          g.FillPolygon(br, P(8.5f, 8.5f, 15.5f, 8.5f, 15.5f, 15.5f, 8.5f, 15.5f));
          break;
        case "server":
          using(var p1 = D.Round(4, 4, 16, 6, 1.6f)) g.DrawPath(pen, p1);
          using(var p2 = D.Round(4, 14, 16, 6, 1.6f)) g.DrawPath(pen, p2);
          g.FillEllipse(br, 6.3f, 6.1f, 1.8f, 1.8f);
          g.FillEllipse(br, 9.3f, 6.1f, 1.8f, 1.8f);
          g.FillEllipse(br, 6.3f, 16.1f, 1.8f, 1.8f);
          g.FillEllipse(br, 9.3f, 16.1f, 1.8f, 1.8f);
          g.DrawLine(pen, 13.5f, 7, 17, 7);
          g.DrawLine(pen, 13.5f, 17, 17, 17);
          break;
        case "sliders":
          g.DrawLine(pen, 4, 7, 20, 7);
          g.DrawLine(pen, 4, 12, 20, 12);
          g.DrawLine(pen, 4, 17, 20, 17);
          g.FillEllipse(br, 6.8f, 4.8f, 4.4f, 4.4f);
          g.FillEllipse(br, 12.8f, 9.8f, 4.4f, 4.4f);
          g.FillEllipse(br, 5.8f, 14.8f, 4.4f, 4.4f);
          break;
        case "terminal":
          using(var pt = D.Round(3, 4, 18, 16, 2.2f)) g.DrawPath(pen, pt);
          g.DrawLines(pen, P(7, 9, 10, 12, 7, 15));
          g.DrawLine(pen, 12, 15, 17, 15);
          break;
        case "info":
          g.DrawEllipse(pen, 3, 3, 18, 18);
          g.DrawLine(pen, 12, 11, 12, 17);
          g.FillEllipse(br, 11, 7.2f, 2, 2);
          break;
        case "bolt":
          g.FillPolygon(br, P(13, 2, 5, 13, 11, 13, 10, 22, 19, 10, 13, 10));
          break;
        case "monitor":
          using(var pm = D.Round(3, 4, 18, 12, 1.8f)) g.DrawPath(pen, pm);
          g.DrawLine(pen, 12, 16, 12, 20);
          g.DrawLine(pen, 8, 20, 16, 20);
          break;
        case "shield":
          g.DrawPolygon(pen, P(12, 3, 20, 6.5f, 20, 12.5f, 12, 21, 4, 12.5f, 4, 6.5f));
          g.DrawLines(pen, P(8.5f, 11.5f, 11, 14, 15.5f, 9.5f));
          break;
        case "folder":
          g.DrawLines(pen, P(3, 19, 3, 5, 10, 5, 12, 8, 21, 8, 21, 19, 3, 19));
          break;
        case "refresh":
          g.DrawArc(pen, 4, 4, 16, 16, 30, 270);
          g.DrawLines(pen, P(15.5f, 3.5f, 20.5f, 5.5f, 18, 10));
          break;
        case "search":
          g.DrawEllipse(pen, 4, 4, 12, 12);
          g.DrawLine(pen, 15, 15, 20, 20);
          break;
        case "copy":
          using(var pc = D.Round(8, 8, 12, 12, 1.8f)) g.DrawPath(pen, pc);
          g.DrawLines(pen, P(16, 8, 16, 4, 4, 4, 4, 16, 8, 16));
          break;
        case "download":
          g.DrawLine(pen, 12, 4, 12, 15);
          g.DrawLines(pen, P(8, 11, 12, 15, 16, 11));
          g.DrawLines(pen, P(5, 19, 19, 19));
          break;
        case "trash":
          g.DrawLine(pen, 4, 7, 20, 7);
          g.DrawLines(pen, P(9, 7, 9, 4, 15, 4, 15, 7));
          g.DrawLines(pen, P(7, 7, 8, 20, 16, 20, 17, 7));
          g.DrawLine(pen, 10, 11, 10.5f, 16);
          g.DrawLine(pen, 14, 11, 13.5f, 16);
          break;
        case "check":
          g.DrawEllipse(pen, 3, 3, 18, 18);
          g.DrawLines(pen, P(8, 12, 11, 15, 16, 9));
          break;
        case "warn":
          g.DrawPolygon(pen, P(12, 3, 22, 20, 2, 20));
          g.DrawLine(pen, 12, 9, 12, 14);
          g.FillEllipse(br, 11.1f, 16.2f, 1.8f, 1.8f);
          break;
        case "close":
          g.DrawLine(pen, 6, 6, 18, 18);
          g.DrawLine(pen, 18, 6, 6, 18);
          break;
        case "save":
          using(var ps = D.Round(4, 4, 16, 16, 2f)) g.DrawPath(pen, ps);
          g.DrawLine(pen, 8, 4, 8, 9);
          g.DrawLine(pen, 8, 9, 16, 9);
          g.DrawLine(pen, 16, 9, 16, 4);
          using(var ps2 = D.Round(8, 13, 8, 7, 1f)) g.DrawPath(pen, ps2);
          break;
        case "chip":
          using(var pchip = D.Round(7, 7, 10, 10, 1.5f)) g.DrawPath(pen, pchip);
          g.DrawLine(pen, 10, 3, 10, 7);
          g.DrawLine(pen, 14, 3, 14, 7);
          g.DrawLine(pen, 10, 17, 10, 21);
          g.DrawLine(pen, 14, 17, 14, 21);
          g.DrawLine(pen, 3, 10, 7, 10);
          g.DrawLine(pen, 3, 14, 7, 14);
          g.DrawLine(pen, 17, 10, 21, 10);
          g.DrawLine(pen, 17, 14, 21, 14);
          break;
        case "clock":
          g.DrawEllipse(pen, 3, 3, 18, 18);
          g.DrawLines(pen, P(12, 7, 12, 12, 16, 14));
          break;
        case "file":
          g.DrawLines(pen, P(6, 3, 14, 3, 19, 8, 19, 21, 6, 21, 6, 3));
          g.DrawLines(pen, P(14, 3, 14, 8, 19, 8));
          break;
        case "lock":
          using(var pl = D.Round(5, 11, 14, 9, 1.6f)) g.DrawPath(pen, pl);
          g.DrawArc(pen, 8, 4, 8, 11, 180, 180);
          break;
        case "list":
          g.DrawLine(pen, 8, 7, 20, 7);
          g.DrawLine(pen, 8, 12, 20, 12);
          g.DrawLine(pen, 8, 17, 20, 17);
          g.FillEllipse(br, 4, 6.2f, 1.8f, 1.8f);
          g.FillEllipse(br, 4, 11.2f, 1.8f, 1.8f);
          g.FillEllipse(br, 4, 16.2f, 1.8f, 1.8f);
          break;
        case "user":
          g.DrawEllipse(pen, 8, 4, 8, 8);
          g.DrawArc(pen, 4, 14, 16, 12, 200, 140);
          break;
      }
    }
    g.Restore(st);
  }

  /// 六边形科技 Logo：蓝紫渐变 + 青色芯片纹理
  public static void Logo(Graphics g, RectangleF box, bool withGlow){
    float s = Math.Min(box.Width, box.Height);
    float cx = box.X + box.Width / 2f;
    float cy = box.Y + box.Height / 2f;
    float R = s * 0.44f;
    if(withGlow){
      D.RadialGlow(g, new RectangleF(cx - s * 0.85f, cy - s * 0.85f, s * 1.7f, s * 1.7f),
        Color.FromArgb(74, 60, 120, 255), Color.FromArgb(0, 60, 120, 255));
    }
    var state = g.Save();
    g.SmoothingMode = SmoothingMode.AntiAlias;
    PointF[] hex = new PointF[6];
    for(int i = 0; i < 6; i++){
      double a = Math.PI / 180.0 * (-90 + i * 60);
      hex[i] = new PointF(cx + (float)Math.Cos(a) * R, cy + (float)Math.Sin(a) * R);
    }
    if(withGlow){
      for(int k = 3; k >= 1; k--){
        var pts = new PointF[6];
        for(int i = 0; i < 6; i++){
          double a = Math.PI / 180.0 * (-90 + i * 60);
          float rr = R + k * s * 0.035f;
          pts[i] = new PointF(cx + (float)Math.Cos(a) * rr, cy + (float)Math.Sin(a) * rr);
        }
        using(var pen = new Pen(Color.FromArgb(26 / k + 6, 60, 160, 255), s * 0.03f))
          g.DrawPolygon(pen, pts);
      }
    }
    using(var path = new GraphicsPath()){
      path.AddPolygon(hex);
      using(var br = new LinearGradientBrush(
          new RectangleF(cx - R, cy - R, R * 2, R * 2),
          Color.FromArgb(22, 136, 255), Color.FromArgb(145, 70, 255), 45f))
        g.FillPath(br, path);
      using(var pen = new Pen(Color.FromArgb(170, 120, 235, 255), Math.Max(1.1f, s * 0.016f)))
        g.DrawPath(pen, path);
    }
    float inner = s * 0.36f;
    Ico.Draw(g, "chip", new RectangleF(cx - inner / 2, cy - inner / 2, inner, inner), Color.FromArgb(240, 210, 245, 255), 1.35f);
    g.Restore(state);
  }
}
