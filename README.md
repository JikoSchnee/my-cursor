# 天素罗 · my-cursor

**[在线体验](https://jikoschnee.github.io/my-cursor/)** · [下载 Windows 桌宠](https://github.com/JikoSchnee/my-cursor/releases/latest) · [提交 PR](https://github.com/JikoSchnee/my-cursor/compare) · [反馈问题](https://github.com/JikoSchnee/my-cursor/issues)

天素罗会追着鼠标跑，停下来吃薯片，打字时敲键盘。试着让鼠标快速转几圈！

> **欢迎提交 PR！** 新动作、界面改进、性能优化和问题修复都很欢迎。请写明改动和验证方法，界面改动欢迎附图。

## 使用

网页版直接打开上面的在线体验。Windows x64 用户请在 Releases 下载 Cry.exe，放在自己有写入权限的文件夹内运行。左键点击托盘图标打开控制面板，右键可暂停或退出。桌宠、控制面板、动画与语音已合并到同一个程序。

## 更新

启动时自动查询本仓库的最新正式版。发现新版本时，点击控制面板左下角的版本按钮，确认后会下载更新。桌宠会核对 GitHub 的 SHA-256 摘要和程序版本，再原位替换并重启。旧程序保存为同目录下的 `Cry.exe.bak`。设置保存在 `%LOCALAPPDATA%Suluo`，离线时也可以使用。

## 参与开发

1. Fork 仓库并新建分支。在 Windows 10 或 11 x64 上运行 `start.cmd test`，使用系统自带的 .NET Framework 编译器构建并运行测试。
2. 运行 `start.cmd build` 生成 `buildCry.exe`。项目已包含预渲染资源。网页可在仓库根目录运行 `python -m http.server 8000 --directory web` 后用浏览器访问。
3. [提交 PR](https://github.com/JikoSchnee/my-cursor/compare)。添加素材请注明来源与许可。

主分支和 PR 自动构建 Windows 程序。维护者推送 `v主版本.次版本.修订号` 标签时，Actions 将版本写入程序，测试通过后自动发布可执行文件和 SHA-256 校验值。主分支的 `web/` 变更会自动部署至 GitHub Pages。

## 授权与致谢

原创代码使用 [MIT-NC 非商业许可](LICENSE)，仅供非商业使用。灵感来自 Bitan Paul 的 Cat Cursor。本项目为非官方二次创作，角色、素材与语音权利归各自权利人所有。详见[语音出处](Voices/sources.txt)及[图标许可](icons-license.txt)。
