// 后台服务实现（与原版一致，未改动）
using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.ServiceProcess;
using System.Text;
using System.Threading;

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
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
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
      }catch(Exception ex){
        Log("请求处理异常: " + ex.Message);
        try{ ctx.Response.Abort(); }catch{}
      }
    }
  }
}
