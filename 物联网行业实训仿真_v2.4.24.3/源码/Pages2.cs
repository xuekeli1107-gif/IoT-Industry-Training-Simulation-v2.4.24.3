// v4 页面：环境配置 / 运行日志 / 关于系统
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Text;
using System.Windows.Forms;

// ══════════════════════════════════════════════════════════════════
//  页面四：环境配置
// ══════════════════════════════════════════════════════════════════
class EnvPage : Page {
  readonly AuthForm host;
  CardBox cardDir, cardPort, cardCfg;
  InputBox envDir, envPort;
  GradientButton btnBrowse, btnOpenCfg, btnSave, btnRestoreDefault;
  KvRow kvDirValid, kvDirCfg, kvDirCfgInfo;
  KvRow kvPortValid, kvPortOcc;
  KvRow kvCfgPath, kvCfgTime, kvCfgSize, kvCfgState;
  SkLabel lblDir, lblPort, lblPortDefault, lblDirNote, lblPortNote, lblCfgNote;

  public EnvPage(AuthForm h) : base("运行环境配置", "软件目录、服务端口与配置文件的实时检查") {
    host = h;

    // 左：软件目录设置
    cardDir = new CardBox { Title = "软件目录设置", IconName = "folder", Accent = Pal.Cyan };
    lblDir = new SkLabel { Text = "软件目录", TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Card };
    envDir = new InputBox();
    envDir.BackColor = Pal.Card;
    envDir.Text = host.Dir;
    envDir.Inner.TextChanged += (s, e) => { host.SetDirectory(envDir.Text); };
    btnBrowse = new GradientButton { Text = "浏览", Style = BtnStyle.Outline, IconName = "folder", TextSize = 9.2f, BoldText = false };
    btnBrowse.Click += (s, e) => host.BrowseDirectory();
    kvDirValid = new KvRow { KeyWidth = 104f };
    kvDirCfg = new KvRow { KeyWidth = 104f };
    kvDirCfgInfo = new KvRow { KeyWidth = 104f };
    lblDirNote = new SkLabel { Text = "目录用于定位 NLE.CloudEmulator.exe、加密组件及配置文件。", TextFont = Pal.F(8.5f), TextColor = Pal.Faint, BackColor = Pal.Card };
    cardDir.Controls.AddRange(new Control[] { lblDir, envDir, btnBrowse, kvDirValid, kvDirCfg, kvDirCfgInfo, lblDirNote });
    Controls.Add(cardDir);

    // 右：服务端口设置
    cardPort = new CardBox { Title = "服务端口设置", IconName = "server", Accent = Pal.Purple };
    lblPort = new SkLabel { Text = "服务端口", TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Card };
    envPort = new InputBox();
    envPort.BackColor = Pal.Card;
    envPort.Text = host.PortText;
    envPort.Inner.TextChanged += (s, e) => { host.SetPort(envPort.Text); };
    lblPortDefault = new SkLabel { Text = "默认端口：8088", TextFont = Pal.F(8.8f), TextColor = Pal.Faint, BackColor = Pal.Card };
    kvPortValid = new KvRow { KeyWidth = 104f };
    kvPortOcc = new KvRow { KeyWidth = 104f };
    lblPortNote = new SkLabel { Text = "修改端口后需点击「保存配置」写入 xnlab_auth.ini；后台服务或临时验证重新启动后才会使用新端口。", TextFont = Pal.F(8.5f), TextColor = Pal.Faint, BackColor = Pal.Card, Wrap = true };
    cardPort.Controls.AddRange(new Control[] { lblPort, envPort, lblPortDefault, kvPortValid, kvPortOcc, lblPortNote });
    Controls.Add(cardPort);

    // 下：配置文件信息
    cardCfg = new CardBox { Title = "配置文件信息", IconName = "file", Accent = Pal.Cyan };
    kvCfgPath = new KvRow { KeyWidth = 104f };
    kvCfgTime = new KvRow { KeyWidth = 104f };
    kvCfgSize = new KvRow { KeyWidth = 104f };
    kvCfgState = new KvRow { KeyWidth = 104f };
    btnOpenCfg = new GradientButton { Text = "打开配置文件", Style = BtnStyle.Outline, IconName = "file", TextSize = 9.2f, BoldText = false };
    btnSave = new GradientButton { Text = "保存配置", Style = BtnStyle.Primary, IconName = "save", TextSize = 9.2f };
    btnRestoreDefault = new GradientButton { Text = "恢复默认配置", Style = BtnStyle.Warning, IconName = "refresh", TextSize = 9.2f, BoldText = false };
    btnOpenCfg.Click += (s, e) => host.UIOpenConfigFile();
    btnSave.Click += (s, e) => host.UISaveConfig();
    btnRestoreDefault.Click += (s, e) => host.UIRestoreDefault();
    lblCfgNote = new SkLabel { Text = "配置文件为 NLE.CloudEmulator.exe.config。一键启动或修改配置时，ServiceAuthUrl 会被改写为 http://127.0.0.1:端口/api/ 并将原文件备份为 .bak；「还原原始配置」会用备份覆盖。", TextFont = Pal.F(8.6f), TextColor = Pal.Faint, BackColor = Pal.Card, Wrap = true };
    cardCfg.Controls.AddRange(new Control[] { kvCfgPath, kvCfgTime, kvCfgSize, kvCfgState, btnOpenCfg, btnSave, btnRestoreDefault, lblCfgNote });
    Controls.Add(cardCfg);

    kvDirValid.Set("目录有效性", "—", Pal.Sub);
    kvDirCfg.Set("配置文件", "—", Pal.Sub);
    kvDirCfgInfo.Set("文件信息", "—", Pal.Sub);
    kvPortValid.Set("端口有效性", "—", Pal.Sub);
    kvPortOcc.Set("占用状态", "—", Pal.Sub);
    kvCfgPath.Set("配置文件路径", "—", Pal.Sub);
    kvCfgTime.Set("修改时间", "—", Pal.Sub);
    kvCfgSize.Set("文件大小", "—", Pal.Sub);
    kvCfgState.Set("文件状态", "—", Pal.Sub);
  }

  public void SetDirSilent(string text){ if(envDir.Text != text) envDir.Text = text; }
  public void SetPortSilent(string text){ if(envPort.Text != text) envPort.Text = text; }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float gap = 16f;
    float top = 84f;
    float topH = 300f;
    float half = (cw - gap) / 2f;
    cardDir.Bounds = L.R(pad, top, half, topH);
    cardPort.Bounds = L.R(pad + half + gap, top, half, topH);

    float bottomY = top + topH + gap;
    float bottomH = Height - bottomY - 18f;
    if(bottomH < 200f) bottomH = 200f;
    cardCfg.Bounds = L.R(pad, bottomY, cw, bottomH);

    // 软件目录卡
    lblDir.Bounds = L.R(20, 54, 80, 22);
    float bw = 88f;
    btnBrowse.Bounds = L.R(half - 20f - bw, 78, bw, 36);
    envDir.Bounds = L.R(20, 78, half - 20f - bw - 20f - 8f, 36);
    kvDirValid.Bounds = L.R(20, 126, half - 40f, 28);
    kvDirCfg.Bounds = L.R(20, 160, half - 40f, 28);
    kvDirCfgInfo.Bounds = L.R(20, 194, half - 40f, 28);
    lblDirNote.Bounds = L.R(20, 232, half - 40f, 40);

    // 端口卡
    lblPort.Bounds = L.R(20, 54, 80, 22);
    envPort.Bounds = L.R(20, 78, 130, 36);
    lblPortDefault.Bounds = L.R(164, 84, 200, 24);
    kvPortValid.Bounds = L.R(20, 126, half - 40f, 28);
    kvPortOcc.Bounds = L.R(20, 160, half - 40f, 28);
    lblPortNote.Bounds = L.R(20, 200, half - 40f, 56);

    // 配置文件卡
    int rowY = 56, step = 34;
    kvCfgPath.Bounds = L.R(20, rowY, cw - 40f, 28);
    kvCfgTime.Bounds = L.R(20, rowY + step, cw - 40f, 28);
    kvCfgSize.Bounds = L.R(20, rowY + step * 2, cw - 40f, 28);
    kvCfgState.Bounds = L.R(20, rowY + step * 3, cw - 40f, 28);
    int by = rowY + step * 4 + 10;
    btnOpenCfg.Bounds = L.R(20, by, 164, 40);
    btnSave.Bounds = L.R(20 + 164 + 12, by, 132, 40);
    btnRestoreDefault.Bounds = L.R(20 + 164 + 12 + 132 + 12, by, 162, 40);
    lblCfgNote.Bounds = L.R(20, by + 56, cw - 40f, Math.Max(20f, bottomH - by - 56 - 14));
  }

  public void UpdateState(){
    try{
      string dir = host.Dir;
      string cfg = host.CfgPath;
      bool dirOk = Directory.Exists(dir);
      bool cfgOk = File.Exists(cfg);

      kvDirValid.Set("目录有效性", dirOk ? "有效 · 目录存在" : "无效 · 目录不存在", dirOk ? Pal.Green : Pal.Red, true);
      kvDirCfg.Set("配置文件", cfg, Pal.Sub);
      if(cfgOk){
        long len = 0; DateTime mt = DateTime.MinValue;
        try{ var fi = new FileInfo(cfg); len = fi.Length; mt = fi.LastWriteTime; }catch{}
        kvDirCfgInfo.Set("文件信息", "存在 · " + FormatSize(len) + " · 修改于 " + mt.ToString("MM-dd HH:mm"), Pal.Cyan);
      } else {
        kvDirCfgInfo.Set("文件信息", "尚未生成（软件首次运行后创建）", Pal.Faint);
      }

      string pt = host.PortText;
      int pv;
      bool pvOk = int.TryParse(pt, out pv) && pv >= 1 && pv <= 65535;
      kvPortValid.Set("端口有效性", pvOk ? "有效 · " + pv : "无效（需为 1–65535 的整数）", pvOk ? Pal.Green : Pal.Red, true);

      bool occupied = false;
      if(pvOk){
        try{
          var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
          for(int i = 0; i < listeners.Length; i++){ if(listeners[i].Port == pv){ occupied = true; break; } }
        }catch{}
      }
      if(!pvOk) kvPortOcc.Set("占用状态", "无法检测", Pal.Faint);
      else if(host.IsTempRunning && pv == host.Port) kvPortOcc.Set("占用状态", "本程序临时验证占用", Pal.Cyan, true);
      else if(occupied) kvPortOcc.Set("占用状态", "被其他进程占用", Pal.Orange, true);
      else kvPortOcc.Set("占用状态", "空闲", Pal.Green, true);

      kvCfgPath.Set("配置文件路径", cfg, Pal.Sub);
      if(cfgOk){
        try{
          var fi = new FileInfo(cfg);
          kvCfgTime.Set("修改时间", fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"), Pal.Text);
          kvCfgSize.Set("文件大小", FormatSize(fi.Length), Pal.Text);
        }catch{}
        kvCfgState.Set("文件状态", "存在", Pal.Green, true);
      } else {
        kvCfgTime.Set("修改时间", "—", Pal.Faint);
        kvCfgSize.Set("文件大小", "—", Pal.Faint);
        kvCfgState.Set("文件状态", "不存在", Pal.Orange, true);
      }
    }catch{}
  }

  static string FormatSize(long bytes){
    if(bytes < 1024) return bytes + " B";
    if(bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
    return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
  }
}

// ══════════════════════════════════════════════════════════════════
//  页面五：运行日志
// ══════════════════════════════════════════════════════════════════
class LogPage : Page {
  readonly AuthForm host;
  ChipButton[] chips;
  GradientButton btnClear, btnCopy, btnExport;
  InputBox search;
  SkLabel lblSearch, lblCount;
  LogView view;
  int _filter = 0;
  string _query = "";

  static readonly string[] FilterNames = { "全部", "信息", "警告", "错误", "调试" };

  public LogPage(AuthForm h) : base("系统运行日志", "实时日志 · 分类筛选 · 搜索 · 复制 · 导出") {
    host = h;
    chips = new ChipButton[FilterNames.Length];
    for(int i = 0; i < chips.Length; i++){
      int idx = i;
      var c = new ChipButton { Text = FilterNames[i], Active = (i == 0) };
      c.Click += (s, e) => { _filter = idx; for(int k = 0; k < chips.Length; k++){ chips[k].Active = (k == idx); chips[k].Invalidate(); } Rebuild(); };
      chips[i] = c;
      Controls.Add(c);
    }

    btnClear = new GradientButton { Text = "清空日志", Style = BtnStyle.Danger, IconName = "trash", TextSize = 9f, BoldText = false };
    btnCopy = new GradientButton { Text = "复制日志", Style = BtnStyle.Outline, IconName = "copy", TextSize = 9f, BoldText = false };
    btnExport = new GradientButton { Text = "导出日志", Style = BtnStyle.Primary, IconName = "download", TextSize = 9f };
    btnClear.Click += (s, e) => ClearAll();
    btnCopy.Click += (s, e) => CopyVisible();
    btnExport.Click += (s, e) => ExportVisible();
    Controls.AddRange(new Control[] { btnClear, btnCopy, btnExport });

    lblSearch = new SkLabel { Text = "搜索", TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Bg };
    search = new InputBox();
    search.BackColor = Pal.Bg;
    search.Inner.TextChanged += (s, e) => { _query = (search.Text ?? "").Trim(); Rebuild(); };
    lblCount = new SkLabel { TextFont = Pal.F(9f), TextColor = Pal.Sub, BackColor = Pal.Bg, Align = ContentAlignment.MiddleRight };
    Controls.AddRange(new Control[] { lblSearch, search, lblCount });

    view = new LogView();
    view.BackColor = Pal.Bg;
    Controls.Add(view);
  }

  bool Matches(LogEntry e){
    if(!string.IsNullOrEmpty(_query)){
      string q = _query.ToLowerInvariant();
      bool hit = (e.Message ?? "").ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) >= 0
        || (e.Source ?? "").ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) >= 0
        || LogStyle.Tag(e.Level).ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) >= 0;
      if(!hit) return false;
    }
    switch(_filter){
      case 1: return e.Level == LogLevel.Info || e.Level == LogLevel.Ok;
      case 2: return e.Level == LogLevel.Warn;
      case 3: return e.Level == LogLevel.Error;
      case 4: return e.Level == LogLevel.Debug;
      default: return true;
    }
  }

  public void Rebuild(){
    if(view == null || view.IsDisposed) return;
    var rtb = view.Rtb;
    rtb.Clear();
    int shown = 0;
    var logs = host.Logs;
    for(int i = 0; i < logs.Count; i++){
      if(!Matches(logs[i])) continue;
      LogRender.Append(rtb, logs[i], false);
      shown++;
    }
    rtb.SelectionStart = rtb.TextLength;
    rtb.SelectionLength = 0;
    rtb.ScrollToCaret();
    UpdateCount(shown);
  }

  void UpdateCount(int shown){
    string t = "共 " + host.Logs.Count + " 条日志";
    if(shown != host.Logs.Count) t += " · 当前显示 " + shown + " 条";
    lblCount.Set(t, Pal.Sub);
  }

  public void OnLogAdded(LogEntry e){
    if(view == null || view.IsDisposed) return;
    if(Matches(e)){
      LogRender.Append(view.Rtb, e, false);
      view.Rtb.SelectionStart = view.Rtb.TextLength;
      view.Rtb.SelectionLength = 0;
      view.Rtb.ScrollToCaret();
    }
    int shown = 0;
    var logs = host.Logs;
    for(int i = 0; i < logs.Count; i++) if(Matches(logs[i])) shown++;
    UpdateCount(shown);
  }

  void ClearAll(){
    if(host.Logs.Count == 0) return;
    host.ClearLogs();
  }

  IEnumerable<LogEntry> VisibleEntries(){
    var list = new List<LogEntry>();
    var logs = host.Logs;
    for(int i = 0; i < logs.Count; i++) if(Matches(logs[i])) list.Add(logs[i]);
    return list;
  }

  void CopyVisible(){
    var sb = new StringBuilder();
    int n = 0;
    foreach(var e in VisibleEntries()){ sb.AppendLine(LogRender.Plain(e)); n++; }
    if(n == 0){ DarkDialog.Info(FindForm(), "复制日志", "当前筛选条件下没有日志可复制。"); return; }
    try{
      Clipboard.SetText(sb.ToString());
      host.AddLog(LogLevel.Ok, "APP", "已复制 " + n + " 条日志到剪贴板");
    }catch(Exception ex){
      DarkDialog.Info(FindForm(), "复制失败", "无法写入剪贴板：" + ex.Message);
    }
  }

  void ExportVisible(){
    var entries = VisibleEntries();
    int n = 0;
    var sb = new StringBuilder();
    foreach(var e in entries){ sb.AppendLine(LogRender.Plain(e)); n++; }
    if(n == 0){ DarkDialog.Info(FindForm(), "导出日志", "当前筛选条件下没有日志可导出。"); return; }
    using(var dlg = new SaveFileDialog()){
      dlg.Title = "导出运行日志";
      dlg.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
      dlg.FileName = "XnLabAuthHelper-log-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
      if(dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
      try{
        File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        host.AddLog(LogLevel.Ok, "APP", "日志已导出：" + dlg.FileName);
        DarkDialog.Info(FindForm(), "导出成功", "已导出 " + n + " 条日志：\n" + dlg.FileName);
      }catch(Exception ex){
        host.AddLog(LogLevel.Error, "APP", "导出日志失败：" + ex.Message);
        DarkDialog.Info(FindForm(), "导出失败", ex.Message);
      }
    }
  }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float top = 84f;

    float x = pad;
    for(int i = 0; i < chips.Length; i++){
      float w = (i == 0) ? 58f : 58f;
      chips[i].Bounds = L.R(x, top, w, 30);
      x += w + 8f;
    }

    float bw = 100f, bg = 10f;
    float rx = pad + cw;
    rx -= bw; btnExport.Bounds = L.R(rx, top - 1, bw, 32);
    rx -= bw + bg; btnCopy.Bounds = L.R(rx, top - 1, bw, 32);
    rx -= 108 + bg; btnClear.Bounds = L.R(rx, top - 1, 108, 32);

    float row2 = top + 46f;
    lblSearch.Bounds = L.R(pad, row2, 40, 36);
    search.Bounds = L.R(pad + 44, row2, 320, 36);
    lblCount.Bounds = L.R(pad + 44 + 320 + 16, row2, cw - 44 - 320 - 16, 36);

    float logY = row2 + 36 + 14;
    float logH = Height - logY - 18f;
    if(logH < 100f) logH = 100f;
    view.Bounds = L.R(pad, logY, cw, logH);
  }
}

// ══════════════════════════════════════════════════════════════════
//  页面六：关于系统
// ══════════════════════════════════════════════════════════════════
class AboutPage : Page {
  readonly AuthForm host;
  CardBox cardBrand, cardTech;
  LogoView logo;
  SkLabel lblName, lblSub, lblDesc, lblCopy;
  KvRow kvVersion, kvBuild, kvLang, kvUi, kvPlatform, kvFramework;

  public AboutPage(AuthForm h) : base("关于系统", "物联网实训仿真系统 · 授权助手") {
    host = h;

    cardBrand = new CardBox { Title = "", Accent = Pal.Cyan };
    logo = new LogoView();
    cardBrand.Controls.Add(logo);

    lblName = new SkLabel { Text = "物联网实训仿真系统", TextFont = Pal.F(20f, FontStyle.Bold), TextColor = Pal.Text, BackColor = Pal.Card };
    lblSub = new SkLabel { Text = "授权助手 · 本地授权验证", TextFont = Pal.F(11f, FontStyle.Bold), TextColor = Pal.Cyan, BackColor = Pal.Card };
    lblDesc = new SkLabel {
      Text = "本软件用于物联网实训仿真系统的本地授权验证、后台服务管理与运行控制：一键准备授权服务并启动实训软件，管理后台服务 NLEAuthSvc 与临时验证服务，修改软件目录与服务端口，还原原始配置，并记录每一步运行日志。",
      TextFont = Pal.F(9.5f), TextColor = Pal.Sub, BackColor = Pal.Card, Wrap = true
    };
    cardBrand.Controls.AddRange(new Control[] { lblName, lblSub, lblDesc });
    Controls.Add(cardBrand);

    cardTech = new CardBox { Title = "技术信息", IconName = "info", Accent = Pal.Cyan };
    kvVersion = new KvRow { KeyWidth = 118f };
    kvBuild = new KvRow { KeyWidth = 118f };
    kvLang = new KvRow { KeyWidth = 118f };
    kvUi = new KvRow { KeyWidth = 118f };
    kvFramework = new KvRow { KeyWidth = 118f };
    kvPlatform = new KvRow { KeyWidth = 118f };
    cardTech.Controls.AddRange(new Control[] { kvVersion, kvBuild, kvLang, kvUi, kvFramework, kvPlatform });
    Controls.Add(cardTech);

    lblCopy = new SkLabel { Text = "© 2026 新大陆物联网实训仿真系统 · 授权助手  |  保留所有权利", TextFont = Pal.F(8.6f), TextColor = Pal.Faint, BackColor = Pal.Bg, Align = ContentAlignment.MiddleCenter };
    Controls.Add(lblCopy);

    kvVersion.Set("当前版本", host.AppVersion, Pal.Text, true);
    kvBuild.Set("构建时间", host.BuildTimeText, Pal.Sub);
    kvLang.Set("开发语言", "C# · .NET Framework 4.0", Pal.Sub);
    kvUi.Set("UI 开发框架", "Windows Forms · GDI+ 全自绘", Pal.Sub);
    kvFramework.Set("运行环境", ".NET Framework 4.x · Windows", Pal.Sub);
    kvPlatform.Set("界面风格", "深色工业科技风 · 蓝紫渐变", Pal.Sub);
  }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float top = 84f;
    float brandH = 236f;
    cardBrand.Bounds = L.R(pad, top, cw, brandH);

    float techY = top + brandH + 16f;
    float techH = Height - techY - 56f;
    if(techH < 220f) techH = 220f;
    cardTech.Bounds = L.R(pad, techY, cw, techH);

    logo.Bounds = L.R(38, 38, 88, 88);
    lblName.Bounds = L.R(148, 34, cw - 190f, 44);
    lblSub.Bounds = L.R(150, 80, cw - 190f, 28);
    lblDesc.Bounds = L.R(150, 116, cw - 196f, 96);

    int rowY = 58, step = 38;
    kvVersion.Bounds = L.R(20, rowY, cw - 40f, 30);
    kvBuild.Bounds = L.R(20, rowY + step, cw - 40f, 30);
    kvLang.Bounds = L.R(20, rowY + step * 2, cw - 40f, 30);
    kvUi.Bounds = L.R(20, rowY + step * 3, cw - 40f, 30);
    kvFramework.Bounds = L.R(20, rowY + step * 4, cw - 40f, 30);
    kvPlatform.Bounds = L.R(20, rowY + step * 5, cw - 40f, 30);

    lblCopy.Bounds = L.R(pad, Height - 40f, cw, 24);
  }

  public void UpdateState(){
    kvBuild.Set("构建时间", host.BuildTimeText, Pal.Sub);
  }
}
