# 架构说明

## 目标

WeReadTiny 是一个 Windows 专用的轻量网页容器。它只负责窗口体验和 WebView2 生命周期，不代理、不抓取也不修改微信读书服务端数据。

## 组件

| 组件 | 职责 |
| --- | --- |
| `Program.cs` | 单实例互斥、现有窗口唤醒、全局异常兜底 |
| `MainForm.cs` | 窗口布局、DPI 缩放、主题、工具栏显隐、全局快捷键开关、设置持久化 |
| `WebViewHost.cs` | WebView2 生命周期、导航边界、上次地址记忆、错误提示回调、页面背景消息桥接 |
| `TrayIconController.cs` | 系统托盘图标与右键菜单（按需重建） |
| `HotkeyManager.cs` | 注册、识别、注销并释放 Win32 全局快捷键 |
| `NavigationPolicy.cs` | 允许访问的主机白名单与外部链接打开 |
| `WindowResizePolicy.cs` | 无边框窗口边缘/角落命中判定 |
| `OpacityPolicy.cs` | 透明度范围与快捷键循环档位 |
| `NativeMethods.cs` | 无边框拖动、缩放、窗口激活和 DWM 属性 API |
| `AppSettings.cs` | 可持久化设置模型、默认值、范围归一化与版本迁移 |
| `SettingsStore.cs` | JSON 加载、损坏恢复与原子替换保存 |
| `UiTheme.cs` | 浅色与深色原生控件配色 |
| `ToolbarVisibilityPolicy.cs` | 顶边唤出、停留与延迟隐藏规则 |
| `WebViewEnvironment.cs` | WebView2 浏览器参数 |
| `WebViewPageBridge.cs` | 严格校验页面背景色消息，驱动滚动条遮罩配色 |
| `AppPaths.cs` | 统一的本地数据目录与文件路径定义 |
| `LegacyDataMigration.cs` | 首次启动时迁移旧版 `WeReadStealth` 数据目录 |
| `AppLog.cs` | 本地错误日志（`error.log`） |

## 窗口布局

- `WebView2` 始终 `Dock = Fill`，占满整个客户区。
- 工具栏是不参与 Dock 的浮层，固定在窗口顶部，显隐只切换 `Visible`，不会改变 WebView2 尺寸或触发页面重排。
- 右侧 12px 滚动条遮罩同样是绝对定位的浮层；控件 z-order 在构造时一次性固定：工具栏 > 错误面板 > 遮罩 > WebView2。
- 所有像素尺寸在构造与 DPI 变化时按 `DeviceDpi / 96` 缩放。

## 进程与数据流

```text
用户操作 / 全局快捷键
          |
          v
      MainForm --------------> SettingsStore
          |                         |
          |                         v
          |              %LOCALAPPDATA%/WeReadTiny/settings.json
          v
     WebViewHost ------------> https://*.weread.qq.com
          |                         |
          v                         v
    WebView2 页面             https://*.qq.com
          |
          v
%LOCALAPPDATA%/WeReadTiny/WebView2
```

主框架导航只允许 `qq.com`、`weread.qq.com`（含子域）、`weixin.qq.com`（含子域）的 http/https 地址，其余地址在系统浏览器中打开。应用没有向网页注入宿主对象。WebView2 登录态由系统运行时保存在本地用户目录，源码和发布包均不包含用户数据。未处理异常与加载错误写入 `%LOCALAPPDATA%\WeReadTiny\error.log`。启动时若检测到旧版 `%LOCALAPPDATA%\WeReadStealth`，会先迁移其中的设置与 WebView2 数据。

## 发布模型

项目针对 `.NET Framework 4.8` 和 `win-x64`。发布包只包含应用 EXE、WebView2 托管程序集、x64 Loader 和图标；Chromium/WebView2 Runtime 由操作系统的 Evergreen Runtime 提供。

这种模式显著降低分发体积，但意味着目标机器必须安装 .NET Framework 4.8 和 WebView2 Runtime。`build.ps1` 会裁剪非 x64 Loader，并验证必要文件存在后才创建 ZIP；构建过程不会修改任何已提交的源文件。
