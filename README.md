# 换机软件清单助手（SoftList）

![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square)
![Size](https://img.shields.io/badge/Size-~78%20KB-16A34A?style=flat-square)
![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.8%20Built--in-512BD4?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)

一款**超轻量（单文件免安装，约 78 KB）、极速扫描（毫秒级）**的 Windows 换机软件清单工具。在旧电脑上打开它即可列出所有已安装软件，并一键导出适合在新电脑上逐个下载安装的清单。

> **获取方式**：可在 GitHub **Releases** 页面直接下载单文件 `SoftList.exe` 免安装运行，或下载源码后运行 `build.bat` 本地编译。

## 核心特性

- **极速扫描**：直接调用 Win32 注册表 API 并行读取 64/32 位 `HKLM/HKCU` Uninstall 与 Microsoft Store 应用清单，**拒绝慢速 WMI / PowerShell**，通常数十毫秒内完成。
- **超轻量单文件**：仅依赖 Windows 自带的 `.NET Framework 4.8`，无需安装任何运行库或第三方依赖，拷走 `SoftList.exe` 即可直接运行。
- **智能去噪与去重**：自动识别并默认隐藏系统组件、驱动包、更新补丁、VC++ / .NET 运行库等干扰项，同时合并重复条目并保留最完整信息（版本、大小、安装日期、官网链接）。
- **支持绿色/免安装软件**：可手动选择文件夹扫描两层子目录内的 `.exe` 绿色软件，一并加入导出清单。
- **五种导出格式**：
  1. **交互式网页清单（`.html`）★推荐**：离线单文件，新电脑双击打开即可使用；内置搜索、分类筛选、**官网直达/搜索下载/复制名称按钮**，以及基于 `localStorage` 的**勾选安装进度条**（刷新浏览器不丢失）。
  2. **Markdown 清单（`.md`）**：带 `- [ ]` 复选框和下载链接，适合导入 Notion / Obsidian / GitHub。
  3. **Excel CSV（`.csv`）**：带 UTF-8 BOM，Excel 直接打开中文不乱码，包含名称、版本、发布商、来源、大小、安装日期、官网链接、搜索链接、安装路径。
  4. **纯文本清单（`.txt`）**：简洁编号列表，方便随时查看或发微信/备忘录。
  5. **Winget 自动安装脚本（`.bat`）**：在新电脑上双击即可尝试通过 Windows 自带 `winget` 批量静默安装，绿色软件会在末尾单独提示手动拷贝。

## 使用方法

### 旧电脑上
1. 双击运行 `SoftList.exe`（启动后自动完成扫描）。
2. 如有绿色免安装软件，点击 **「+ 扫描绿色软件」** 选择存放目录。
3. 可通过搜索框、来源筛选、表头排序、勾选框挑选要保留的软件。
4. 点击右下角 **「导出网页清单 (.html) ★推荐」**（或其他格式），把导出的文件传到新电脑（U 盘/微信/网盘均可）。

### 新电脑上
- **网页清单**：双击 `.html` 文件，逐个点击 **「访问官网」** 或 **「搜官网下载」**，每装完一个勾选 **「已装」**，进度自动保存。
- **批量安装**：双击 `.bat` 脚本，自动调用 `winget` 尝试批量安装（需系统已安装“应用安装程序 / App Installer”）。

## 快捷键与右键菜单

- **双击某行**：直接打开该软件的官网（无官网时自动打开 Bing 搜索官网下载）。
- **右键菜单**：打开官网 / 搜索下载、打开安装目录、复制软件名称、复制官网链接、勾选 / 取消勾选。

## 命令行模式

支持无界面命令行调用（便于脚本化或自动备份）：

```bat
SoftList.exe --stats stats.txt
SoftList.exe --export html --out list.html
SoftList.exe --export md --out list.md
SoftList.exe --export csv --out list.csv
SoftList.exe --export txt --out list.txt
SoftList.exe --export bat --out install.bat
```

可选参数：
- `--include-system`：同时包含系统组件/驱动/运行库
- `--no-store`：不扫描 Microsoft Store 商店应用
- `--portable <目录>`：追加扫描指定绿色软件目录

## 编译方式

在 Windows 10/11 上直接运行项目根目录的 `build.bat` 即可使用系统自带的 `csc.exe` 编译生成 `SoftList.exe`：

```bat
build.bat
```

## 开源协议

本项目采用 [MIT License](LICENSE) 开源。
