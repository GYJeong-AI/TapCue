[![English](docs/images/language-en-active.svg)](README.md) [![한국어](docs/images/language-ko-idle.svg)](README.ko.md) [![日本語](docs/images/language-ja-idle.svg)](README.ja.md) [![简体中文](docs/images/language-zh-CN-idle.svg)](README.zh-CN.md)

# <img src="src/TapCue.png" width="42" alt=""> TapCue

TapCue watches a Windows application for an image, label or button and clicks the area you choose. For example, it can open a report as soon as “Export complete” appears.

## Get started

**[Download TapCue.exe for Windows x64](https://github.com/GYJeong-AI/TapCue/releases/latest/download/TapCue.exe)** and open it. No installer is required. The app is unsigned, so Windows may show a warning. Check the file against the SHA-256 on the [release page](https://github.com/GYJeong-AI/TapCue/releases/latest).

1. Select **Practice → Run** and confirm. Bring the practice window to the front and leave the mouse still. TapCue clicks START and FINISH, then stops.
2. **Full screen** is selected by default. Choose a monitor or a window, check the outline and select **Capture**. Draw a **Find** box around a distinctive detail and a **Click** box inside the button.
3. Set the scan interval and click count, then check **Preview** before you run. Link a second scene to react immediately when the next screen appears.

![Editing a click area in TapCue](images/editor-en.png)

**Ctrl + Alt + F8** stops the session. **Ctrl + Alt + F10** pauses or resumes it.

In full-screen mode, switch to the intended window before the countdown ends. Clicks stay inside that window and pause if it loses focus. Select the crosshair to see the capture area again.

TapCue follows the Windows display language. Use the top-right language menu to change it or restore **System default**.

Text is matched by appearance. Add an alternate image if the layout or typeface changes. Profiles include the images you add. Check them before sharing and only automate tasks where permitted.

![About TapCue and third-party licenses](images/about-en.png)

[Build and test](BUILD.md) · [Updates](https://github.com/GYJeong-AI/TapCue/releases) · [Report a problem or request a feature](https://github.com/GYJeong-AI/TapCue/issues) · [Developer](https://gyjeong-ai.github.io/)
