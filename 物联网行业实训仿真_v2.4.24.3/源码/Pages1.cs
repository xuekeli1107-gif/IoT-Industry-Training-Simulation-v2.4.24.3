// v4 页面：系统概览 / 软件操作中心 / 授权服务管理
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

static class L {
  public static Rectangle R(float x, float y, float w, float h){
    return new Rectangle((int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(w), (int)Math.Round(h));
  }
}

// ══════════════════════════════════════════════════════════════════
//  页面一：系统概览
// ══════════════════════════════════════════════════════════════════
class OverviewPage : Page {
  readonly AuthForm host;
  StatusCard scSw, scSvc, scAuth;
  CardBox cardSw, cardSvc, cardEnv, cardQuick, cardLog;
  GradientButton btnOne, btnStart, btnStop, btnRestore;
  GradientButton btnInstall, btnUninstall, btnTempStart, btnTempStop;
  GradientButton btnBrowse, btnQuickLogDir, btnQuickAppDir, btnQuickLogs, btnQuickRefresh, btnViewAll;
  InputBox dirInput, portInput;
  SkLabel lblDir, lblPort;
  LogView preview;

  public OverviewPage(AuthForm h) : base("系统概览", "实时监控软件、服务与授权状态") {
    host = h;

    scSw = new StatusCard { IconName = "monitor", CardTitle = "软件运行状态", Accent = Pal.Blue };
    scSvc = new StatusCard { IconName = "server", CardTitle = "后台服务状态", Accent = Pal.Purple };
    scAuth = new StatusCard { IconName = "shield", CardTitle = "授权状态", Accent = Pal.Green };
    Controls.AddRange(new Control[] { scSw, scSvc, scAuth });

    // 软件操作
    cardSw = new CardBox { Title = "软件操作", IconName = "bolt", Accent = Pal.Blue };
    btnOne = new GradientButton { Text = "一键启动（服务 + 软件）", SubText = "自动检测并启动所有组件", Style = BtnStyle.Primary, IconName = "bolt", TextSize = 9.4f, IconSize = 18f };
    btnStart = new GradientButton { Text = "仅启动软件", Style = BtnStyle.Success, IconName = "play" };
    btnStop = new GradientButton { Text = "停止软件", Style = BtnStyle.Warning, IconName = "stop" };
    btnRestore = new GradientButton { Text = "还原原始配置", Style = BtnStyle.Cyan, IconName = "refresh" };
    btnOne.Click += (s, e) => host.UIOneClick();
    btnStart.Click += (s, e) => host.UIStartApp();
    btnStop.Click += (s, e) => host.UIStopApp();
    btnRestore.Click += (s, e) => host.UIRestoreConfig();
    cardSw.Controls.AddRange(new Control[] { btnOne, btnStart, btnStop, btnRestore });
    Controls.Add(cardSw);

    // 授权服务管理
    cardSvc = new CardBox { Title = "授权服务管理", IconName = "shield", Accent = Pal.Purple };
    btnInstall = new GradientButton { Text = "安装 / 启用后台服务", Style = BtnStyle.Primary, IconName = "shield" };
    btnUninstall = new GradientButton { Text = "卸载服务", Style = BtnStyle.Danger, IconName = "trash" };
    btnTempStart = new GradientButton { Text = "启动临时验证", Style = BtnStyle.Success, IconName = "play" };
    btnTempStop = new GradientButton { Text = "停止临时验证", Style = BtnStyle.Warning, IconName = "stop" };
    btnInstall.Click += (s, e) => host.UIInstallService();
    btnUninstall.Click += (s, e) => host.UIUninstallService();
    btnTempStart.Click += (s, e) => host.UIStartTemp();
    btnTempStop.Click += (s, e) => host.UIStopTemp();
    cardSvc.Controls.AddRange(new Control[] { btnInstall, btnUninstall, btnTempStart, btnTempStop });
    Controls.Add(cardSvc);

    // 运行环境配置
    cardEnv = new CardBox { Title = "运行环境配置", IconName = "sliders", Accent = Pal.Cyan };
    lblDir = new SkLabel { Text = "软件目录", TextFont = Pal.F(9.3f), TextColor = Pal.Sub, BackColor = Pal.Card };
    dirInput = new InputBox();
    dirInput.Text = @"F:\新大陆";
    host.tbDir = dirInput;
    dirInput.BackColor = Pal.Card;
    btnBrowse = new GradientButton { Text = "浏览", Style = BtnStyle.Outline, IconName = "folder", TextSize = 9.2f, BoldText = false };
    btnBrowse.Click += (s, e) => { host.BrowseDirectory(); };
    dirInput.Inner.TextChanged += (s, e) => { host.SetDirectory(dirInput.Text); };

    lblPort = new SkLabel { Text = "服务端口", TextFont = Pal.F(9.3f), TextColor = Pal.Sub, BackColor = Pal.Card };
    portInput = new InputBox();
    portInput.Text = "8088";
    host.tbPort = portInput;
    portInput.BackColor = Pal.Card;
    portInput.Inner.TextChanged += (s, e) => { host.SetPort(portInput.Text); };

    cardEnv.Controls.AddRange(new Control[] { lblDir, dirInput, btnBrowse, lblPort, portInput });
    Controls.Add(cardEnv);

    // 快捷工具
    cardQuick = new CardBox { Title = "快捷工具", IconName = "bolt", Accent = Pal.Purple };
    btnQuickLogDir = new GradientButton { Text = "打开日志目录", Style = BtnStyle.Outline, IconName = "folder", TextSize = 9.2f, BoldText = false };
    btnQuickAppDir = new GradientButton { Text = "打开软件目录", Style = BtnStyle.Outline, IconName = "folder", TextSize = 9.2f, BoldText = false };
    btnQuickLogs = new GradientButton { Text = "查看全部日志", Style = BtnStyle.Outline, IconName = "terminal", TextSize = 9.2f, BoldText = false };
    btnQuickRefresh = new GradientButton { Text = "刷新状态", Style = BtnStyle.Outline, IconName = "refresh", TextSize = 9.2f, BoldText = false };
    btnQuickLogDir.Click += (s, e) => host.UIOpenLogDir();
    btnQuickAppDir.Click += (s, e) => host.UIOpenAppDir();
    btnQuickLogs.Click += (s, e) => host.Navigate(4);
    btnQuickRefresh.Click += (s, e) => host.UIRefresh();
    cardQuick.Controls.AddRange(new Control[] { btnQuickLogDir, btnQuickAppDir, btnQuickLogs, btnQuickRefresh });
    Controls.Add(cardQuick);

    // 日志预览
    cardLog = new CardBox { Title = "运行日志", IconName = "terminal", Accent = Pal.Cyan };
    preview = new LogView();
    preview.BackColor = Pal.Card;
    cardLog.Controls.Add(preview);
    btnViewAll = new GradientButton { Text = "查看全部  →", Style = BtnStyle.Ghost, TextSize = 8.8f, BoldText = false, Height = 26 };
    btnViewAll.Click += (s, e) => host.Navigate(4);
    cardLog.Controls.Add(btnViewAll);
    Controls.Add(cardLog);
  }

  public void SetDirSilent(string text){
    if(dirInput.Text != text) dirInput.Text = text;
  }
  public void SetPortSilent(string text){
    if(portInput.Text != text) portInput.Text = text;
  }

  public void AppendPreview(LogEntry e){
    if(preview == null || preview.IsDisposed) return;
    try{
      if(preview.Rtb.TextLength > 24000){
        preview.Rtb.Clear();
        var all = host.Logs;
        int start = Math.Max(0, all.Count - 120);
        for(int i = start; i < all.Count; i++) LogRender.Append(preview.Rtb, all[i], true);
      } else {
        LogRender.Append(preview.Rtb, e, true);
      }
      preview.Rtb.SelectionStart = preview.Rtb.TextLength;
      preview.Rtb.ScrollToCaret();
    }catch{}
  }
  public void ClearPreview(){
    if(preview != null && !preview.IsDisposed) preview.Rtb.Clear();
  }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float y = 84f;
    float gap = 14f;
    float stH = 132f;
    float stW = (cw - gap * 2f) / 3f;
    scSw.Bounds = L.R(pad, y, stW, stH);
    scSvc.Bounds = L.R(pad + stW + gap, y, stW, stH);
    scAuth.Bounds = L.R(pad + (stW + gap) * 2f, y, stW, stH);

    float midY = y + stH + gap;
    float midH = 200f;
    float half = (cw - gap) / 2f;
    cardSw.Bounds = L.R(pad, midY, half, midH);
    cardSvc.Bounds = L.R(pad + half + gap, midY, half, midH);

    // 软件操作 2×2
    float bx = 20f, by = 50f, bgap = 12f;
    float bw = (half - bx * 2f - bgap) / 2f;
    float bh = (midH - by - 18f - bgap) / 2f;
    btnOne.Bounds = L.R(bx, by, bw, bh);
    btnStart.Bounds = L.R(bx + bw + bgap, by, bw, bh);
    btnStop.Bounds = L.R(bx, by + bh + bgap, bw, bh);
    btnRestore.Bounds = L.R(bx + bw + bgap, by + bh + bgap, bw, bh);

    btnInstall.Bounds = L.R(bx, by, bw, bh);
    btnUninstall.Bounds = L.R(bx + bw + bgap, by, bw, bh);
    btnTempStart.Bounds = L.R(bx, by + bh + bgap, bw, bh);
    btnTempStop.Bounds = L.R(bx + bw + bgap, by + bh + bgap, bw, bh);

    float botY = midY + midH + gap;
    float botH = 150f;
    cardEnv.Bounds = L.R(pad, botY, half, botH);
    cardQuick.Bounds = L.R(pad + half + gap, botY, half, botH);

    // 环境配置：两行
    lblDir.Bounds = L.R(20, 52, 66, 32);
    float browseW = 88f;
    btnBrowse.Bounds = L.R(half - 20f - browseW, 52, browseW, 36);
    dirInput.Bounds = L.R(92, 52, half - 20f - browseW - 92 - 8f, 36);
    lblPort.Bounds = L.R(20, 100, 66, 32);
    portInput.Bounds = L.R(92, 100, 112, 36);

    // 快捷工具：2×2
    float qbw = (half - 40f - 12f) / 2f;
    float qbh = 36f;
    btnQuickLogDir.Bounds = L.R(20, 52, qbw, qbh);
    btnQuickAppDir.Bounds = L.R(20 + qbw + 12, 52, qbw, qbh);
    btnQuickLogs.Bounds = L.R(20, 100, qbw, qbh);
    btnQuickRefresh.Bounds = L.R(20 + qbw + 12, 100, qbw, qbh);

    float logY = botY + botH + gap;
    float logH = Height - logY - 18f;
    if(logH < 70f) logH = 70f;
    cardLog.Bounds = L.R(pad, logY, cw, logH);
    btnViewAll.Bounds = L.R(cw - 20f - 118f, 14f, 118f, 26f);
    preview.Bounds = L.R(20, 46, cw - 40f, Math.Max(30f, logH - 46f - 16f));
  }

  public void UpdateState(){
    try{
      var procs = Process.GetProcessesByName("NLE.CloudEmulator");
      if(procs.Length > 0){
        var p = procs[0];
        scSw.SetState("运行中", "PID " + p.Id + " · 实训软件正在运行", Pal.Green);
      } else {
        scSw.SetState("未运行", "点击「一键启动」开始实训", Pal.Sub);
      }

      bool installed = host.ServiceInstalled();
      bool running = host.ServiceRunning();
      if(running) scSvc.SetState("运行中", "后台服务 NLEAuthSvc 正常运行", Pal.Green);
      else if(installed) scSvc.SetState("已安装 · 未运行", "服务已安装，当前处于停止状态", Pal.Orange);
      else scSvc.SetState("未安装", "在「授权服务管理」中安装", Pal.Sub);

      if(host.IsAdmin()) scAuth.SetState("管理员", "管理员权限已激活", Pal.Green);
      else scAuth.SetState("普通权限", "安装 / 卸载服务需要管理员权限", Pal.Orange);
    }catch{}
  }
}

// ══════════════════════════════════════════════════════════════════
//  页面二：软件操作中心
// ══════════════════════════════════════════════════════════════════
class SoftwarePage : Page {
  readonly AuthForm host;
  GradientButton heroBtn;
  ActionTile tileStart, tileStop, tileRestore;
  CardBox cardInfo, cardHist;
  KvRow kvState, kvPid, kvStart, kvUptime;
  LogView histView;
  SkLabel lblHeroHint;

  public SoftwarePage(AuthForm h) : base("软件操作中心", "启动、停止与配置还原；一键启动会自动准备授权服务") {
    host = h;

    heroBtn = new GradientButton { Text = "一键启动（服务 + 软件）", SubText = "自动检测并启动所有组件", Style = BtnStyle.Primary, IconName = "bolt", TextSize = 11.2f, IconSize = 22f };
    heroBtn.Click += (s, e) => host.UIOneClick();
    Controls.Add(heroBtn);

    lblHeroHint = new SkLabel { Text = "后台服务未运行时，会自动启用临时验证服务（需保持本窗口开启）。", TextFont = Pal.F(9f), TextColor = Pal.Sub, BackColor = Pal.Bg };
    Controls.Add(lblHeroHint);

    tileStart = new ActionTile { IconName = "play", TileTitle = "仅启动软件", Desc = "直接启动物联网实训仿真系统，不检查后台服务", Accent = Pal.Green };
    tileStop = new ActionTile { IconName = "stop", TileTitle = "停止软件", Desc = "结束正在运行的仿真系统进程", Accent = Pal.Orange };
    tileRestore = new ActionTile { IconName = "refresh", TileTitle = "还原原始配置", Desc = "将配置恢复为首次修改前备份的原厂内容", Accent = Pal.Cyan };
    tileStart.Click += (s, e) => host.UIStartApp();
    tileStop.Click += (s, e) => host.UIStopApp();
    tileRestore.Click += (s, e) => host.UIRestoreConfig();
    Controls.AddRange(new Control[] { tileStart, tileStop, tileRestore });

    cardInfo = new CardBox { Title = "软件运行信息", IconName = "info", Accent = Pal.Blue, WatermarkIcon = "monitor", WatermarkSize = 150f };
    kvState = new KvRow { KeyWidth = 104f };
    kvPid = new KvRow { KeyWidth = 104f };
    kvStart = new KvRow { KeyWidth = 104f };
    kvUptime = new KvRow { KeyWidth = 104f };
    cardInfo.Controls.AddRange(new Control[] { kvState, kvPid, kvStart, kvUptime });
    Controls.Add(cardInfo);

    cardHist = new CardBox { Title = "操作记录", IconName = "clock", Accent = Pal.Purple };
    histView = new LogView();
    histView.BackColor = Pal.Card;
    cardHist.Controls.Add(histView);
    Controls.Add(cardHist);

    kvState.Set("当前状态", "—", Pal.Sub);
    kvPid.Set("进程 ID", "—", Pal.Sub);
    kvStart.Set("启动时间", "—", Pal.Sub);
    kvUptime.Set("运行时长", "—", Pal.Sub);
  }

  public void RefreshHistory(){
    if(histView == null || histView.IsDisposed) return;
    var rtb = histView.Rtb;
    rtb.Clear();
    if(host.History.Count == 0){
      rtb.SelectionColor = Pal.Faint;
      rtb.AppendText("暂无操作记录。启动 / 停止 / 配置相关操作会记录在这里。\n");
      return;
    }
    for(int i = host.History.Count - 1; i >= 0; i--){
      var r = host.History[i];
      rtb.SelectionStart = rtb.TextLength;
      rtb.SelectionColor = Color.FromArgb(104, 128, 156);
      rtb.AppendText(r.Time.ToString("HH:mm:ss") + "  ");
      rtb.SelectionColor = r.Ok ? Pal.Text : Pal.Red;
      rtb.AppendText(r.Action + "  ");
      rtb.SelectionColor = r.Ok ? Pal.Green : Pal.Red;
      rtb.AppendText(r.Result + "\n");
    }
    rtb.SelectionStart = rtb.TextLength;
    rtb.ScrollToCaret();
  }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float top = 84f;
    heroBtn.Bounds = L.R(pad, top, 430, 72);
    lblHeroHint.Bounds = L.R(pad + 448, top + 16, Math.Max(100f, cw - 448 - 4), 40);

    float tilesY = top + 72 + 20;
    float gap = 16f;
    float tileW = (cw - gap * 2f) / 3f;
    float tileH = 186f;
    tileStart.Bounds = L.R(pad, tilesY, tileW, tileH);
    tileStop.Bounds = L.R(pad + tileW + gap, tilesY, tileW, tileH);
    tileRestore.Bounds = L.R(pad + (tileW + gap) * 2f, tilesY, tileW, tileH);

    float botY = tilesY + tileH + 16f;
    float botH = Height - botY - 18f;
    if(botH < 120f) botH = 120f;
    float half = (cw - gap) / 2f;
    cardInfo.Bounds = L.R(pad, botY, half, botH);
    cardHist.Bounds = L.R(pad + half + gap, botY, half, botH);

    int rowY = 58;
    kvState.Bounds = L.R(20, rowY, half - 40f, 30);
    kvPid.Bounds = L.R(20, rowY + 42, half - 40f, 30);
    kvStart.Bounds = L.R(20, rowY + 84, half - 40f, 30);
    kvUptime.Bounds = L.R(20, rowY + 126, half - 40f, 30);

    histView.Bounds = L.R(20, 46, half - 40f, Math.Max(40f, botH - 46f - 16f));
  }

  public void UpdateState(){
    try{
      var procs = Process.GetProcessesByName("NLE.CloudEmulator");
      if(procs.Length > 0){
        var p = procs[0];
        kvState.Set("当前状态", "运行中", Pal.Green, true);
        kvPid.Set("进程 ID", p.Id.ToString(), Pal.Text);
        string stText = "—";
        TimeSpan up = TimeSpan.Zero;
        bool haveTime = false;
        try{ var st = p.StartTime; stText = st.ToString("yyyy-MM-dd HH:mm:ss"); up = DateTime.Now - st; haveTime = true; }catch{}
        kvStart.Set("启动时间", stText, Pal.Text);
        string upStr = "—";
        if(haveTime){
          if(up.TotalDays >= 1) upStr = ((int)up.TotalDays) + " 天 " + up.ToString(@"hh\:mm\:ss");
          else upStr = up.ToString(@"hh\:mm\:ss");
        }
        kvUptime.Set("运行时长", upStr, Pal.Cyan, true);
      } else {
        kvState.Set("当前状态", "未运行", Pal.Sub, true);
        kvPid.Set("进程 ID", "—", Pal.Faint);
        kvStart.Set("启动时间", "—", Pal.Faint);
        kvUptime.Set("运行时长", "—", Pal.Faint);
      }
    }catch{}
  }
}

// ══════════════════════════════════════════════════════════════════
//  页面三：授权服务管理
// ══════════════════════════════════════════════════════════════════
class ServicePage : Page {
  readonly AuthForm host;
  CardBox cardBack, cardTemp, cardNote;
  KvRow kvSvcName, kvSvcRun, kvSvcStartType, kvSvcPath;
  KvRow kvTempState, kvTempResult, kvTempStart, kvTempValid;
  GradientButton btnInstall, btnUninstall, btnTempStart, btnTempStop;
  SkLabel note1, note2, note3, svcNote, tmpNote;

  public ServicePage(AuthForm h) : base("授权服务管理", "后台服务的安装、运行状态与临时验证服务") {
    host = h;

    cardBack = new CardBox { Title = "后台服务管理", IconName = "server", Accent = Pal.Purple, WatermarkIcon = "server", WatermarkSize = 140f };
    kvSvcName = new KvRow { KeyWidth = 104f };
    kvSvcRun = new KvRow { KeyWidth = 104f };
    kvSvcStartType = new KvRow { KeyWidth = 104f };
    kvSvcPath = new KvRow { KeyWidth = 104f };
    btnInstall = new GradientButton { Text = "安装 / 启用后台服务", Style = BtnStyle.Primary, IconName = "shield" };
    btnUninstall = new GradientButton { Text = "卸载服务", Style = BtnStyle.Danger, IconName = "trash" };
    btnInstall.Click += (s, e) => host.UIInstallService();
    btnUninstall.Click += (s, e) => host.UIUninstallService();
    svcNote = new SkLabel { Text = "安装后服务随系统自启，关闭本窗口不影响授权验证。", TextFont = Pal.F(8.6f), TextColor = Pal.Faint, BackColor = Pal.Card };
    cardBack.Controls.AddRange(new Control[] { kvSvcName, kvSvcRun, kvSvcStartType, kvSvcPath, btnInstall, btnUninstall, svcNote });
    Controls.Add(cardBack);

    cardTemp = new CardBox { Title = "临时授权验证", IconName = "terminal", Accent = Pal.Cyan, WatermarkIcon = "shield", WatermarkSize = 140f };
    kvTempState = new KvRow { KeyWidth = 104f };
    kvTempResult = new KvRow { KeyWidth = 104f };
    kvTempStart = new KvRow { KeyWidth = 104f };
    kvTempValid = new KvRow { KeyWidth = 104f };
    btnTempStart = new GradientButton { Text = "启动临时验证", Style = BtnStyle.Success, IconName = "play" };
    btnTempStop = new GradientButton { Text = "停止临时验证", Style = BtnStyle.Warning, IconName = "stop" };
    btnTempStart.Click += (s, e) => host.UIStartTemp();
    btnTempStop.Click += (s, e) => host.UIStopTemp();
    tmpNote = new SkLabel { Text = "临时验证仅在本窗口开启期间有效，关闭窗口会自动停止。", TextFont = Pal.F(8.6f), TextColor = Pal.Faint, BackColor = Pal.Card };
    cardTemp.Controls.AddRange(new Control[] { kvTempState, kvTempResult, kvTempStart, kvTempValid, btnTempStart, btnTempStop, tmpNote });
    Controls.Add(cardTemp);

    cardNote = new CardBox { Title = "服务说明", IconName = "info", Accent = Pal.Cyan };
    note1 = new SkLabel { TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Card };
    note2 = new SkLabel { TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Card };
    note3 = new SkLabel { TextFont = Pal.F(9.2f), TextColor = Pal.Sub, BackColor = Pal.Card };
    note1.Text = "•  后台服务（NLEAuthSvc）安装后随系统自启，关闭本窗口不影响授权验证。";
    note2.Text = "•  安装 / 卸载后台服务需要管理员权限；服务程序路径指向当前运行的授权助手。";
    note3.Text = "•  临时验证监听 127.0.0.1:端口，仅在本窗口开启期间有效；关闭窗口会自动停止。";
    cardNote.Controls.AddRange(new Control[] { note1, note2, note3 });
    Controls.Add(cardNote);

    kvSvcName.Set("服务名称", "NLEAuthSvc", Pal.Text);
    kvSvcRun.Set("运行状态", "—", Pal.Sub);
    kvSvcStartType.Set("启动类型", "—", Pal.Sub);
    kvSvcPath.Set("安装路径", "—", Pal.Sub);
    kvTempState.Set("当前状态", "—", Pal.Sub);
    kvTempResult.Set("验证结果", "—", Pal.Sub);
    kvTempStart.Set("开始时间", "—", Pal.Sub);
    kvTempValid.Set("有效时间", "—", Pal.Sub);
  }

  protected override void LayoutPage(){
    if(Width < 400 || Height < 300) return;
    float pad = 24f;
    float cw = Width - pad * 2f;
    float top = 84f;
    float gap = 16f;
    float noteH = 138f;
    float cardH = Height - top - noteH - gap - 18f;
    if(cardH < 300f) cardH = 300f;
    float half = (cw - gap) / 2f;
    cardBack.Bounds = L.R(pad, top, half, cardH);
    cardTemp.Bounds = L.R(pad + half + gap, top, half, cardH);
    cardNote.Bounds = L.R(pad, top + cardH + gap, cw, noteH);

    int rowY = 58, step = 38;
    float btnY = Math.Max(rowY + step * 4 + 16, cardH - 156f);
    float noteY = cardH - 42f;
    kvSvcName.Bounds = L.R(20, rowY, half - 40f, 30);
    kvSvcRun.Bounds = L.R(20, rowY + step, half - 40f, 30);
    kvSvcStartType.Bounds = L.R(20, rowY + step * 2, half - 40f, 30);
    kvSvcPath.Bounds = L.R(20, rowY + step * 3, half - 40f, 30);
    btnInstall.Bounds = L.R(20, btnY, 208, 44);
    btnUninstall.Bounds = L.R(20 + 208 + 12, btnY, 132, 44);
    svcNote.Bounds = L.R(20, noteY, half - 40f, 22);

    kvTempState.Bounds = L.R(20, rowY, half - 40f, 30);
    kvTempResult.Bounds = L.R(20, rowY + step, half - 40f, 30);
    kvTempStart.Bounds = L.R(20, rowY + step * 2, half - 40f, 30);
    kvTempValid.Bounds = L.R(20, rowY + step * 3, half - 40f, 30);
    btnTempStart.Bounds = L.R(20, btnY, 164, 44);
    btnTempStop.Bounds = L.R(20 + 164 + 12, btnY, 164, 44);
    tmpNote.Bounds = L.R(20, noteY, half - 40f, 22);

    note1.Bounds = L.R(20, 46, cw - 40f, 24);
    note2.Bounds = L.R(20, 72, cw - 40f, 24);
    note3.Bounds = L.R(20, 98, cw - 40f, 24);
  }

  public void UpdateState(){
    try{
      bool installed = host.ServiceInstalled();
      bool running = host.ServiceRunning();
      kvSvcName.Set("服务名称", AuthForm.SvcName, Pal.Text);

      if(running) kvSvcRun.Set("运行状态", "运行中", Pal.Green, true);
      else if(installed) kvSvcRun.Set("运行状态", "已安装 · 未运行", Pal.Orange, true);
      else kvSvcRun.Set("运行状态", "未安装", Pal.Sub, true);

      string startType = "—";
      string path = "—";
      try{
        using(var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + AuthForm.SvcName)){
          if(k != null){
            object st = k.GetValue("Start");
            if(st != null){
              int sv = Convert.ToInt32(st);
              if(sv == 2) startType = "自动";
              else if(sv == 3) startType = "手动";
              else if(sv == 4) startType = "禁用";
              else startType = "未知 (" + sv + ")";
            }
            object ip = k.GetValue("ImagePath");
            if(ip != null) path = ip.ToString().Trim('"');
          }
        }
      }catch{}
      kvSvcStartType.Set("启动类型", startType, startType == "—" ? Pal.Faint : Pal.Text);
      kvSvcPath.Set("安装路径", path, path == "—" ? Pal.Faint : Pal.Sub);

      if(host.IsTempRunning){
        kvTempState.Set("当前状态", "运行中", Pal.Green, true);
        kvTempResult.Set("验证结果", "监听 127.0.0.1:" + host.Port, Pal.Cyan);
        kvTempStart.Set("开始时间", host.TempStartedAt == DateTime.MinValue ? "—" : host.TempStartedAt.ToString("yyyy-MM-dd HH:mm:ss"), Pal.Text);
        kvTempValid.Set("有效时间", "窗口关闭前有效", Pal.Sub);
      } else {
        kvTempState.Set("当前状态", "未运行", Pal.Sub, true);
        kvTempResult.Set("验证结果", "未启动", Pal.Faint);
        kvTempStart.Set("开始时间", "—", Pal.Faint);
        kvTempValid.Set("有效时间", "—", Pal.Faint);
      }
    }catch{}
  }
}
