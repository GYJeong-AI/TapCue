[![English](docs/images/language-en-idle.svg)](README.md) [![한국어](docs/images/language-ko-idle.svg)](README.ko.md) [![日本語](docs/images/language-ja-idle.svg)](README.ja.md) [![简体中文](docs/images/language-zh-CN-active.svg)](README.zh-CN.md)

# <img src="src/TapCue.png" width="42" alt=""> TapCue

TapCue 是一款 Windows 任务自动化工具。当屏幕上出现指定的文字或图像时，它会点击你选定的区域。例如，报表导出完成后，自动点击“查看结果”。

## 下载与运行

**[下载 Windows x64 版 TapCue.exe](https://github.com/GYJeong-AI/TapCue/releases/latest/download/TapCue.exe)**，双击即可运行，无需安装。此版本未签名，Windows 可能会显示警告。可在[发布页](https://github.com/GYJeong-AI/TapCue/releases/latest)核对 SHA-256。

1. 选择**练习 → 运行**并确认。将练习窗口置于前台，保持鼠标不动。程序会依次点击 START 和 FINISH，然后停止。
2. 默认选择**全屏**。选择显示器或窗口，确认边框后点击**截图**。用**查找**框选文字或图标，用**点击**框选按钮内部。
3. 设置检查间隔和点击次数，用**预览**确认位置。如果要在画面切换后继续操作，请选择**添加下一场景**。

![编辑点击区域](images/editor-zh-CN.png)

按 **Ctrl + Alt + F8** 停止，按 **Ctrl + Alt + F10** 暂停或继续。

全屏模式下，请在倒计时结束前切换到目标窗口。程序只在该窗口内点击，切换到其他窗口时会暂停。点击准星按钮可再次查看截图范围。

默认使用 Windows 显示语言。可在右上角切换语言，或选择**跟随系统**。

程序按外观匹配文字。字体或布局变化时，可添加备用图片。分享配置前请检查其中的图片，并仅在允许自动化的场景下使用。

![应用信息与许可](images/about-zh-CN.png)

[构建与测试](BUILD.md) · [更新](https://github.com/GYJeong-AI/TapCue/releases) · [反馈问题或建议功能](https://github.com/GYJeong-AI/TapCue/issues) · [开发者网站](https://gyjeong-ai.github.io/)
