// v4 主窗体与业务逻辑（业务逻辑与原版一致，UI 全部重做）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("物联网实训仿真系统 · 授权助手")]
[assembly: AssemblyDescription("本地授权验证 / 后台服务管理")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class Program {
  public static string SoftDir = @"F:\新大陆";
  public static string TracePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "v4-trace.log");
  public static void Trace(string s){
    try{
      if(Environment.GetEnvironmentVariable("XNLAB_TRACE") != "1") return;
      File.AppendAllText(TracePath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n");
    }catch{}
  }
  [STAThread]
  static void Main(string[] args){
    try{ if(Environment.GetEnvironmentVariable("XNLAB_TRACE") == "1") File.Delete(TracePath); }catch{}
    Trace("Main enter");
    try{
      bool interactive = true;
      try{ interactive = Environment.UserInteractive && Process.GetCurrentProcess().SessionId != 0; }catch{ interactive = true; }
      if(!interactive){
        ServiceBase.Run(new XnAuthService());
        return;
      }
      AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
        try{
          string n = new AssemblyName(e.Name).Name + ".dll";
          string p = Path.Combine(SoftDir, n);
          if(File.Exists(p)) return Assembly.LoadFrom(p);
        }catch{}
        return null;
      };
      Application.EnableVisualStyles();
      Application.SetCompatibleTextRenderingDefault(false);
      Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
      Application.ThreadException += (s, e) => { Trace("ThreadException: " + e.Exception); };
      Trace("creating form");
      var form = new AuthForm();
      Trace("form created");
      Application.Run(form);
      Trace("exited");
    }catch(Exception ex){
      Trace("FATAL: " + ex);
      throw;
    }
  }
}

class AuthForm : Form {
  public const string SvcName = "NLEAuthSvc";

  // UI chrome
  BrandBar brandBar;
  Sidebar sidebar;
  PageHost pageHost;
  public OverviewPage overviewPage;
  public SoftwarePage softwarePage;
  public ServicePage servicePage;
  public EnvPage envPage;
  public LogPage logPage;
  public AboutPage aboutPage;

  // shared state
  public InputBox tbDir, tbPort;
  public readonly List<LogEntry> Logs = new List<LogEntry>();
  public readonly List<OpRecord> History = new List<OpRecord>();
  bool _syncing = false;

  // service
  HttpListener listener;
  Thread srvThread;
  volatile bool srvRunning = false;
  MethodInfo encM, decM;
  string loadedDir = "";
  DateTime _tempStart = DateTime.MinValue;
  System.Windows.Forms.Timer timer;

  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

  // ── 只读状态属性 ───────────────────────────────────────────
  public string AppVersion { get { return "V1.0.0"; } }
  public string BuildTimeText {
    get{
      try{ return File.GetLastWriteTime(Application.ExecutablePath).ToString("yyyy-MM-dd HH:mm:ss"); }
      catch{ return "—"; }
    }
  }
  public string Dir { get { return tbDir != null ? tbDir.Text.Trim() : Program.SoftDir; } }
  public string PortText { get { return tbPort != null ? tbPort.Text.Trim() : "8088"; } }
  public int Port {
    get{
      int p;
      if(!int.TryParse(PortText, out p) || p < 1 || p > 65535) p = 8088;
      return p;
    }
  }
  public string CfgPath { get { return Path.Combine(Dir, "NLE.CloudEmulator.exe.config"); } }
  public string CfgBak { get { return CfgPath + ".bak"; } }
  public bool IsTempRunning { get { return srvRunning; } }
  public DateTime TempStartedAt { get { return _tempStart; } }

  public AuthForm(){
    Text = "物联网实训仿真系统 · 授权助手";
    ClientSize = new Size(1300, 860);
    MinimumSize = new Size(1220, 870);
    StartPosition = FormStartPosition.CenterScreen;
    FormBorderStyle = FormBorderStyle.Sizable;
    MaximizeBox = true;
    BackColor = Pal.Bg;
    AutoScaleMode = AutoScaleMode.Dpi;
    Font = Pal.F(9.5f);
    DoubleBuffered = true;
    try{ Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }catch{}

    BuildChrome();

    timer = new System.Windows.Forms.Timer();
    timer.Interval = 800;
    timer.Tick += (s, e) => { RefreshStatus(); };
    timer.Start();

    FormClosing += (s, e) => { try{ StopTempServer(); }catch{} };

    UpdateAdminBadge();
    AddLog(LogLevel.Info, "APP", "授权助手已启动。");
    RefreshStatus();
  }

  void BuildChrome(){
    brandBar = new BrandBar();
    Controls.Add(brandBar);

    sidebar = new Sidebar();
    Controls.Add(sidebar);

    pageHost = new PageHost();
    Controls.Add(pageHost);

    overviewPage = new OverviewPage(this);
    softwarePage = new SoftwarePage(this);
    servicePage = new ServicePage(this);
    envPage = new EnvPage(this);
    logPage = new LogPage(this);
    aboutPage = new AboutPage(this);

    pageHost.AddPage(overviewPage);
    pageHost.AddPage(softwarePage);
    pageHost.AddPage(servicePage);
    pageHost.AddPage(envPage);
    pageHost.AddPage(logPage);
    pageHost.AddPage(aboutPage);

    sidebar.OnSelect = (i) => { Navigate(i); };
    LayoutChrome();
    pageHost.ShowPage(0);
  }

  protected override void OnResize(EventArgs e){
    base.OnResize(e);
    LayoutChrome();
  }
  void LayoutChrome(){
    if(brandBar == null || sidebar == null || pageHost == null) return;
    int w = ClientSize.Width, h = ClientSize.Height;
    brandBar.Bounds = new Rectangle(0, 0, w, 110);
    sidebar.Bounds = new Rectangle(0, 110, 220, h - 110);
    pageHost.Bounds = new Rectangle(220, 110, w - 220, h - 110);
  }

  public void Navigate(int index){
    try{ pageHost.ShowPage(index); sidebar.SetSelected(index); }catch{}
  }

  // ── 输入同步 ───────────────────────────────────────────────
  public void SetDirectory(string text){
    if(text == null) text = "";
    if(_syncing) return;
    _syncing = true;
    try{
      if(tbDir != null && tbDir.Text != text) tbDir.Text = text;
      if(envPage != null) envPage.SetDirSilent(text);
      Program.SoftDir = text.Trim();
    }finally{ _syncing = false; }
    RefreshStatus();
  }
  public void SetPort(string text){
    if(text == null) text = "";
    if(_syncing) return;
    _syncing = true;
    try{
      if(tbPort != null && tbPort.Text != text) tbPort.Text = text;
      if(envPage != null) envPage.SetPortSilent(text);
    }finally{ _syncing = false; }
    RefreshStatus();
  }
  public void BrowseDirectory(){
    using(var d = new FolderBrowserDialog()){
      d.Description = "选择物联网实训仿真系统所在目录";
      try{ if(Directory.Exists(Dir)) d.SelectedPath = Dir; }catch{}
      if(d.ShowDialog(this) == DialogResult.OK){
        SetDirectory(d.SelectedPath);
        AddLog(LogLevel.Info, "APP", "软件目录已选择：" + d.SelectedPath);
      }
    }
  }

  // ── 日志 ──────────────────────────────────────────────────
  LogLevel InferLevel(string s){
    if(s.IndexOf("失败", StringComparison.Ordinal) >= 0
      || s.IndexOf("错误", StringComparison.Ordinal) >= 0
      || s.IndexOf("异常", StringComparison.Ordinal) >= 0
      || s.IndexOf("找不到", StringComparison.Ordinal) >= 0
      || s.IndexOf("需要管理员", StringComparison.Ordinal) >= 0
      || s.IndexOf("无法", StringComparison.Ordinal) >= 0) return LogLevel.Error;
    if(s.IndexOf("已启动", StringComparison.Ordinal) >= 0
      || s.IndexOf("已安装", StringComparison.Ordinal) >= 0
      || s.IndexOf("运行中", StringComparison.Ordinal) >= 0
      || s.IndexOf("已还原", StringComparison.Ordinal) >= 0
      || s.IndexOf("已停止", StringComparison.Ordinal) >= 0
      || s.IndexOf("已备份", StringComparison.Ordinal) >= 0
      || s.IndexOf("已加载", StringComparison.Ordinal) >= 0
      || s.IndexOf("已保存", StringComparison.Ordinal) >= 0
      || s.IndexOf("已导出", StringComparison.Ordinal) >= 0
      || s.IndexOf("已复制", StringComparison.Ordinal) >= 0) return LogLevel.Ok;
    if(s.IndexOf("未运行", StringComparison.Ordinal) >= 0
      || s.IndexOf("未安装", StringComparison.Ordinal) >= 0
      || s.IndexOf("需要修正", StringComparison.Ordinal) >= 0
      || s.IndexOf("无需", StringComparison.Ordinal) >= 0) return LogLevel.Warn;
    return LogLevel.Info;
  }
  public void AddLog(string msg){ AddLog(InferLevel(msg), "APP", msg); }
  public void AddLog(LogLevel lv, string source, string msg){
    if(InvokeRequired){
      try{ BeginInvoke(new Action<LogLevel, string, string>(AddLog), lv, source, msg); }catch{}
      return;
    }
    var e = new LogEntry { Time = DateTime.Now, Level = lv, Source = source, Message = msg };
    Logs.Add(e);
    if(Logs.Count > 2000) Logs.RemoveAt(0);
    if(logPage != null) logPage.OnLogAdded(e);
    if(overviewPage != null) overviewPage.AppendPreview(e);
  }
  public void ClearLogs(){
    Logs.Clear();
    if(logPage != null) logPage.Rebuild();
    if(overviewPage != null) overviewPage.ClearPreview();
  }
  public void RecordOp(string action, string result, bool ok){
    if(InvokeRequired){
      try{ BeginInvoke(new Action<string, string, bool>(RecordOp), action, result, ok); }catch{}
      return;
    }
    History.Add(new OpRecord { Time = DateTime.Now, Action = action, Result = result, Ok = ok });
    if(History.Count > 200) History.RemoveAt(0);
    if(softwarePage != null) softwarePage.RefreshHistory();
  }

  // ── 状态查询 ──────────────────────────────────────────────
  public bool IsAdmin(){
    try{ return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }catch{ return false; }
  }
  public bool ServiceInstalled(){
    try{ using(var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + SvcName)) return k != null; }catch{ return false; }
  }
  ServiceController SvcCtrl(){
    try{ var sc = new ServiceController(SvcName); sc.Refresh(); return sc; }catch{ return null; }
  }
  public bool ServiceRunning(){
    try{ var sc = SvcCtrl(); if(sc == null) return false; return sc.Status == ServiceControllerStatus.Running; }catch{ return false; }
  }
  string RunSc(string args){
    try{
      var psi = new ProcessStartInfo("sc.exe", args);
      psi.UseShellExecute = false; psi.CreateNoWindow = true;
      psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
      var p = Process.Start(psi);
      string o = p.StandardOutput.ReadToEnd();
      string e = p.StandardError.ReadToEnd();
      p.WaitForExit(8000);
      return (o + e).Replace("\r", "").Replace("\n", " ").Trim();
    }catch(Exception ex){ return "sc 执行失败: " + ex.Message; }
  }
  string IniPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "xnlab_auth.ini"); } }
  public void WriteSvcCfg(){
    try{ File.WriteAllText(IniPath, "port=" + Port + "\r\nsoftdir=" + Dir + "\r\n", new UTF8Encoding(false)); }catch{}
  }
  bool ServicePointsToSelf(){
    try{
      using(var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + SvcName)){
        if(k == null) return false;
        string bp = k.GetValue("ImagePath") as string;
        return bp != null && bp.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
      }
    }catch{ return false; }
  }

  void UpdateAdminBadge(){
    try{ if(brandBar != null) brandBar.SetAdmin(IsAdmin()); }catch{}
  }
  public void RefreshStatus(){
    try{
      if(overviewPage != null) overviewPage.UpdateState();
      if(softwarePage != null) softwarePage.UpdateState();
      if(servicePage != null) servicePage.UpdateState();
      if(envPage != null) envPage.UpdateState();
      if(aboutPage != null) aboutPage.UpdateState();
      UpdateAdminBadge();
    }catch{}
  }

  // ══════════════════════════════════════════════════════════
  //  业务逻辑（与原版一致）
  // ══════════════════════════════════════════════════════════
  public void InstallOrStartService(){
    if(!IsAdmin()){
      AddLog(LogLevel.Error, "SVC", "需要管理员权限才能安装服务，请在管理员模式下运行本程序。");
      RecordOp("安装 / 启用后台服务", "权限不足", false);
      return;
    }
    WriteSvcCfg();
    string exe = Application.ExecutablePath;
    if(!ServiceInstalled()){
      string r = RunSc("create " + SvcName + " binPath= \"" + exe + "\" start= auto DisplayName= \"新大陆实训平台授权服务\"");
      AddLog(LogLevel.Info, "SVC", "创建后台服务: " + r);
    } else if(!ServicePointsToSelf()){
      if(ServiceRunning()){
        RunSc("stop " + SvcName);
        try{ var sc0 = SvcCtrl(); if(sc0 != null) sc0.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5)); }catch{}
      }
      string rc = RunSc("config " + SvcName + " binPath= \"" + exe + "\"");
      AddLog(LogLevel.Info, "SVC", "后台服务程序路径已更新: " + rc);
    }
    if(!ServiceRunning()){
      string r2 = RunSc("start " + SvcName);
      AddLog(LogLevel.Info, "SVC", "启动后台服务: " + r2);
      try{ var sc = SvcCtrl(); if(sc != null) sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(5)); }catch{}
    }
    bool ok = ServiceRunning();
    AddLog(ok ? LogLevel.Ok : LogLevel.Error, "SVC", "后台服务状态：" + (ok ? "运行中" : "未运行（查看上方 sc 输出）"));
    RecordOp("安装 / 启用后台服务", ok ? "服务运行中" : "服务未运行", ok);
    RefreshStatus();
  }

  public void UninstallService(){
    if(!IsAdmin()){
      AddLog(LogLevel.Error, "SVC", "需要管理员权限才能卸载服务。");
      RecordOp("卸载后台服务", "权限不足", false);
      return;
    }
    if(ServiceInstalled()){
      RunSc("stop " + SvcName);
      try{ var sc = SvcCtrl(); if(sc != null) sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5)); }catch{}
      string r = RunSc("delete " + SvcName);
      AddLog(LogLevel.Info, "SVC", "卸载后台服务: " + r);
      bool gone = !ServiceInstalled();
      AddLog(gone ? LogLevel.Ok : LogLevel.Error, "SVC", gone ? "后台服务已卸载。" : "后台服务卸载未完成，请查看上方 sc 输出。");
      RecordOp("卸载后台服务", gone ? "已卸载" : "卸载未完成", gone);
    } else {
      AddLog(LogLevel.Warn, "SVC", "后台服务未安装。");
      RecordOp("卸载后台服务", "服务未安装", true);
    }
    RefreshStatus();
  }

  bool LoadDesHelper(){
    Program.SoftDir = Dir;
    string dll = Path.Combine(Dir, "NLE.AuthenticationClient.dll");
    if(!File.Exists(dll)){ AddLog(LogLevel.Error, "APP", "找不到 " + dll); return false; }
    try{
      var asm = Assembly.LoadFrom(dll);
      var t = asm.GetType("NLE.AuthenticationClient.DESHelper");
      encM = t.GetMethod("Encrypt");
      decM = t.GetMethod("Decrypt");
      loadedDir = Dir;
      AddLog(LogLevel.Ok, "APP", "已加载授权客户端加密组件。");
      return encM != null && decM != null;
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "加载加密组件失败: " + e.Message);
      return false;
    }
  }

  public void StartTempServer(){
    if(srvRunning){ AddLog(LogLevel.Warn, "TMP", "临时验证服务已经在运行。"); return; }
    if(loadedDir != Dir && !LoadDesHelper()){ RecordOp("启动临时验证", "加密组件加载失败", false); return; }
    if(encM == null && !LoadDesHelper()){ RecordOp("启动临时验证", "加密组件加载失败", false); return; }
    try{
      listener = new HttpListener();
      listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
      listener.Start();
      srvRunning = true;
      _tempStart = DateTime.Now;
      srvThread = new Thread(ServeLoop);
      srvThread.IsBackground = true;
      srvThread.Start();
      AddLog(LogLevel.Ok, "TMP", "临时验证服务已启动：http://127.0.0.1:" + Port + "/");
      RecordOp("启动临时验证", "监听 127.0.0.1:" + Port, true);
    }catch(Exception e){
      AddLog(LogLevel.Error, "TMP", "启动临时验证服务失败: " + e.Message);
      srvRunning = false;
      RecordOp("启动临时验证", "启动失败", false);
    }
    RefreshStatus();
  }

  public void StopTempServer(){
    if(!srvRunning) return;
    srvRunning = false;
    try{ listener.Stop(); }catch{}
    try{ listener.Close(); }catch{}
    _tempStart = DateTime.MinValue;
    AddLog(LogLevel.Info, "TMP", "临时验证服务已停止。");
    RecordOp("停止临时验证", "已停止", true);
    RefreshStatus();
  }

  void ServeLoop(){
    while(srvRunning){
      HttpListenerContext ctx = null;
      try{ ctx = listener.GetContext(); }catch{ break; }
      try{
        string path = ctx.Request.Url.AbsolutePath;
        if(ctx.Request.HasEntityBody){ using(var r = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding)) r.ReadToEnd(); }
        string tsHdr = ctx.Request.Headers["timestamp"] ?? "";
        string tsPlain = "";
        try{ tsPlain = (string)decM.Invoke(null, new object[] { tsHdr, "20190906" }); }catch{}
        string cap = "";
        try{ cap = (string)encM.Invoke(null, new object[] { "##@##@##" + tsPlain, "09061537" }); }catch{}
        string respJson = "{\"ResultCode\":1,\"ResultMessage\":\"ok\"}";
        string inner = "\"" + respJson.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        string respBody = "";
        try{ respBody = (string)encM.Invoke(null, new object[] { inner, "20190906" }); }catch{}
        ctx.Response.AddHeader("Sign", cap);
        byte[] rb = Encoding.UTF8.GetBytes(respBody);
        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = 200;
        ctx.Response.OutputStream.Write(rb, 0, rb.Length);
        ctx.Response.Close();
        AddLog(LogLevel.Info, "TMP", "应答 " + path);
      }catch(Exception ex){
        AddLog(LogLevel.Error, "TMP", "请求处理异常: " + ex.Message);
        try{ ctx.Response.Abort(); }catch{}
      }
    }
  }

  bool ConfigPointsToLocal(){
    try{
      if(!File.Exists(CfgPath)) return false;
      return File.ReadAllText(CfgPath).IndexOf("127.0.0.1:" + Port, StringComparison.Ordinal) >= 0;
    }catch{ return false; }
  }

  public void PatchConfig(){
    if(!File.Exists(CfgPath)){
      AddLog(LogLevel.Warn, "APP", "找不到配置文件: " + CfgPath);
      return;
    }
    try{
      if(!File.Exists(CfgBak)){
        File.Copy(CfgPath, CfgBak);
        AddLog(LogLevel.Ok, "APP", "已备份原始配置 → " + Path.GetFileName(CfgBak));
      }
      string t = File.ReadAllText(CfgPath);
      t = Regex.Replace(t, "(key=\"ServiceAuthUrl\"\\s+value=\")[^\"]*(\")", "$1http://127.0.0.1:" + Port + "/api/$2");
      File.WriteAllText(CfgPath, t, new UTF8Encoding(false));
      AddLog(LogLevel.Ok, "APP", "配置已指向本地验证服务器（ServiceAuthUrl = http://127.0.0.1:" + Port + "/api/）");
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "修改配置失败: " + e.Message);
    }
  }

  public void RestoreConfig(){
    try{
      if(!File.Exists(CfgBak)){
        AddLog(LogLevel.Warn, "APP", "没有找到原始配置备份: " + CfgBak);
        RecordOp("还原原始配置", "没有备份文件", false);
        return;
      }
      File.Copy(CfgBak, CfgPath, true);
      AddLog(LogLevel.Ok, "APP", "配置已还原为原始内容。");
      RecordOp("还原原始配置", "已还原", true);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "还原配置失败: " + e.Message);
      RecordOp("还原原始配置", "还原失败", false);
    }
  }

  public void StartApp(){
    try{
      if(Process.GetProcessesByName("NLE.CloudEmulator").Length > 0){
        AddLog(LogLevel.Warn, "APP", "软件已在运行。");
        return;
      }
      string exe = Path.Combine(Dir, "NLE.CloudEmulator.exe");
      if(!File.Exists(exe)){
        AddLog(LogLevel.Error, "APP", "找不到 " + exe);
        RecordOp("启动软件", "找不到可执行文件", false);
        return;
      }
      Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Dir });
      AddLog(LogLevel.Ok, "APP", "已启动 物联网实训仿真系统。");
      RecordOp("启动软件", "已启动", true);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "启动软件失败: " + e.Message);
      RecordOp("启动软件", "启动失败", false);
    }
  }

  public void StopApp(){
    try{
      var procs = Process.GetProcessesByName("NLE.CloudEmulator");
      if(procs.Length == 0){ AddLog(LogLevel.Warn, "APP", "软件当前未运行。"); return; }
      foreach(var p in procs){ try{ p.Kill(); }catch{} }
      AddLog(LogLevel.Ok, "APP", "已停止仿真系统。");
      RecordOp("停止软件", "已停止", true);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "停止软件失败: " + e.Message);
      RecordOp("停止软件", "停止失败", false);
    }
  }

  public void OneClick(){
    AddLog(LogLevel.Info, "APP", "开始一键启动（服务 + 软件）。");
    PatchConfig();
    if(!ServiceRunning() || !ServicePointsToSelf()) InstallOrStartService();
    if(!ServiceRunning() && !srvRunning){
      AddLog(LogLevel.Warn, "APP", "后台服务未运行，尝试启用临时验证服务（需保持本窗口开启）。");
      StartTempServer();
    }
    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
    t.Interval = 1500;
    t.Tick += (s, e) => { t.Stop(); t.Dispose(); StartApp(); };
    t.Start();
  }

  public void SaveServiceConfig(){
    WriteSvcCfg();
    AddLog(LogLevel.Ok, "APP", "配置已保存到 xnlab_auth.ini（端口 " + Port + "，目录 " + Dir + "）");
    RecordOp("保存配置", "已写入 xnlab_auth.ini", true);
  }
  public void RestoreDefaultConfig(){
    SetDirectory(@"F:\新大陆");
    SetPort("8088");
    AddLog(LogLevel.Ok, "APP", "已恢复默认配置：软件目录 F:\\新大陆，端口 8088。");
    RecordOp("恢复默认配置", "目录 F:\\新大陆 · 端口 8088", true);
  }

  // ══════════════════════════════════════════════════════════
  //  UI 动作入口（重要操作二次确认）
  // ══════════════════════════════════════════════════════════
  public void UIOneClick(){ OneClick(); }

  public void UIStartApp(){
    string exe = Path.Combine(Dir, "NLE.CloudEmulator.exe");
    if(Process.GetProcessesByName("NLE.CloudEmulator").Length == 0 && !File.Exists(exe)){
      AddLog(LogLevel.Error, "APP", "找不到 " + exe);
      RecordOp("启动软件", "找不到可执行文件", false);
      DarkDialog.Info(this, "无法启动软件", "在软件目录下找不到 NLE.CloudEmulator.exe：\n" + Dir + "\n\n请先在「环境配置」中设置正确的软件目录。");
      return;
    }
    StartApp();
  }

  public void UIStopApp(){
    if(Process.GetProcessesByName("NLE.CloudEmulator").Length == 0){
      AddLog(LogLevel.Warn, "APP", "软件当前未运行，无需停止。");
      DarkDialog.Info(this, "软件未运行", "当前没有正在运行的「物联网实训仿真系统」进程。");
      return;
    }
    if(!DarkDialog.Confirm(this, "停止软件", "将结束正在运行的「物联网实训仿真系统」进程。\n未保存的实训数据可能丢失，确定继续？", true, "停止软件")) return;
    StopApp();
  }

  public void UIRestoreConfig(){
    if(!File.Exists(CfgBak)){
      AddLog(LogLevel.Warn, "APP", "没有找到原始配置备份: " + CfgBak);
      DarkDialog.Info(this, "无法还原", "没有找到原始配置备份：\n" + CfgBak + "\n\n尚未执行过一键启动或配置修改时，不会产生备份。");
      return;
    }
    if(!DarkDialog.Confirm(this, "还原原始配置", "将用备份文件覆盖当前配置：\n" + CfgPath + "\n\n覆盖后配置将不再指向本地验证服务器，确定继续？", true, "还原配置")) return;
    RestoreConfig();
  }

  public void UIInstallService(){
    if(!IsAdmin()){
      AddLog(LogLevel.Error, "SVC", "安装 / 启用后台服务被拒绝：需要管理员权限。");
      RecordOp("安装 / 启用后台服务", "权限不足", false);
      DarkDialog.Info(this, "权限不足", "安装 / 启用后台服务需要管理员权限。\n请以管理员身份重新运行本程序。");
      return;
    }
    if(!DarkDialog.Confirm(this, "安装后台服务", "将创建并启动系统服务「NLEAuthSvc」，并设为自动启动。\n此操作需要管理员权限，确定继续？", false, "安装并启动")) return;
    InstallOrStartService();
  }

  public void UIUninstallService(){
    if(!IsAdmin()){
      AddLog(LogLevel.Error, "SVC", "卸载后台服务被拒绝：需要管理员权限。");
      RecordOp("卸载后台服务", "权限不足", false);
      DarkDialog.Info(this, "权限不足", "卸载后台服务需要管理员权限。\n请以管理员身份重新运行本程序。");
      return;
    }
    if(!ServiceInstalled()){
      AddLog(LogLevel.Warn, "SVC", "后台服务未安装。");
      DarkDialog.Info(this, "服务未安装", "当前没有安装后台服务「NLEAuthSvc」。");
      return;
    }
    if(!DarkDialog.Confirm(this, "卸载后台服务", "将停止并删除系统服务「NLEAuthSvc」。\n卸载后需重新安装才能使用后台授权验证，确定继续？", true, "卸载服务")) return;
    UninstallService();
  }

  public void UIStartTemp(){ StartTempServer(); }
  public void UIStopTemp(){
    if(!srvRunning){ AddLog(LogLevel.Warn, "TMP", "临时验证服务未在运行。"); return; }
    StopTempServer();
  }

  public void UIOpenLogDir(){
    try{
      Process.Start("explorer.exe", Application.StartupPath);
      AddLog(LogLevel.Info, "APP", "已打开日志目录：" + Application.StartupPath);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "打开日志目录失败：" + e.Message);
    }
  }
  public void UIOpenAppDir(){
    try{
      if(!Directory.Exists(Dir)){
        AddLog(LogLevel.Warn, "APP", "软件目录不存在：" + Dir);
        DarkDialog.Info(this, "目录不存在", "软件目录不存在：\n" + Dir);
        return;
      }
      Process.Start("explorer.exe", Dir);
      AddLog(LogLevel.Info, "APP", "已打开软件目录：" + Dir);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "打开软件目录失败：" + e.Message);
    }
  }
  public void UIOpenConfigFile(){
    try{
      if(!File.Exists(CfgPath)){
        AddLog(LogLevel.Warn, "APP", "配置文件不存在：" + CfgPath);
        DarkDialog.Info(this, "配置文件不存在", "配置文件尚未生成：\n" + CfgPath + "\n\n请确认软件目录是否正确。");
        return;
      }
      Process.Start(new ProcessStartInfo(CfgPath) { UseShellExecute = true });
      AddLog(LogLevel.Info, "APP", "已打开配置文件：" + CfgPath);
    }catch(Exception e){
      AddLog(LogLevel.Error, "APP", "打开配置文件失败：" + e.Message);
      DarkDialog.Info(this, "打开失败", e.Message);
    }
  }
  public void UISaveConfig(){
    SaveServiceConfig();
    DarkDialog.Info(this, "配置已保存", "已写入 xnlab_auth.ini：\n端口：" + Port + "\n软件目录：" + Dir);
  }
  public void UIRestoreDefault(){
    if(!DarkDialog.Confirm(this, "恢复默认配置", "将把软件目录恢复为 F:\\新大陆，服务端口恢复为 8088。\n确定继续？", false, "恢复默认")) return;
    RestoreDefaultConfig();
  }
  public void UIRefresh(){
    RefreshStatus();
    AddLog(LogLevel.Debug, "APP", "状态已手动刷新。");
  }
}
