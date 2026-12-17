using System;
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
using Microsoft.Win32;
using System.Threading;
using System.Windows.Forms;

static class Program {
  public static string SoftDir = @"F:\新大陆";
  [STAThread]
  static void Main(){
    bool interactive = true;
    try{ interactive = Environment.UserInteractive && Process.GetCurrentProcess().SessionId != 0; }catch{ interactive = true; }
    if(!interactive){
      ServiceBase.Run(new XnAuthService());
      return;
    }
    AppDomain.CurrentDomain.AssemblyResolve += (s,e)=>{
      try{
        string n = new AssemblyName(e.Name).Name + ".dll";
        string p = Path.Combine(SoftDir, n);
        if(File.Exists(p)) return Assembly.LoadFrom(p);
      }catch{}
      return null;
    };
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    Application.Run(new AuthForm());
  }
}

public class AuthForm : Form {
  const string SvcName = "NLEAuthSvc";
  static readonly Color BlueMain  = Color.FromArgb(14,142,221);
  static readonly Color BlueDark  = Color.FromArgb(31,116,216);
  static readonly Color BlueLight = Color.FromArgb(25,165,251);
  static readonly Color Bg        = Color.FromArgb(250,255,255);
  static readonly Color BorderCol = Color.FromArgb(225,236,243);
  static readonly Color DarkBar   = Color.FromArgb(27,27,28);

  TextBox tbDir, tbPort, tbLog;
  Button btnBrowse, btnOne, btnAppStart, btnAppStop, btnRestore;
  Button btnSvcInstall, btnSvcUninstall, btnTmpStart, btnTmpStop;
  Label lblSvc, lblCfg, lblApp, lblAdmin;
  System.Windows.Forms.Timer timer;
  HttpListener listener;
  Thread srvThread;
  volatile bool srvRunning = false;
  MethodInfo encM, decM;
  string loadedDir = "";

  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

  public AuthForm(){
    Text = "新大陆物联网实训仿真系统 · 授权助手";
    ClientSize = new Size(820, 650);
    FormBorderStyle = FormBorderStyle.FixedSingle;
    MaximizeBox = false;
    StartPosition = FormStartPosition.CenterScreen;
    BackColor = Bg;
    Font = new Font("微软雅黑", 9F);
    try{ this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }catch{}

    // ===== 顶部蓝条 =====
    Panel hdr = new Panel(); hdr.Dock = DockStyle.Top; hdr.Height = 64; hdr.BackColor = BlueMain;
    Label lt = new Label(); lt.Text = "物联网实训仿真系统"; lt.ForeColor = Color.White; lt.Font = new Font("微软雅黑", 15F, FontStyle.Bold);
    lt.Location = new Point(22, 10); lt.AutoSize = true; lt.BackColor = Color.Transparent;
    Label ls = new Label(); ls.Text = "授权助手  ·  本地授权验证 / 后台服务管理"; ls.ForeColor = Color.FromArgb(224,244,255); ls.Font = new Font("微软雅黑", 9F);
    ls.Location = new Point(24, 40); ls.AutoSize = true; ls.BackColor = Color.Transparent;
    hdr.Controls.Add(lt); hdr.Controls.Add(ls);

    // ===== 软件目录 =====
    Label l1 = new Label(); l1.Text = "软件目录："; l1.Location = new Point(18, 86); l1.AutoSize = true; l1.ForeColor = Color.FromArgb(40,40,40);
    tbDir = new TextBox(); tbDir.Location = new Point(92, 82); tbDir.Width = 500; tbDir.Text = @"F:\新大陆";
    btnBrowse = MakeBtn("浏览...", false); btnBrowse.Location = new Point(600, 80); btnBrowse.Size = new Size(88, 28);
    btnBrowse.Click += (s,e)=>{ using(var d = new FolderBrowserDialog()){ d.SelectedPath = tbDir.Text; if(d.ShowDialog()==DialogResult.OK){ tbDir.Text = d.SelectedPath; Program.SoftDir = tbDir.Text.Trim(); } } };
    tbDir.TextChanged += (s,e)=>{ Program.SoftDir = tbDir.Text.Trim(); };
    Label lp = new Label(); lp.Text = "端口："; lp.Location = new Point(698, 86); lp.AutoSize = true; lp.ForeColor = Color.FromArgb(40,40,40);
    tbPort = new TextBox(); tbPort.Location = new Point(740, 82); tbPort.Width = 60; tbPort.Text = "8088";
    lblAdmin = new Label(); lblAdmin.Location = new Point(600, 116); lblAdmin.AutoSize = true; lblAdmin.Font = new Font("微软雅黑", 8.5F);
    lblAdmin.Text = "";

    // ===== 授权服务 =====
    GroupBox gbSvc = MakeGroup("授权服务（本地仿真）", 16, 142, 788, 122);
    btnSvcInstall   = MakeBtn("安装 / 启用后台服务（推荐）", true);  btnSvcInstall.Location = new Point(16, 26); btnSvcInstall.Size = new Size(230, 32);
    btnSvcUninstall = MakeBtn("卸载后台服务", false);                 btnSvcUninstall.Location = new Point(256, 26); btnSvcUninstall.Size = new Size(130, 32);
    btnTmpStart = MakeBtn("启动临时验证", false);   btnTmpStart.Location = new Point(396, 26); btnTmpStart.Size = new Size(120, 32);
    btnTmpStop  = MakeBtn("停止临时验证", false);   btnTmpStop.Location  = new Point(526, 26); btnTmpStop.Size  = new Size(120, 32);
    lblSvc = new Label(); lblSvc.Location = new Point(16, 66); lblSvc.AutoSize = true;
    Label lnote = new Label(); lnote.Text = "后台服务随系统自启，安装后关闭本窗口也不影响授权；临时验证仅在本窗口开着时有效";
    lnote.Location = new Point(16, 92); lnote.AutoSize = true; lnote.ForeColor = Color.Gray; lnote.Font = new Font("微软雅黑", 8.5F);
    btnSvcInstall.Click   += (s,e)=> InstallOrStartService();
    btnSvcUninstall.Click += (s,e)=> UninstallService();
    btnTmpStart.Click     += (s,e)=> StartTempServer();
    btnTmpStop.Click      += (s,e)=> StopTempServer();
    gbSvc.Controls.AddRange(new Control[]{ btnSvcInstall, btnSvcUninstall, btnTmpStart, btnTmpStop, lblSvc, lnote });

    // ===== 软件操作 =====
    GroupBox gbAct = MakeGroup("软件操作", 16, 272, 788, 108);
    btnOne = MakeBtn("一键启动（后台服务 + 启动软件）", true); btnOne.Location = new Point(16, 26); btnOne.Size = new Size(260, 34);
    btnAppStart = MakeBtn("仅启动软件", false); btnAppStart.Location = new Point(286, 26); btnAppStart.Size = new Size(110, 34);
    btnAppStop  = MakeBtn("停止软件", false);   btnAppStop.Location  = new Point(406, 26); btnAppStop.Size  = new Size(100, 34);
    btnRestore  = MakeBtn("还原原始配置", false); btnRestore.Location  = new Point(516, 26); btnRestore.Size  = new Size(120, 34);
    lblCfg = new Label(); lblCfg.Location = new Point(16, 72); lblCfg.AutoSize = true;
    lblApp = new Label(); lblApp.Location = new Point(300, 72); lblApp.AutoSize = true;
    btnOne.Click      += (s,e)=> OneClick();
    btnAppStart.Click += (s,e)=> StartApp();
    btnAppStop.Click  += (s,e)=> StopApp();
    btnRestore.Click  += (s,e)=> RestoreConfig();
    gbAct.Controls.AddRange(new Control[]{ btnOne, btnAppStart, btnAppStop, btnRestore, lblCfg, lblApp });

    // ===== 日志 =====
    GroupBox gbLog = MakeGroup("运行日志", 16, 388, 788, 250);
    tbLog = new TextBox(); tbLog.Multiline = true; tbLog.ReadOnly = true; tbLog.ScrollBars = ScrollBars.Vertical;
    tbLog.Location = new Point(12, 24); tbLog.Size = new Size(764, 216); tbLog.BackColor = Color.White; tbLog.ForeColor = Color.FromArgb(30,30,30);
    tbLog.Font = new Font("Consolas", 9F); tbLog.BorderStyle = BorderStyle.FixedSingle;
    gbLog.Controls.Add(tbLog);

    Controls.AddRange(new Control[]{ hdr, l1, tbDir, btnBrowse, lp, tbPort, lblAdmin, gbSvc, gbAct, gbLog });

    // admin label
    try{
      var id = WindowsIdentity.GetCurrent();
      bool admin = new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
      lblAdmin.Text = admin ? "当前：管理员权限 ✓" : "当前：普通权限（安装服务需要管理员）";
      lblAdmin.ForeColor = admin ? Color.FromArgb(46,125,50) : Color.Firebrick;
    }catch{}

    timer = new System.Windows.Forms.Timer(); timer.Interval = 800; timer.Tick += (s,e)=> RefreshStatus(); timer.Start();
    FormClosing += (s,e)=>{ try{ StopTempServer(); }catch{} };

    AddLog("授权助手已启动。");
  }

  // ---------- UI helpers ----------
  Button MakeBtn(string text, bool primary){
    Button b = new Button();
    b.Text = text; b.Cursor = Cursors.Hand;
    b.FlatStyle = FlatStyle.Flat;
    b.Font = new Font("微软雅黑", 9F, primary ? FontStyle.Bold : FontStyle.Regular);
    if(primary){ b.BackColor = BlueMain; b.ForeColor = Color.White; b.FlatAppearance.BorderColor = BlueMain; b.FlatAppearance.BorderSize = 1; }
    else { b.BackColor = Color.White; b.ForeColor = BlueDark; b.FlatAppearance.BorderColor = BlueMain; b.FlatAppearance.BorderSize = 1; }
    b.FlatAppearance.MouseOverBackColor = primary ? BlueLight : Color.FromArgb(225,241,252);
    return b;
  }
  GroupBox MakeGroup(string text, int x, int y, int w, int h){
    GroupBox g = new GroupBox();
    g.Text = text; g.Location = new Point(x,y); g.Size = new Size(w,h);
    g.ForeColor = BlueDark; g.BackColor = Bg;
    g.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
    return g;
  }

  void AddLog(string s){
    if(InvokeRequired){ try{ BeginInvoke(new Action<string>(AddLog), s); }catch{} return; }
    try{
      if(tbLog.TextLength > 60000) tbLog.Clear();
      tbLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n");
    }catch{}
  }

  string Dir { get { return tbDir.Text.Trim(); } }
  int Port { get { int p; if(!int.TryParse(tbPort.Text.Trim(), out p) || p<1 || p>65535) p=8088; return p; } }
  string CfgPath { get { return Path.Combine(Dir, "NLE.CloudEmulator.exe.config"); } }
  string CfgBak { get { return CfgPath + ".bak"; } }
  string SvcExe { get { return Application.ExecutablePath; } }

  // ---------- service ----------
  string RunSc(string args){
    try{
      var psi = new ProcessStartInfo("sc.exe", args);
      psi.UseShellExecute = false; psi.CreateNoWindow = true;
      psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
      var p = Process.Start(psi);
      string o = p.StandardOutput.ReadToEnd(); string e = p.StandardError.ReadToEnd();
      p.WaitForExit(8000);
      return (o + e).Replace("\r","").Replace("\n"," ").Trim();
    }catch(Exception ex){ return "sc 执行失败: " + ex.Message; }
  }
  ServiceController SvcCtrl(){
    try{ var sc = new ServiceController(SvcName); sc.Refresh(); return sc; }catch{ return null; }
  }
  bool ServiceInstalled(){
    try{ using(var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + SvcName)) return k != null; }catch{ return false; }
  }
  bool ServiceRunning(){
    try{ var sc=SvcCtrl(); if(sc==null) return false; return sc.Status == ServiceControllerStatus.Running; }catch{ return false; }
  }
  bool IsAdmin(){
    try{ return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }catch{ return false; }
  }

  string IniPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "xnlab_auth.ini"); } }
  void WriteSvcCfg(){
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

  void InstallOrStartService(){
    if(!IsAdmin()){ AddLog("需要管理员权限才能安装服务，请在管理员模式下运行本程序。"); return; }
    WriteSvcCfg();
    string exe = Application.ExecutablePath;
    if(!ServiceInstalled()){
      string r = RunSc("create " + SvcName + " binPath= \"" + exe + "\" start= auto DisplayName= \"新大陆实训平台授权服务\"");
      AddLog("创建后台服务: " + r);
    } else if(!ServicePointsToSelf()){
      if(ServiceRunning()){
        RunSc("stop " + SvcName);
        try{ var sc0=SvcCtrl(); if(sc0!=null) sc0.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5)); }catch{}
      }
      string rc = RunSc("config " + SvcName + " binPath= \"" + exe + "\"");
      AddLog("后台服务程序路径已更新: " + rc);
    }
    if(!ServiceRunning()){
      string r2 = RunSc("start " + SvcName);
      AddLog("启动后台服务: " + r2);
      try{ var sc=SvcCtrl(); if(sc!=null) sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(5)); }catch{}
    }
    AddLog("后台服务状态：" + (ServiceRunning() ? "运行中" : "未运行（查看上方 sc 输出）"));
    RefreshStatus();
  }
  void UninstallService(){
    if(!IsAdmin()){ AddLog("需要管理员权限才能卸载服务。"); return; }
    if(ServiceInstalled()){
      RunSc("stop " + SvcName);
      try{ var sc=SvcCtrl(); if(sc!=null) sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5)); }catch{}
      string r = RunSc("delete " + SvcName);
      AddLog("卸载后台服务: " + r);
    } else AddLog("后台服务未安装。");
    RefreshStatus();
  }

  // ---------- temp server (in process) ----------
  bool LoadDesHelper(){
    Program.SoftDir = Dir;
    string dll = Path.Combine(Dir, "NLE.AuthenticationClient.dll");
    if(!File.Exists(dll)){ AddLog("找不到 " + dll); return false; }
    try{
      var asm = Assembly.LoadFrom(dll);
      var t = asm.GetType("NLE.AuthenticationClient.DESHelper");
      encM = t.GetMethod("Encrypt"); decM = t.GetMethod("Decrypt");
      loadedDir = Dir;
      AddLog("已加载授权客户端加密组件。");
      return encM != null && decM != null;
    }catch(Exception e){ AddLog("加载加密组件失败: " + e.Message); return false; }
  }

  void StartTempServer(){
    if(srvRunning){ AddLog("临时验证服务已经在运行。"); return; }
    if(loadedDir != Dir && !LoadDesHelper()) return;
    if(encM == null && !LoadDesHelper()) return;
    try{
      listener = new HttpListener();
      listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
      listener.Start();
      srvRunning = true;
      srvThread = new Thread(ServeLoop); srvThread.IsBackground = true; srvThread.Start();
      AddLog("临时验证服务已启动：http://127.0.0.1:" + Port + "/");
    }catch(Exception e){ AddLog("启动临时验证服务失败: " + e.Message); srvRunning=false; }
    RefreshStatus();
  }

  void StopTempServer(){
    if(!srvRunning) return;
    srvRunning = false;
    try{ listener.Stop(); }catch{}
    try{ listener.Close(); }catch{}
    AddLog("临时验证服务已停止。");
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
        try{ tsPlain = (string)decM.Invoke(null, new object[]{ tsHdr, "20190906" }); }catch{}
        string cap = "";
        try{ cap = (string)encM.Invoke(null, new object[]{ "##@##@##" + tsPlain, "09061537" }); }catch{}
        string respJson = "{\"ResultCode\":1,\"ResultMessage\":\"ok\"}";
        string inner = "\"" + respJson.Replace("\\","\\\\").Replace("\"","\\\"") + "\"";
        string respBody = "";
        try{ respBody = (string)encM.Invoke(null, new object[]{ inner, "20190906" }); }catch{}
        ctx.Response.AddHeader("Sign", cap);
        byte[] rb = Encoding.UTF8.GetBytes(respBody);
        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = 200;
        ctx.Response.OutputStream.Write(rb, 0, rb.Length);
        ctx.Response.Close();
        AddLog("应答 " + path);
      }catch(Exception ex){
        AddLog("请求处理异常: " + ex.Message);
        try{ ctx.Response.Abort(); }catch{}
      }
    }
  }

  // ---------- config / app ----------
  bool ConfigPointsToLocal(){
    try{ if(!File.Exists(CfgPath)) return false; return File.ReadAllText(CfgPath).IndexOf("127.0.0.1:" + Port, StringComparison.Ordinal) >= 0; }catch{ return false; }
  }

  void PatchConfig(){
    if(!File.Exists(CfgPath)){ AddLog("找不到配置文件: " + CfgPath); return; }
    try{
      if(!File.Exists(CfgBak)){ File.Copy(CfgPath, CfgBak); AddLog("已备份原始配置 → " + Path.GetFileName(CfgBak)); }
      string t = File.ReadAllText(CfgPath);
      t = Regex.Replace(t, "(key=\"ServiceAuthUrl\"\\s+value=\")[^\"]*(\")", "$1http://127.0.0.1:" + Port + "/api/$2");
      File.WriteAllText(CfgPath, t, new UTF8Encoding(false));
      AddLog("配置已指向本地验证服务器（ServiceAuthUrl = http://127.0.0.1:" + Port + "/api/）");
    }catch(Exception e){ AddLog("修改配置失败: " + e.Message); }
  }

  void RestoreConfig(){
    try{
      if(!File.Exists(CfgBak)){ AddLog("没有找到原始配置备份: " + CfgBak); return; }
      File.Copy(CfgBak, CfgPath, true);
      AddLog("配置已还原为原始内容。");
    }catch(Exception e){ AddLog("还原配置失败: " + e.Message); }
  }

  void StartApp(){
    try{
      if(Process.GetProcessesByName("NLE.CloudEmulator").Length > 0){ AddLog("软件已在运行。"); return; }
      string exe = Path.Combine(Dir, "NLE.CloudEmulator.exe");
      if(!File.Exists(exe)){ AddLog("找不到 " + exe); return; }
      Process.Start(new ProcessStartInfo(exe){ WorkingDirectory = Dir });
      AddLog("已启动 物联网实训仿真系统。");
    }catch(Exception e){ AddLog("启动软件失败: " + e.Message); }
  }

  void StopApp(){
    try{
      foreach(var p in Process.GetProcessesByName("NLE.CloudEmulator")){ try{ p.Kill(); }catch{} }
      AddLog("已停止仿真系统。");
    }catch(Exception e){ AddLog("停止软件失败: " + e.Message); }
  }

  void OneClick(){
    PatchConfig();
    if(!ServiceRunning() || !ServicePointsToSelf()) InstallOrStartService();
    if(!ServiceRunning() && !srvRunning){
      AddLog("后台服务未运行，尝试启用临时验证服务（需保持本窗口开启）。");
      StartTempServer();
    }
    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 1500;
    t.Tick += (s,e)=>{ t.Stop(); t.Dispose(); StartApp(); };
    t.Start();
  }

  void RefreshStatus(){
    try{
      bool svcRun = ServiceRunning();
      bool svcInst = ServiceInstalled();
      string svcTxt = svcRun ? "后台服务：运行中（推荐）" : (svcInst ? "后台服务：已安装但未运行" : "后台服务：未安装");
      if(srvRunning) svcTxt += "   |   临时验证：运行中 127.0.0.1:" + Port;
      lblSvc.Text = svcTxt;
      lblSvc.ForeColor = (svcRun || srvRunning) ? Color.FromArgb(46,125,50) : Color.FromArgb(120,120,120);

      int n = Process.GetProcessesByName("NLE.CloudEmulator").Length;
      lblApp.Text = "软件状态：" + (n>0 ? "运行中" : "未运行");
      lblApp.ForeColor = n>0 ? Color.FromArgb(46,125,50) : Color.FromArgb(120,120,120);

      bool local = ConfigPointsToLocal();
      lblCfg.Text = "配置状态：" + (local ? "已指向本地验证服务器" : "原厂配置（需要修正）");
      lblCfg.ForeColor = local ? Color.FromArgb(46,125,50) : Color.Firebrick;
    }catch{}
  }

  protected override void OnHandleCreated(EventArgs e){
    base.OnHandleCreated(e);
    try{ int v=1; DwmSetWindowAttribute(this.Handle, 20, ref v, 4); }catch{}
  }
}




// ===================== 后台服务实现（与助手同一个 exe，由 SCM 以服务方式启动时进入） =====================
public class XnAuthService : ServiceBase {
  const string SVC = "NLEAuthSvc";
  HttpListener listener;
  Thread srvThread;
  volatile bool running = false;
  MethodInfo encM, decM;
  string softDir = @"F:\新大陆";
  int port = 8088;
  string exeDir;
  string logFile;

  public XnAuthService(){
    ServiceName = SVC;
    CanStop = true;
    CanShutdown = true;
    CanPauseAndContinue = false;
    exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    logFile = Path.Combine(exeDir, "XnLabAuthSvc.log");
  }

  void Log(string s){
    try{ File.AppendAllText(logFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\r\n", Encoding.UTF8); }catch{}
  }

  void ReadCfg(){
    try{
      string f = Path.Combine(exeDir, "xnlab_auth.ini");
      if(!File.Exists(f)) return;
      foreach(var line in File.ReadAllLines(f)){
        int i = line.IndexOf('=');
        if(i <= 0) continue;
        string k = line.Substring(0, i).Trim().ToLower();
        string v = line.Substring(i + 1).Trim();
        if(k == "port"){ int p; if(int.TryParse(v, out p) && p > 0 && p < 65536) port = p; }
        else if(k == "softdir" && v.Length > 0) softDir = v;
      }
    }catch{}
  }

  bool LoadDesHelper(){
    try{
      string dll = Path.Combine(softDir, "NLE.AuthenticationClient.dll");
      if(!File.Exists(dll)){ Log("找不到 " + dll); return false; }
      var asm = Assembly.LoadFrom(dll);
      var t = asm.GetType("NLE.AuthenticationClient.DESHelper");
      encM = t.GetMethod("Encrypt"); decM = t.GetMethod("Decrypt");
      return encM != null && decM != null;
    }catch(Exception e){ Log("加载加密组件失败: " + e.Message); return false; }
  }

  protected override void OnStart(string[] args){
    ReadCfg();
    AppDomain.CurrentDomain.AssemblyResolve += (s,e)=>{
      try{
        string n = new AssemblyName(e.Name).Name + ".dll";
        string p = Path.Combine(softDir, n);
        if(File.Exists(p)) return Assembly.LoadFrom(p);
      }catch{}
      return null;
    };
    if(!LoadDesHelper()) Log("DES 组件加载失败 (softDir=" + softDir + ")");
    try{
      listener = new HttpListener();
      listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
      listener.Start();
      running = true;
      srvThread = new Thread(ServeLoop); srvThread.IsBackground = true; srvThread.Start();
      Log("服务已启动，监听 127.0.0.1:" + port + "  软件目录=" + softDir);
    }catch(Exception e){ Log("启动失败: " + e.Message); }
  }

  protected override void OnStop(){
    running = false;
    try{ if(listener != null){ listener.Stop(); listener.Close(); } }catch{}
    Log("服务已停止");
  }

  protected override void OnShutdown(){ OnStop(); base.OnShutdown(); }

  void ServeLoop(){
    while(running){
      HttpListenerContext ctx = null;
      try{ ctx = listener.GetContext(); }catch{ break; }
      try{
        string path = ctx.Request.Url.AbsolutePath;
        if(ctx.Request.HasEntityBody){ using(var r = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding)) r.ReadToEnd(); }
        string tsHdr = ctx.Request.Headers["timestamp"] ?? "";
        string tsPlain = "";
        try{ tsPlain = (string)decM.Invoke(null, new object[]{ tsHdr, "20190906" }); }catch{}
        string cap = "";
        try{ cap = (string)encM.Invoke(null, new object[]{ "##@##@##" + tsPlain, "09061537" }); }catch{}
        string respJson = "{\"ResultCode\":1,\"ResultMessage\":\"ok\"}";
        string inner = "\"" + respJson.Replace("\\","\\\\").Replace("\"","\\\"") + "\"";
        string respBody = "";
        try{ respBody = (string)encM.Invoke(null, new object[]{ inner, "20190906" }); }catch{}
        ctx.Response.AddHeader("Sign", cap);
        byte[] rb = Encoding.UTF8.GetBytes(respBody);
        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = 200;
        ctx.Response.OutputStream.Write(rb, 0, rb.Length);
        ctx.Response.Close();
      }catch(Exception ex){
        Log("请求处理异常: " + ex.Message);
        try{ ctx.Response.Abort(); }catch{}
      }
    }
  }
}



