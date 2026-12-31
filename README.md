# WeReadTiny

[![Build](https://github.com/zhangjk1207/WeReadTiny/actions/workflows/build.yml/badge.svg)](https://github.com/zhangjk1207/WeReadTiny/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows x64](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6.svg)](#系统要求)
[![Runtime: .NET 4.8 + WebView2](https://img.shields.io/badge/Runtime-.NET%204.8%20%2B%20WebView2-512BD4.svg)](#系统要求)

一个轻量、非官方的微信读书 Windows 第三方桌面客户端。基于 WinForms + 系统原生 WebView2 封装，提供紧凑无边框、全局置顶、透明度可调、自动隐藏工具栏与全局快捷键的小窗阅读体验，方便在工作间隙随时打开与快速隐藏。

> **免责声明**：本项目仅为微信读书网页版（`https://weread.qq.com/`）的第三方本地容器封装，与腾讯公司及微信读书官方无任何关联。所有账号登录与阅读数据均直接由微信读书官网及本地 WebView2 容器处理，请遵守微信读书服务协议。

---

## 特性

- **极简小窗**：无边框可拖拽窗口，默认 `400×600`（最小 `300×400`），四周 6px 边缘自由缩放；按 `PerMonitorV2` 感知 DPI，工具栏高度、按钮列宽、滚动条遮罩与边缘命中区随 DPI 缩放。
- **置顶与透明度**：默认置顶，窗口透明度支持 `30%–100%` 滑块细调、托盘预设档位（100% / 80% / 60% / 40%）及快捷键循环切换。
- **沉浸阅读**：工具栏以浮层覆盖在页面顶部，显隐不会改变页面尺寸或触发重排；默认 1.2 秒自动隐藏（鼠标移至顶部边缘自动唤出）；禁用页面滚动条并动态采样页面背景色自适应遮罩右侧边缘，深色模式下无白边割裂感。
- **深浅色主题**：原生工具栏与 DWM 窗口边框支持深/浅色一键切换。
- **全局快捷键（老板键）**：支持随时呼出/隐藏、一键藏入托盘、置顶/透明度/主题切换；快捷键被占用时通过托盘气泡提示，可在托盘菜单一键停用全部全局热键。
- **单实例与托盘常驻**：关闭按钮默认最小化到系统托盘；重复启动自动唤醒已有窗口；托盘菜单支持返回微信读书首页及常用设置。
- **状态持久化**：自动保存窗口位置（启动时校验多屏工作区，防止窗口跑出屏幕）、尺寸、透明度、置顶、主题与工具栏设置；支持异常 JSON 自动回退恢复。
- **安全导航边界**：WebView2 主框架仅允许访问 `qq.com`、`weread.qq.com`（含子域）、`weixin.qq.com`（含子域）的 http/https 页面，其余外部链接自动转交系统默认浏览器打开；禁用 DevTools 且不向网页暴露任何宿主 .NET 对象。
- **异常兜底**：界面线程与未处理异常会弹出提示并写入 `%LOCALAPPDATA%\WeReadTiny\error.log`；设置写入失败会通过托盘气泡提示。

### 为什么体积很小

不捆绑 Chromium 内核与 Node.js 运行时，直接复用 Windows 系统自带的 `.NET Framework 4.8` 与 `Microsoft Edge WebView2 Runtime`：

| 方案 | 典型产物大小 | 说明 |
| --- | --- | --- |
| 常见 Electron 封装 | ~70 MB+（实测对比约 72.86 MB） | 自带完整 Chromium + Node.js |
| **WeReadTiny（WebView2）** | 目录约 1 MB / ZIP 约 0.3 MB | 仅含主程序、WebView2 加载器与图标 |

---

## 快速开始

### 系统要求

- **操作系统**：Windows 10 / Windows 11（64 位 `x64`）
- **运行时**：`.NET Framework 4.8`（Windows 10 1903+ / Windows 11 默认内置）
- **浏览器内核**：[Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2)（Windows 11 及新版 Windows 10 通常已预装；如缺失，程序会在启动页提示并提供重试）

### 下载运行

1. 前往 [GitHub Releases](https://github.com/zhangjk1207/WeReadTiny/releases) 下载最新便携包 `WeReadTiny.zip`。
2. **完整解压**压缩包内所有文件（保留 `WeReadTiny.exe`、`.config`、WebView2 DLL 与 `Assets/` 目录）。
3. 双击 `WeReadTiny.exe` 即可启动。

> 注：仓库、界面标题、可执行文件、命名空间与本地数据目录统一使用 `WeReadTiny`。从旧版 `WeReadStealth` 升级时会自动迁移 `settings.json` 与 WebView2 登录数据。
>
> 本程序以未签名 exe 分发，若系统开启了 Windows 11「智能应用控制」，首次运行可能被拦截；可在「Windows 安全中心 → 应用和浏览器控制 → 智能应用控制」中放行或关闭。

### 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl + Shift + W` | 显示 / 隐藏窗口 |
| `Ctrl + Shift + B` | 立即隐藏到系统托盘（老板键） |
| `Ctrl + Shift + T` | 切换窗口置顶 |
| `Ctrl + Shift + O` | 循环切换透明度（`100% → 80% → 60%`） |
| `Ctrl + Shift + M` | 切换浅色 / 深色主题 |

- 托盘图标**双击**可立即恢复并置前窗口；**右键**可切换置顶、自动隐藏工具栏、启用/停用全局快捷键、透明度档位、主题、返回微信读书首页或彻底退出。
- 关闭按钮 `×` 与 `−` 都是隐藏到系统托盘；彻底退出请使用托盘菜单。

---

## 从源码构建

需要 Windows 环境与 [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)（`global.json` 锁定 `8.0.400`，自动向前兼容同主版本特性版）。

```powershell
# 1. 还原依赖（仓库已提交 packages.lock.json，升级依赖时加 --force-evaluate 重新生成）
dotnet restore WeReadTiny.sln

# 2. Release 构建
dotnet build WeReadTiny.sln -c Release --no-restore

# 3. 运行内置测试套件（16 项测试，包含布局、自动隐藏与旧数据迁移回归）
dotnet run --project tests/WeReadTiny.Tests/WeReadTiny.Tests.csproj -c Release --no-build

# 4. 打包便携发布版（生成 publish/ 与 publish/WeReadTiny.zip）
powershell -NoProfile -ExecutionPolicy Bypass -File ./build.ps1
```

也提供两个快捷脚本：
- `build.bat`：一键调用 `build.ps1` 完成构建与打包（参数会透传，如 `build.bat -SkipTests`）。
- `start.bat`：优先启动 `publish\WeReadTiny.exe`，未打包时自动通过 `dotnet run` 启动。

---

## 数据与隐私

所有本地数据均保存在当前用户的 `%LOCALAPPDATA%\WeReadTiny\` 目录下：

- `settings.json`：窗口几何信息、透明度、置顶、主题、工具栏自动隐藏与全局快捷键开关配置（采用 `.tmp` 原子替换写入）。
- 首次启动若检测到旧版 `%LOCALAPPDATA%\WeReadStealth\`，会自动迁移其中的 `settings.json` 与 `WebView2/` 数据。
- `WebView2/`：WebView2 浏览器数据目录（登录态 Cookie 与页面缓存）。
- `error.log`：未处理异常与导航/保存错误日志（仅本地，不存在也不影响运行）。

本项目不包含任何遥测、统计上报、自动更新请求或额外网络访问，也不采集或中转账号凭据。卸载时直接删除解压目录和 `%LOCALAPPDATA%\WeReadTiny\` 即可（旧版遗留的 `%LOCALAPPDATA%\WeReadStealth\` 也可一并删除）。

---

## 项目结构与文档

```text
WeReadTiny/
├── WeReadTiny.sln
├── build.ps1 / build.bat / start.bat   # 构建、打包与启动脚本
├── .editorconfig                       # C# 与文档基础格式约定
├── src/WeReadTiny/                  # WinForms + WebView2 主程序 (.NET 4.8, x64)
├── tests/WeReadTiny.Tests/          # 配置、策略、界面布局与回归测试
├── docs/ARCHITECTURE.md                # 架构设计与模块说明
├── CHANGELOG.md                        # 版本变更记录
├── CONTRIBUTING.md                     # 贡献指南
└── SECURITY.md                         # 安全策略
```

---

## 许可证

本项目采用 [MIT License](LICENSE) 开源。
