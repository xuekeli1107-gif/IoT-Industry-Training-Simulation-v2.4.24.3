# 编译 v4 授权助手（.NET Framework 4.x csc，无需 Visual Studio / SDK）
# 用法：pwsh -File build.ps1
$ErrorActionPreference = 'Stop'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not (Test-Path $csc)){ $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$src = $PSScriptRoot
$out = Join-Path (Split-Path $src -Parent) 'XnLabAuthHelper.exe'
$icon = Join-Path (Split-Path $src -Parent) 'XnLabAuthHelper.ico'
if(-not (Test-Path $icon)){ throw "缺少图标文件：$icon（可用 MakeIcon.cs 重新生成）" }

& $csc /nologo /target:winexe /win32icon:$icon /out:$out /codepage:65001 /optimize+ `
  /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  /r:System.ServiceProcess.dll /r:System.Management.dll `
  (Join-Path $src 'Theme.cs') (Join-Path $src 'Controls.cs') (Join-Path $src 'Pages1.cs') `
  (Join-Path $src 'Pages2.cs') (Join-Path $src 'MainForm.cs') (Join-Path $src 'Service.cs')
if($LASTEXITCODE -ne 0){ throw "编译失败 (exit $LASTEXITCODE)" }
Write-Host "编译成功：$out"
