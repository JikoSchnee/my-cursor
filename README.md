<div align="center">

<a href="https://jikoschnee.github.io/my-cursor/">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/media/night.png">
    <img src="docs/media/day.png" width="100%" alt="天素罗 · My Cursor — 跟着鼠标跑，停下来吃薯片。点击在线体验">
  </picture>
</a>

### [在线体验 ↗](https://jikoschnee.github.io/my-cursor/)　·　[下载 Windows 版 ↓](https://github.com/JikoSchnee/my-cursor/releases/latest/download/Cry.exe)　·　[欢迎提交 PR](https://github.com/JikoSchnee/my-cursor/compare)

[![最新版本](https://img.shields.io/github/v/release/JikoSchnee/my-cursor?label=release&color=e79529)](https://github.com/JikoSchnee/my-cursor/releases/latest)
[![Windows 构建](https://github.com/JikoSchnee/my-cursor/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/JikoSchnee/my-cursor/actions/workflows/windows.yml)
[![网页部署](https://github.com/JikoSchnee/my-cursor/actions/workflows/pages.yml/badge.svg?branch=main)](https://github.com/JikoSchnee/my-cursor/actions/workflows/pages.yml)
[![MIT + NO CLAUDE](https://img.shields.io/badge/license-MITNC--1.0-5a6578)](LICENSE)

[动作图鉴](#动作图鉴)　/　[快速开始](#快速开始)　/　[控制面板](#控制面板)　/　[常见问题](#常见问题)　/　[参与开发](#参与开发)

</div>

## 动作图鉴

天素罗是一只跟随鼠标的毛绒桌宠。慢慢移动鼠标，她会转身跟上。突然甩远，她会哭着跑过来，跑到一半还能起跳。

<table>
<tr>
<td align="center" width="33%"><img src="docs/media/snack.gif" width="192" alt="天素罗捧着薯片慢慢吃"><br><b>吃薯片</b><br>停下鼠标 3 秒</td>
<td align="center" width="34%"><img src="docs/media/typing.gif" width="192" alt="天素罗一边哭一边敲键盘"><br><b>敲键盘</b><br>试着打几个字</td>
<td align="center" width="33%"><img src="docs/media/fall.gif" width="192" alt="天素罗转晕后倒下又爬起来"><br><b>小脑袋特别晕</b><br>快速画 2 圈</td>
</tr>
</table>

<details>
<summary><b>查看 Windows 版全部 13 个动作的触发方法</b></summary>

| 试试这样做 | 天素罗的反应 |
| --- | --- |
| 缓慢移动鼠标、改变方向 | 走路、转身 |
| 快速移动、突然甩远 | 哭着跑、猛跳，追逐途中哭声连续播放 |
| 按住左键或右键 | 分别抬左脚、抬右脚 |
| 按下中键 | 原地跳 |
| 按住左键或右键拖动 | 注视鼠标 |
| 向上或向下滚动滚轮 | 分别顺时针、逆时针转身 |
| 暂停操作 | 吃薯片，随机说一句待机语音 |
| 快速画圈 | 晕倒，歇一会儿再追上来 |
| 输入文字 | 敲键盘 |

上方动图使用默认触发条件。待机时长和画圈灵敏度都能在设置中调整。

</details>

## 快速开始

| [浏览器体验](https://jikoschnee.github.io/my-cursor/) | [Windows 10 / 11 · x64](https://github.com/JikoSchnee/my-cursor/releases/latest) |
| --- | --- |
| 打开网页，在页面里移动鼠标。底部可以试动作、试听语音或切换全屏。 | 下载 `Cry.exe`，放到可写文件夹后双击。程序内含桌宠、控制面板、动画和语音。 |
| 右上角切换白天与夜晚，关闭页面即可结束。 | 左键点击托盘图标打开控制面板，右键可以暂停或退出。 |

## 控制面板

<div align="center"><img src="docs/media/panel.png" width="820" alt="动作预览、单个动作音量滑块及底部总音量"></div>

- **动作**　点小图试听对应语音。小图滑块单独调节动作音量，底栏控制总音量。
- **设置**　调整桌宠大小、待机时长、跟随距离和画圈灵敏度。
- **显示**　选择哪些窗口需要避让，配置全屏时的显示行为。

## 常见问题

<details>
<summary>如何检查下载文件是否完整？</summary>

从[同一版本](https://github.com/JikoSchnee/my-cursor/releases/latest)下载 `SHA256SUMS.txt`，在下载目录打开 PowerShell，运行下方命令后与文件里的摘要比对。

```powershell
Get-FileHash .\Cry.exe -Algorithm SHA256
```

</details>

<details>
<summary>怎样更新、回退或迁移设置？</summary>

桌宠启动时自动检查正式版，离线也能运行。发现新版后，点击控制面板左下角的版本按钮并确认。程序会核对下载文件的 SHA-256 和版本号，再覆盖更新并重启。

回退前请退出桌宠，保留当前程序，将同目录的 `Cry.exe.bak` 改名为 `Cry.exe`。迁移设置时复制 `%LOCALAPPDATA%\Suluo` 下的 `settings.txt` 和 `volume.csv`。

</details>

## 参与开发

> [!TIP]
> **欢迎提交 PR！** 可以从一个小改动开始，比如优化一次转身、改进小屏布局，或为一个动作补上回归测试。[反馈问题](https://github.com/JikoSchnee/my-cursor/issues/new) · [查看 PR](https://github.com/JikoSchnee/my-cursor/pulls) · [发起 PR](https://github.com/JikoSchnee/my-cursor/compare)

| 想改哪里 | 从这里开始 |
| --- | --- |
| 追逐、转向、手势 | [Motion.cs](Motion.cs) · [Pet.cs](Pet.cs) |
| 面板、语音与混音 | [Panel.cs](Panel.cs) · [SoundPage.cs](SoundPage.cs) · [Voice.cs](Voice.cs) |
| 版本检查与安装 | [Updates.cs](Updates.cs) · [Replace.cs](Replace.cs) |
| 网页交互 | [web/](web/) · [网页部署](.github/workflows/pages.yml) |
| 自动测试与打包 | [Tests.cs](Tests.cs) · [Windows 构建](.github/workflows/windows.yml) |

<details>
<summary><b>本地构建、测试与发布</b></summary>

Fork 仓库并新建分支。Windows x64 版使用 .NET Framework 自带的 C# 编译器。预渲染资源已随仓库提供。

```powershell
.\start.cmd test
.\start.cmd build
.\build\Cry.exe --panel
```

只改网页时，在仓库根目录执行以下命令，打开 http://localhost:8000 即可预览。

```sh
python -m http.server 8000 --directory web
```

提交 PR 时写明改动和验证方法。界面改动欢迎附图，新增素材请注明出处和许可。

主分支和 PR 自动构建 Windows 程序。维护者推送 `v主版本.次版本.修订号` 标签后，Actions 会写入版本号并在测试通过后发布程序和校验值。主分支的 `web/` 变更自动部署至 GitHub Pages。

</details>

## 许可与致谢

原创部分使用 [MIT + NO CLAUDE License（MITNC-1.0）](LICENSE)。第 2 条排除 Anthropic 及条款定义的关联方，独立用户为自身目的选用工具的说明见第 2(c) 条。[上游协议原文](https://github.com/the-shop/mitnc/blob/main/versions/MITNC-1.0/LICENSE)

灵感来自 Bitan Paul 的 Cat Cursor。本项目为非官方二次创作，角色、美术、语音及第三方图标的权利归各自权利人所有。请参阅[语音出处](Voices/sources.txt)和[图标许可](icons-license.txt)。
