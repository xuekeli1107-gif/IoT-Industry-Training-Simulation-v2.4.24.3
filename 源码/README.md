# 新大陆物联网实训仿真系统 · 授权助手 v4 源码

深色工业科技风 UI 重构版（保留全部原有业务逻辑）。

## 源码结构（C# · WinForms · .NET Framework 4.0）

| 文件 | 内容 |
|---|---|
| `Theme.cs` | 配色系统、字体缓存、GDI+ 绘图工具、矢量图标（24×24 网格手绘）、六边形 Logo |
| `Controls.cs` | 自绘控件：圆角按钮 / 操作卡片 / 状态卡片 / 卡片容器 / 输入框 / 导航项 / 侧边栏 / 品牌栏 / 日志区 / 深色对话框 / 页面宿主 |
| `Pages1.cs` | 系统概览、软件操作中心、授权服务管理 |
| `Pages2.cs` | 环境配置、运行日志、关于系统 |
| `MainForm.cs` | 主窗体、页面切换、输入同步、日志/历史记录、全部业务动作与二次确认 |
| `Service.cs` | 后台服务 `XnAuthService`（与原版逐字一致，未改动） |
| `MakeIcon.cs` | 应用图标生成器：六边形蓝紫渐变 + 深色圆角底板，输出多尺寸 PNG 与 ICO |
| `build.ps1` | 一键编译脚本（使用仓库根目录的 `XnLabAuthHelper.ico`，输出到上级目录 `XnLabAuthHelper.exe`） |

## 编译

需要 .NET Framework 4.x 自带的 `csc.exe`，无需额外 SDK：

```powershell
pwsh -File .\build.ps1
```

输出：上级目录的 `XnLabAuthHelper.exe`（WinExe，已内嵌图标；编译前请先退出正在运行的授权助手）。

依赖：`System.Windows.Forms`、`System.Drawing`、`System.ServiceProcess`、`System.Management`（.NET Framework 4.x 自带）。

如需重新生成图标（可选）：把 `Theme.cs` 与 `MakeIcon.cs` 以 `/main:IconGen` 编译为控制台程序，运行后把输出目录下的 `app.ico` 重命名为 `XnLabAuthHelper.ico` 放到上级目录。

## 与原版的关系

- 业务逻辑（服务安装/卸载、临时验证 HTTP 服务、DES 组件加载、配置改写与备份还原、软件启停、一键启动）**保持原样**。
- 只重做界面层，并新增：六页导航、运行日志分级/筛选/搜索/复制/导出、操作记录、环境实时检查（目录/端口占用/配置文件）、重要操作二次确认。

## 说明

编译产物 `XnLabAuthHelper.exe` 通过 GitHub Releases 分发，不纳入仓库源码。
