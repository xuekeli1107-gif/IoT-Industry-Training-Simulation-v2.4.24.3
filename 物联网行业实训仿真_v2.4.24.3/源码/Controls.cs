// v4 自绘控件库
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

enum BtnStyle { Primary, Success, Danger, Warning, Cyan, Purple, Outline, Ghost }

/// 自绘文本标签
class SkLabel : Control {
  public Color TextColor = Pal.Text;
  public Font TextFont = Pal.F(9.5f);
  public bool Wrap = false;
  public bool Ellipsis = false;
  public ContentAlignment Align = ContentAlignment.MiddleLeft;

  public SkLabel(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    TabStop = false;
    BackColor = Pal.Card;
    ForeColor = Pal.Text;
  }
  public void Set(string text, Color? color = null){
    Text = text;
    if(color.HasValue) TextColor = color.Value;
    Invalidate();
  }
  protected override void OnTextChanged(EventArgs e){ base.OnTextChanged(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e){
    var g = e.Graphics;
    StringAlignment ha = StringAlignment.Near, va = StringAlignment.Center;
    switch(Align){
      case ContentAlignment.MiddleCenter: ha = StringAlignment.Center; va = StringAlignment.Center; break;
      case ContentAlignment.MiddleRight: ha = StringAlignment.Far; va = StringAlignment.Center; break;
      case ContentAlignment.TopLeft: ha = StringAlignment.Near; va = StringAlignment.Near; break;
      case ContentAlignment.TopCenter: ha = StringAlignment.Center; va = StringAlignment.Near; break;
      default: ha = StringAlignment.Near; va = StringAlignment.Center; break;
    }
    D.Text(g, Text, TextFont, TextColor, new RectangleF(0, 0, Width, Height), ha, va, Wrap, Ellipsis);
  }
}

/// 键值行：左侧灰蓝标签 + 右侧值
class KvRow : Control {
  public string Key = "";
  public string Value = "";
  public Color ValueColor = Pal.Text;
  public float KeyWidth = 116f;
  bool _boldValue = false;

  public KvRow(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    TabStop = false;
    BackColor = Pal.Card;
  }
  public void Set(string key, string value, Color color, bool bold = false){
    Key = key; Value = value; ValueColor = color; _boldValue = bold;
    Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
    var g = e.Graphics;
    D.Text(g, Key, Pal.F(9.5f), Pal.Sub, new RectangleF(0, 0, KeyWidth, Height), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, Value, Pal.F(9.5f, _boldValue ? FontStyle.Bold : FontStyle.Regular), ValueColor,
      new RectangleF(KeyWidth, 0, Width - KeyWidth, Height), StringAlignment.Near, StringAlignment.Center, false, true);
  }
}

/// 圆角按钮：渐变主按钮 / 深色强调按钮 / 描边 / 幽灵
class GradientButton : Control {
  public BtnStyle Style = BtnStyle.Primary;
  public string IconName = null;
  public string SubText = null;
  public float TextSize = 9.8f;
  public float IconSize = 18f;
  public bool BoldText = true;

  bool _hover = false, _down = false;

  public GradientButton(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Card;
    Cursor = Cursors.Hand;
    TabStop = true;
    Height = 40;
  }
  protected override void OnMouseEnter(EventArgs e){ _hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e){ _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e){ if(e.Button == MouseButtons.Left){ _down = true; Invalidate(); } base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e){ _down = false; Invalidate(); base.OnMouseUp(e); }
  protected override void OnEnabledChanged(EventArgs e){ Invalidate(); base.OnEnabledChanged(e); }
  protected override void OnGotFocus(EventArgs e){ Invalidate(); base.OnGotFocus(e); }
  protected override void OnLostFocus(EventArgs e){ Invalidate(); base.OnLostFocus(e); }
  protected override void OnKeyDown(KeyEventArgs e){
    base.OnKeyDown(e);
    if(e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space){ if(Enabled) OnClick(EventArgs.Empty); e.Handled = true; }
  }

  Color AccentOf(BtnStyle s){
    switch(s){
      case BtnStyle.Success: return Pal.Green;
      case BtnStyle.Danger: return Pal.Red;
      case BtnStyle.Warning: return Pal.Orange;
      case BtnStyle.Cyan: return Pal.Cyan;
      case BtnStyle.Purple: return Pal.Purple;
      case BtnStyle.Outline: return Pal.Blue;
      case BtnStyle.Ghost: return Pal.Sub;
      default: return Pal.Blue;
    }
  }

  protected override void OnPaint(PaintEventArgs e){
    if(Width < 6 || Height < 6) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.6f, 0.6f, Width - 1.2f, Height - 1.2f);
    float rad = Math.Min(9f, Height / 4f);

    if(!Enabled){
      D.FillRound(g, r, rad, Color.FromArgb(13, 25, 44));
      D.StrokeRound(g, r, rad, Pal.A(Pal.Border, 160));
      DrawContent(g, r, Pal.Faint, Pal.Faint);
      return;
    }

    bool primary = (Style == BtnStyle.Primary);
    bool ghost = (Style == BtnStyle.Ghost);
    Color accent = AccentOf(Style);
    Color fg, subFg, iconCol;

    if(primary){
      if(_hover) D.Glow(g, r, rad, Color.FromArgb(145, 70, 255), 5, 60);
      Color c1 = _hover ? Color.FromArgb(40, 150, 255) : Color.FromArgb(22, 136, 255);
      Color c2 = _hover ? Color.FromArgb(168, 98, 255) : Color.FromArgb(145, 70, 255);
      if(_down){ c1 = Pal.Mix(c1, Color.Black, 0.22f); c2 = Pal.Mix(c2, Color.Black, 0.22f); }
      D.FillGradRound(g, r, rad, c1, c2, 0f);
      D.StrokeRound(g, r, rad, Color.FromArgb(60, 255, 255, 255), 1f);
      fg = Color.White; subFg = Color.FromArgb(215, 235, 255); iconCol = Color.White;
    } else if(Style == BtnStyle.Purple){
      if(_hover) D.Glow(g, r, rad, Pal.Purple, 5, 55);
      Color c1 = _hover ? Color.FromArgb(162, 92, 255) : Color.FromArgb(145, 70, 255);
      Color c2 = _hover ? Color.FromArgb(46, 150, 255) : Color.FromArgb(22, 136, 255);
      if(_down){ c1 = Pal.Mix(c1, Color.Black, 0.22f); c2 = Pal.Mix(c2, Color.Black, 0.22f); }
      D.FillGradRound(g, r, rad, c1, c2, 0f);
      D.StrokeRound(g, r, rad, Color.FromArgb(55, 255, 255, 255), 1f);
      fg = Color.White; subFg = Color.FromArgb(225, 230, 255); iconCol = Color.White;
    } else if(ghost){
      if(_hover || _down) D.FillRound(g, r, rad, _down ? Pal.DeepBlue : Pal.A(Pal.DeepBlue, 140));
      fg = _hover ? Pal.Text : Pal.Sub; subFg = Pal.Sub; iconCol = _hover ? Pal.Cyan : Pal.Sub;
    } else if(Style == BtnStyle.Outline){
      Color bg = _down ? Pal.A(Pal.Blue, 40) : (_hover ? Pal.A(Pal.Blue, 26) : Pal.A(Pal.Card, 0));
      if(bg.A > 0) D.FillRound(g, r, rad, bg);
      if(_hover) D.Glow(g, r, rad, Pal.Blue, 4, 45);
      D.StrokeRound(g, r, rad, _hover ? Pal.Blue : Pal.Mix(Pal.Border, Pal.Blue, 0.35f), 1.1f);
      fg = Pal.Text; subFg = Pal.Sub; iconCol = Pal.Cyan;
    } else {
      float tint = _down ? 0.30f : (_hover ? 0.24f : 0.14f);
      Color fill = Pal.Mix(Pal.Card, accent, tint);
      if(_hover) D.Glow(g, r, rad, accent, 4, 42);
      D.FillRound(g, r, rad, fill);
      D.StrokeRound(g, r, rad, Pal.Mix(Pal.Border, accent, _hover ? 0.85f : 0.50f), 1.1f);
      fg = Pal.Text; subFg = Pal.Sub; iconCol = accent;
    }

    if(Focused) D.StrokeRound(g, new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), rad - 2f, Pal.A(Pal.Cyan, 120), 1.2f);
    DrawContent(g, r, fg, iconCol, subFg);
  }

  void DrawContent(Graphics g, RectangleF r, Color fg, Color iconCol){ DrawContent(g, r, fg, iconCol, Pal.Sub); }
  void DrawContent(Graphics g, RectangleF r, Color fg, Color iconCol, Color subFg){
    var tf = Pal.F(TextSize, BoldText ? FontStyle.Bold : FontStyle.Regular);
    bool hasIcon = !string.IsNullOrEmpty(IconName);
    bool hasSub = !string.IsNullOrEmpty(SubText);
    float iconW = hasIcon ? IconSize : 0f;
    float gap = hasIcon ? 9f : 0f;

    if(hasSub){
      float x = 18f;
      if(hasIcon){
        Ico.Draw(g, IconName, new RectangleF(x, (Height - IconSize) / 2f, IconSize, IconSize), iconCol, 1.8f);
        x += iconW + gap;
      }
      D.Text(g, Text, tf, fg, new RectangleF(x, Height / 2f - 17f, Width - x - 12f, 22f), StringAlignment.Near, StringAlignment.Center, false, true);
      D.Text(g, SubText, Pal.F(8.2f), subFg, new RectangleF(x, Height / 2f + 4f, Width - x - 12f, 17f), StringAlignment.Near, StringAlignment.Center, false, true);
    } else {
      float tw = g.MeasureString(Text, tf).Width;
      float total = iconW + (hasIcon ? gap : 0f) + tw;
      float x = (Width - total) / 2f;
      if(x < 6f) x = 6f;
      if(hasIcon){
        Ico.Draw(g, IconName, new RectangleF(x, (Height - IconSize) / 2f, IconSize, IconSize), iconCol, 1.8f);
        x += iconW + gap;
      }
      D.Text(g, Text, tf, fg, new RectangleF(x, 0, Math.Max(10f, Width - x - 4f), Height), StringAlignment.Near, StringAlignment.Center, false, true);
    }
  }
}

/// 大操作卡片（软件操作中心用）
class ActionTile : Control {
  public string IconName = "play";
  public string TileTitle = "";
  public string Desc = "";
  public Color Accent = Pal.Blue;
  bool _hover = false, _down = false;

  public ActionTile(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    Cursor = Cursors.Hand;
  }
  protected override void OnMouseEnter(EventArgs e){ _hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e){ _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e){ if(e.Button == MouseButtons.Left){ _down = true; Invalidate(); } base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e){ _down = false; Invalidate(); base.OnMouseUp(e); }

  protected override void OnPaint(PaintEventArgs e){
    if(Width < 40 || Height < 40) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);

    if(_hover) D.Glow(g, r, 12f, Accent, 6, 46);
    Color top = Pal.Mix(Pal.Card, Accent, _hover ? (_down ? 0.24f : 0.20f) : 0.08f);
    Color bottom = Pal.Mix(Pal.Card, Accent, _down ? 0.16f : 0.04f);
    D.FillGradRound(g, r, 12f, top, bottom, 90f);
    D.StrokeRound(g, r, 12f, _hover ? Pal.Mix(Pal.Border, Accent, 0.85f) : Pal.Border, _hover ? 1.4f : 1f);

    float cx = Width / 2f;
    float cy = 56f;
    float rad = 31f;
    if(_hover) D.RadialGlow(g, new RectangleF(cx - rad - 18, cy - rad - 18, (rad + 18) * 2, (rad + 18) * 2),
      Pal.A(Accent, _down ? 70 : 90), Pal.A(Accent, 0));
    using(var br = new LinearGradientBrush(
        new RectangleF(cx - rad, cy - rad, rad * 2, rad * 2),
        Pal.Mix(Accent, Color.White, 0.08f), Pal.Mix(Accent, Color.Black, 0.30f), 45f))
      g.FillEllipse(br, cx - rad, cy - rad, rad * 2, rad * 2);
    using(var ring = new Pen(Pal.A(Accent, 130), 1.6f))
      g.DrawEllipse(ring, cx - rad - 1, cy - rad - 1, rad * 2 + 2, rad * 2 + 2);
    Ico.Draw(g, IconName, new RectangleF(cx - 15, cy - 15, 30, 30), Color.White, 1.9f);

    D.Text(g, TileTitle, Pal.F(12f, FontStyle.Bold), Pal.Text, new RectangleF(8, 94, Width - 16, 26), StringAlignment.Center, StringAlignment.Center);
    D.Text(g, Desc, Pal.F(8.6f), Pal.Sub, new RectangleF(16, 122, Width - 32, 40), StringAlignment.Center, StringAlignment.Near, true);
  }
}

/// 顶部状态卡片
class StatusCard : Control {
  public string IconName = "monitor";
  public string CardTitle = "";
  public string CardValue = "—";
  public string Hint = "";
  public Color Accent = Pal.Blue;
  public Color DotColor = Pal.Sub;

  public StatusCard(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
  }
  public void SetState(string value, string hint, Color dot){
    CardValue = value; Hint = hint; DotColor = dot; Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 40 || Height < 30) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
    Color c1 = Pal.Mix(Pal.Card, Accent, 0.30f);
    Color c2 = Pal.Card;
    D.FillGradRound(g, r, 12f, c1, c2, 35f);
    D.StrokeRound(g, r, 12f, Pal.Mix(Pal.Border, Accent, 0.35f), 1f);

    // 图标块
    var ir = new RectangleF(18, 22, 44, 44);
    D.Glow(g, ir, 12f, Accent, 4, 42);
    D.FillGradRound(g, ir, 12f, Pal.Mix(Accent, Color.White, 0.05f), Pal.Mix(Accent, Pal.Purple, 0.35f), 45f);
    Ico.Draw(g, IconName, new RectangleF(ir.X + 11, ir.Y + 11, 22, 22), Color.White, 1.8f);

    float tx = 74f;
    D.Text(g, CardTitle, Pal.F(9.2f), Pal.Sub, new RectangleF(tx, 18, Width - tx - 12, 18), StringAlignment.Near, StringAlignment.Center, false, true);

    // 大值 + 状态点
    float vy = 38f;
    using(var br = new SolidBrush(DotColor))
      g.FillEllipse(br, tx, vy + 10, 9, 9);
    using(var glowBr = new SolidBrush(Pal.A(DotColor, 55)))
      g.FillEllipse(glowBr, tx - 3, vy + 7, 15, 15);
    using(var br2 = new SolidBrush(DotColor))
      g.FillEllipse(br2, tx, vy + 10, 9, 9);
    D.Text(g, CardValue, Pal.F(15f, FontStyle.Bold), Pal.Text, new RectangleF(tx + 16, vy, Width - tx - 26, 30), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, Hint, Pal.F(8.4f), Pal.Sub, new RectangleF(tx, 72, Width - tx - 14, 18), StringAlignment.Near, StringAlignment.Center, false, true);
  }
}

/// 圆角卡片容器（自带标题与图标）
class CardBox : Panel {
  public string Title = "";
  public string IconName = null;
  public Color Accent = Pal.Cyan;
  public string WatermarkIcon = null;
  public float WatermarkSize = 132f;

  public CardBox(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    Padding = new Padding(20, 50, 20, 18);
  }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 12 || Height < 12) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
    // 底色 + 极轻的顶部提亮（不依赖透明子控件）
    D.FillRound(g, r, 12f, Pal.Card);
    using(var path = D.Round(0.5f, 0.5f, Width - 1f, Math.Min(64f, Height - 1f), 12f)){
      using(var br = new LinearGradientBrush(new RectangleF(0, 0, Width, 64f), Pal.A(Pal.DeepBlue, 130), Pal.A(Pal.Card, 0), 90f))
        g.FillPath(br, path);
    }
    D.StrokeRound(g, r, 12f, Pal.Border, 1f);

    if(!string.IsNullOrEmpty(WatermarkIcon) && Width > WatermarkSize + 80 && Height > WatermarkSize + 60){
      Ico.Draw(g, WatermarkIcon, new RectangleF(Width - WatermarkSize - 16, Height - WatermarkSize - 10, WatermarkSize, WatermarkSize), Pal.A(Accent, 22), 1.2f);
    }

    if(!string.IsNullOrEmpty(Title)){
      float x = 20f;
      if(!string.IsNullOrEmpty(IconName)){
        Ico.Draw(g, IconName, new RectangleF(x, 17f, 18f, 18f), Accent, 1.7f);
        x += 26f;
      }
      D.Text(g, Title, Pal.F(11f, FontStyle.Bold), Pal.Text, new RectangleF(x, 14f, Width - x - 20f, 24f), StringAlignment.Near, StringAlignment.Center, false, true);
    }
  }
}

/// 深色圆角输入框（内嵌无边框 TextBox）
class InputBox : Control {
  public readonly TextBox Inner;
  bool _focus = false;

  public InputBox(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Card;
    Inner = new TextBox();
    Inner.BorderStyle = BorderStyle.None;
    Inner.BackColor = Pal.InputBg;
    Inner.ForeColor = Pal.Text;
    Inner.Font = Pal.F(9.5f);
    Inner.GotFocus += (s, e) => { _focus = true; Invalidate(); };
    Inner.LostFocus += (s, e) => { _focus = false; Invalidate(); };
    Controls.Add(Inner);
    Height = 36;
  }
  public new string Text {
    get { return Inner.Text; }
    set { Inner.Text = value; }
  }
  void LayoutInner(){
    if(Inner == null) return;
    Inner.Location = new Point(12, Math.Max(0, (Height - Inner.PreferredHeight) / 2));
    Inner.Width = Math.Max(10, Width - 24);
  }
  protected override void OnResize(EventArgs e){ base.OnResize(e); LayoutInner(); }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 4 || Height < 4) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
    if(_focus) D.Glow(g, r, 8f, Pal.Blue, 4, 34);
    D.FillRound(g, r, 8f, Pal.InputBg);
    D.StrokeRound(g, r, 8f, _focus ? Pal.Blue : Pal.Border, _focus ? 1.5f : 1f);
  }
}

/// 侧边导航项
class NavItem : Control {
  public string IconName = "home";
  public string Label = "";
  public bool Active = false;
  bool _hover = false;

  public NavItem(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.PanelBg;
    Cursor = Cursors.Hand;
    Height = 46;
  }
  protected override void OnMouseEnter(EventArgs e){ _hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e){ _hover = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 10 || Height < 10) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
    if(Active){
      D.Glow(g, r, 10f, Pal.Purple, 5, 48);
      D.FillGradRound(g, r, 10f, Color.FromArgb(18, 112, 235), Color.FromArgb(126, 62, 245), 0f);
      D.StrokeRound(g, r, 10f, Color.FromArgb(70, 190, 230, 255), 1f);
      Ico.Draw(g, IconName, new RectangleF(18, (Height - 18) / 2f, 18, 18), Color.White, 1.8f);
      D.Text(g, Label, Pal.F(10f, FontStyle.Bold), Color.White, new RectangleF(46, 0, Width - 52, Height), StringAlignment.Near, StringAlignment.Center, false, true);
    } else {
      if(_hover){
        D.FillRound(g, r, 10f, Pal.DeepBlue);
        D.StrokeRound(g, r, 10f, Pal.A(Pal.Blue, 90), 1f);
      }
      Color ic = _hover ? Pal.Cyan : Pal.Sub;
      Color tc = _hover ? Pal.Text : Pal.Sub;
      Ico.Draw(g, IconName, new RectangleF(18, (Height - 18) / 2f, 18, 18), ic, 1.7f);
      D.Text(g, Label, Pal.F(10f), tc, new RectangleF(46, 0, Width - 52, Height), StringAlignment.Near, StringAlignment.Center, false, true);
    }
  }
}

/// 左侧导航栏
class Sidebar : Panel {
  public readonly List<NavItem> Items = new List<NavItem>();
  public Action<int> OnSelect;
  static readonly string[] Labels = { "系统概览", "软件操作", "服务管理", "环境配置", "运行日志", "关于系统" };
  static readonly string[] Icons = { "home", "play", "server", "sliders", "terminal", "info" };

  public Sidebar(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.PanelBg;
    Width = 220;
    for(int i = 0; i < Labels.Length; i++){
      int idx = i;
      var it = new NavItem();
      it.IconName = Icons[i]; it.Label = Labels[i]; it.Active = (i == 0);
      it.Click += (s, e) => { if(OnSelect != null) OnSelect(idx); };
      Items.Add(it);
      Controls.Add(it);
    }
  }
  public void SetSelected(int index){
    for(int i = 0; i < Items.Count; i++){ Items[i].Active = (i == index); Items[i].Invalidate(); }
  }
  protected override void OnResize(EventArgs e){ base.OnResize(e); LayoutItems(); }
  void LayoutItems(){
    int x = 16, w = Math.Max(40, Width - 32), y = 28;
    foreach(var it in Items){
      it.Bounds = new Rectangle(x, y, w, 46);
      y += 54;
    }
  }
  protected override void OnControlAdded(ControlEventArgs e){ base.OnControlAdded(e); LayoutItems(); }

  protected override void OnPaint(PaintEventArgs e){
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    using(var br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
        Color.FromArgb(8, 20, 38), Color.FromArgb(4, 10, 20), 90f))
      g.FillRectangle(br, 0, 0, Width, Height);
    using(var pen = new Pen(Pal.Border, 1f)) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);

    // 底部 IoT 装置装饰插画
    float cx = Width / 2f;
    float cy = Height - 96f;
    D.RadialGlow(g, new RectangleF(cx - 108, cy - 84, 216, 168),
      Color.FromArgb(46, 60, 100, 255), Color.FromArgb(0, 60, 100, 255));
    float R = 44f;
    PointF[] hex = new PointF[6];
    for(int i = 0; i < 6; i++){
      double a = Math.PI / 180.0 * (-90 + i * 60);
      hex[i] = new PointF(cx + (float)Math.Cos(a) * R, cy + (float)Math.Sin(a) * R);
    }
    using(var lgb = new LinearGradientBrush(new RectangleF(cx - R, cy - R, R * 2, R * 2), Pal.Cyan, Pal.Purple, 45f))
    using(var pen = new Pen(lgb, 1.8f)){
      g.DrawPolygon(pen, hex);
      var inner = new PointF[6];
      for(int i = 0; i < 6; i++){
        double a = Math.PI / 180.0 * (-90 + i * 60);
        inner[i] = new PointF(cx + (float)Math.Cos(a) * (R - 9), cy + (float)Math.Sin(a) * (R - 9));
      }
      using(var pen2 = new Pen(Pal.A(Pal.Cyan, 70), 1f)) g.DrawPolygon(pen2, inner);
    }
    Ico.Draw(g, "chip", new RectangleF(cx - 16, cy - 16, 32, 32), Pal.A(Pal.Cyan, 220), 1.6f);
    // 连线节点
    using(var pen = new Pen(Pal.A(Pal.Cyan, 70), 1f)){
      g.DrawLine(pen, cx + R + 4, cy - 18, cx + R + 22, cy - 18);
      g.DrawLine(pen, cx - R - 4, cy + 14, cx - R - 22, cy + 14);
    }
    using(var br = new SolidBrush(Pal.A(Pal.Cyan, 180))){
      g.FillEllipse(br, cx + R + 20, cy - 21, 5, 5);
      g.FillEllipse(br, cx - R - 26, cy + 11, 5, 5);
    }
    D.Text(g, "IoT DEVICE", Pal.F(7.5f, FontStyle.Bold), Pal.A(Pal.Sub, 170),
      new RectangleF(0, (int)(cy + R + 14), Width, 16), StringAlignment.Center, StringAlignment.Center);
    D.Text(g, "LOCAL AUTH · v1.0.0", Pal.F(7f), Pal.A(Pal.Faint, 190),
      new RectangleF(0, (int)(cy + R + 30), Width, 14), StringAlignment.Center, StringAlignment.Center);
  }
}

/// 顶部品牌栏
class BrandBar : Control {
  public bool Admin = true;
  public string Version = "V1.0.0";

  public BrandBar(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    Height = 110;
  }
  public void SetAdmin(bool admin){ if(Admin != admin){ Admin = admin; Invalidate(); } }

  protected override void OnPaint(PaintEventArgs e){
    if(Width < 100 || Height < 20) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    // 深空底色
    using(var bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
        Color.FromArgb(5, 11, 22), Color.FromArgb(8, 20, 38), 0f))
      g.FillRectangle(bg, 0, 0, Width, Height);
    // 左侧品牌光晕
    D.RadialGlow(g, new RectangleF(-120, -90, 520, 300),
      Color.FromArgb(48, 22, 136, 255), Color.FromArgb(0, 22, 136, 255));
    D.RadialGlow(g, new RectangleF(Width - 380, -140, 480, 300),
      Color.FromArgb(26, 145, 70, 255), Color.FromArgb(0, 145, 70, 255));

    // Logo
    Ico.Logo(g, new RectangleF(24, 25, 60, 60), true);

    // 标题组
    D.Text(g, "物联网实训仿真系统", Pal.F(17f, FontStyle.Bold), Pal.Text,
      new RectangleF(98, 16, Width - 460, 34), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, "IoT Training Simulation System", Pal.F(8.6f), Pal.A(Pal.Cyan, 170),
      new RectangleF(100, 49, Width - 460, 16), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, "授权助手 · 本地授权验证 / 后台服务管理", Pal.F(9.2f), Pal.Sub,
      new RectangleF(100, 66, Width - 460, 18), StringAlignment.Near, StringAlignment.Center, false, true);

    // 右侧：管理员徽章 + 版本
    string vtext = Version;
    var vf = Pal.F(8.8f);
    float vw = g.MeasureString(vtext, vf).Width;
    float vx = Width - 24 - vw;
    D.FillRound(g, new RectangleF(vx - 14, (Height - 26) / 2f, 1.2f, 26), 0.6f, Pal.Border);
    D.Text(g, vtext, vf, Pal.Sub, new RectangleF(vx, (Height - 24) / 2f, vw + 4, 24), StringAlignment.Near, StringAlignment.Center, false, true);

    string atext = Admin ? "管理员权限" : "普通权限";
    var af = Pal.F(9f, FontStyle.Bold);
    float aw = g.MeasureString(atext, af).Width;
    float pillW = aw + 46f;
    float pillH = 32f;
    float pillX = vx - 26 - pillW;
    float pillY = (Height - pillH) / 2f;
    Color ac = Admin ? Pal.Green : Pal.Orange;
    D.FillRound(g, new RectangleF(pillX, pillY, pillW, pillH), 16f, Pal.A(ac, 24));
    D.StrokeRound(g, new RectangleF(pillX, pillY, pillW, pillH), 16f, Pal.A(ac, 120), 1f);
    Ico.Draw(g, Admin ? "shield" : "warn", new RectangleF(pillX + 12, pillY + 8, 16, 16), ac, 1.6f);
    D.Text(g, atext, af, ac, new RectangleF(pillX + 34, pillY, pillW - 38, pillH), StringAlignment.Near, StringAlignment.Center, false, true);

    // 底部科技蓝分割线
    using(var line = new LinearGradientBrush(new Rectangle(0, Height - 3, Width, 3),
        Color.FromArgb(0, 22, 136, 255), Color.FromArgb(130, 22, 136, 255), 0f))
      g.FillRectangle(line, 0, Height - 1, Width, 1);
    using(var pen = new Pen(Color.FromArgb(22, 22, 136, 255), 1f))
      g.DrawLine(pen, 0, Height - 2, Width, Height - 2);
  }
}

/// 深色终端日志显示区
class LogView : Panel {
  public readonly RichTextBox Rtb;

  public LogView(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Card;
    Rtb = new RichTextBox();
    Rtb.BorderStyle = BorderStyle.None;
    Rtb.BackColor = Pal.TermBg;
    Rtb.ForeColor = Pal.Text;
    Rtb.Font = Pal.Mono(9.4f);
    Rtb.ReadOnly = true;
    Rtb.WordWrap = false;
    Rtb.DetectUrls = false;
    Rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
    Rtb.ShortcutsEnabled = true;
    Controls.Add(Rtb);
  }
  protected override void OnResize(EventArgs e){
    base.OnResize(e);
    if(Rtb != null) Rtb.Bounds = new Rectangle(14, 12, Math.Max(10, Width - 28), Math.Max(10, Height - 24));
  }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 12 || Height < 12) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
    D.FillRound(g, r, 10f, Pal.TermBg);
    D.StrokeRound(g, r, 10f, Pal.Border, 1f);
  }
}

/// 日志文本着色输出
static class LogRender {
  public static void Append(RichTextBox rtb, LogEntry e, bool preview){
    if(rtb == null || rtb.IsDisposed) return;
    rtb.SelectionStart = rtb.TextLength;
    rtb.SelectionLength = 0;
    rtb.SelectionColor = Color.FromArgb(104, 128, 156);
    rtb.AppendText(e.Time.ToString("HH:mm:ss") + "  ");
    rtb.SelectionColor = LogStyle.ColorOf(e.Level);
    rtb.AppendText(LogStyle.Tag(e.Level).PadRight(5) + "  ");
    rtb.SelectionColor = Color.FromArgb(112, 146, 180);
    rtb.AppendText("[" + e.Source + "]  ");
    rtb.SelectionColor = LogStyle.MessageColor(e.Level);
    rtb.AppendText(e.Message + "\n");
    rtb.SelectionColor = Pal.Text;
  }
  public static string Plain(LogEntry e){
    return e.Time.ToString("HH:mm:ss") + "  " + LogStyle.Tag(e.Level).PadRight(5) + "  [" + e.Source + "]  " + e.Message;
  }
}

/// 筛选胶囊按钮
class ChipButton : Control {
  public bool Active = false;
  bool _hover = false;
  public ChipButton(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    Cursor = Cursors.Hand;
    Height = 30;
  }
  protected override void OnMouseEnter(EventArgs e){ _hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e){ _hover = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 8 || Height < 8) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
    float rad = Height / 2f;
    if(Active){
      D.Glow(g, r, rad, Pal.Purple, 3, 38);
      D.FillGradRound(g, r, rad, Color.FromArgb(22, 136, 255), Color.FromArgb(145, 70, 255), 0f);
      D.StrokeRound(g, r, rad, Color.FromArgb(60, 255, 255, 255), 1f);
      D.Text(g, Text, Pal.F(9f, FontStyle.Bold), Color.White, new RectangleF(0, 0, Width, Height), StringAlignment.Center, StringAlignment.Center);
    } else {
      if(_hover){
        D.FillRound(g, r, rad, Pal.DeepBlue);
        D.StrokeRound(g, r, rad, Pal.A(Pal.Cyan, 100), 1f);
      } else {
        D.FillRound(g, r, rad, Pal.Card);
        D.StrokeRound(g, r, rad, Pal.Border, 1f);
      }
      D.Text(g, Text, Pal.F(9f), _hover ? Pal.Text : Pal.Sub, new RectangleF(0, 0, Width, Height), StringAlignment.Center, StringAlignment.Center);
    }
  }
}

class LogEntry {
  public DateTime Time;
  public LogLevel Level;
  public string Source = "APP";
  public string Message = "";
}

class OpRecord {
  public DateTime Time;
  public string Action = "";
  public string Result = "";
  public bool Ok = true;
}

/// 页面基类：绘制背景网格、标题与副标题
class Page : Panel {
  public string PageTitle = "";
  public string PageSub = "";

  public Page(string title, string sub){
    PageTitle = title; PageSub = sub;
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    Font = Pal.F(9.5f);
  }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 100 || Height < 80) return;
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    // 微弱径向光晕
    D.RadialGlow(g, new RectangleF(Width - 560, -300, 900, 640),
      Color.FromArgb(22, 22, 136, 255), Color.FromArgb(0, 22, 136, 255));
    D.RadialGlow(g, new RectangleF(-280, Height - 380, 720, 560),
      Color.FromArgb(14, 145, 70, 255), Color.FromArgb(0, 145, 70, 255));
    // 细网格
    using(var pen = new Pen(Color.FromArgb(9, 120, 160, 220), 1f)){
      for(int x = 0; x < Width; x += 36) g.DrawLine(pen, x, 0, x, Height);
      for(int y = 0; y < Height; y += 36) g.DrawLine(pen, 0, y, Width, y);
    }
    // 标题
    D.Text(g, PageTitle, Pal.F(20f, FontStyle.Bold), Pal.Text, new RectangleF(24, 10, Width - 48, 36), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, PageSub, Pal.F(9.4f), Pal.Sub, new RectangleF(25, 46, Width - 48, 20), StringAlignment.Near, StringAlignment.Center, false, true);
  }
  public void Relayout(){
    if(IsDisposed) return;
    LayoutPage();
    Invalidate();
  }
  protected virtual void LayoutPage(){}
}

/// 页面宿主：负责切换与滑动过渡
class PageHost : Panel {
  readonly List<Page> _pages = new List<Page>();
  int _current = -1;
  int _animStart = 0;
  readonly Timer _timer;

  public PageHost(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Bg;
    _timer = new Timer();
    _timer.Interval = 15;
    _timer.Tick += (s, e) => OnAnimTick();
  }
  public int CurrentIndex { get { return _current; } }
  public void AddPage(Page p){
    _pages.Add(p);
    Controls.Add(p);
    p.Visible = false;
  }
  public void ShowPage(int index){
    if(index < 0 || index >= _pages.Count) return;
    if(_current == index && _pages[index].Visible) return;
    if(_current >= 0 && _current < _pages.Count) _pages[_current].Visible = false;
    _current = index;
    var p = _pages[index];
    p.Bounds = new Rectangle(18, 0, Width, Height);
    p.Visible = true;
    p.BringToFront();
    p.Relayout();
    _animStart = Environment.TickCount;
    _timer.Stop();
    _timer.Start();
  }
  void OnAnimTick(){
    if(_current < 0) { _timer.Stop(); return; }
    float t = (Environment.TickCount - _animStart) / 150f;
    if(t >= 1f){
      t = 1f;
      _timer.Stop();
    }
    float eased = 1f - (1f - t) * (1f - t);
    int off = (int)Math.Round(18f * (1f - eased));
    var p = _pages[_current];
    if(!p.IsDisposed) p.Bounds = new Rectangle(off, 0, Width, Height);
  }
  protected override void OnResize(EventArgs e){
    base.OnResize(e);
    if(_current >= 0 && _current < _pages.Count){
      var p = _pages[_current];
      p.Bounds = new Rectangle(0, 0, Width, Height);
      p.Relayout();
    }
  }
}

/// 关于页的大 Logo
class LogoView : Control {
  public LogoView(){
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    BackColor = Pal.Card;
  }
  protected override void OnPaint(PaintEventArgs e){
    if(Width < 20 || Height < 20) return;
    var g = e.Graphics;
    Ico.Logo(g, new RectangleF(0, 0, Width, Height), true);
  }
}

/// 深色确认 / 提示对话框
class DarkDialog : Form {
  readonly string _title, _message, _okText;
  readonly bool _isInfo, _danger;
  GradientButton _ok, _cancel;

  DarkDialog(string title, string message, bool info, bool danger, string okText){
    _title = title; _message = message; _isInfo = info; _danger = danger; _okText = okText;
    Text = title;
    FormBorderStyle = FormBorderStyle.None;
    StartPosition = FormStartPosition.CenterParent;
    ShowInTaskbar = false;
    BackColor = Pal.Bg;
    DoubleBuffered = true;
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
      | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    Font = Pal.F(9.5f);
    ClientSize = new Size(520, 250);
    KeyPreview = true;

    _ok = new GradientButton();
    _ok.Text = okText;
    _ok.Style = danger ? BtnStyle.Danger : BtnStyle.Primary;
    _ok.BoldText = true;
    _ok.TextSize = 9.6f;
    _ok.Width = 118; _ok.Height = 40;
    _ok.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
    Controls.Add(_ok);

    if(!info){
      _cancel = new GradientButton();
      _cancel.Text = "取消";
      _cancel.Style = BtnStyle.Outline;
      _cancel.BoldText = false;
      _cancel.Width = 96; _cancel.Height = 40;
      _cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
      Controls.Add(_cancel);
    }
    _ok.Location = new Point(ClientSize.Width - 24 - _ok.Width, ClientSize.Height - 24 - _ok.Height);
    if(_cancel != null) _cancel.Location = new Point(_ok.Left - 12 - _cancel.Width, _ok.Top);
  }

  public static bool Confirm(IWin32Window owner, string title, string message, bool danger = false, string okText = "确认"){
    using(var d = new DarkDialog(title, message, false, danger, okText)){
      return d.ShowDialog(owner) == DialogResult.OK;
    }
  }
  public static void Info(IWin32Window owner, string title, string message, string okText = "知道了"){
    using(var d = new DarkDialog(title, message, true, false, okText)){
      d.ShowDialog(owner);
    }
  }

  protected override void OnKeyDown(KeyEventArgs e){
    base.OnKeyDown(e);
    if(e.KeyCode == Keys.Escape){ DialogResult = DialogResult.Cancel; Close(); }
    else if(e.KeyCode == Keys.Enter){ DialogResult = DialogResult.OK; Close(); }
  }
  protected override void OnPaint(PaintEventArgs e){
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    var r = new RectangleF(0.5f, 0.5f, ClientSize.Width - 1f, ClientSize.Height - 1f);
    Color accent = _danger ? Pal.Red : Pal.Purple;
    D.FillGradRound(g, r, 14f, Color.FromArgb(16, 32, 56), Color.FromArgb(8, 18, 34), 90f);
    D.Glow(g, r, 14f, accent, 5, 36);
    D.StrokeRound(g, r, 14f, Pal.Mix(Pal.Border, accent, 0.55f), 1.2f);

    // 图标
    var ir = new RectangleF(24, 24, 42, 42);
    D.FillGradRound(g, ir, 12f, Pal.Mix(Pal.Card, accent, 0.55f), Pal.Mix(Pal.Card, accent, 0.22f), 45f);
    Ico.Draw(g, _danger ? "warn" : (_isInfo ? "info" : "shield"), new RectangleF(ir.X + 10, ir.Y + 10, 22, 22), Color.White, 1.8f);

    D.Text(g, _title, Pal.F(13f, FontStyle.Bold), Pal.Text, new RectangleF(80, 24, ClientSize.Width - 104, 28), StringAlignment.Near, StringAlignment.Center, false, true);
    D.Text(g, _message, Pal.F(9.6f), Pal.Sub, new RectangleF(80, 60, ClientSize.Width - 104, ClientSize.Height - 60 - 86), StringAlignment.Near, StringAlignment.Near, true);

    using(var pen = new Pen(Pal.A(Pal.Border, 180), 1f))
      g.DrawLine(pen, 24, ClientSize.Height - 72, ClientSize.Width - 24, ClientSize.Height - 72);
  }
}
