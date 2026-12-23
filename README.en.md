![ChargeTray · Windows 11](docs/banner.svg)

<div align="center">

[Русский](README.md) · **English**　 · 　[Builds](https://github.com/ivanovalexander121-source/ChargeTray/actions/workflows/build.yml)　 · 　[MIT](LICENSE)

</div>

**ChargeTray puts mouse and headset battery levels next to the Windows 11 clock.** Both percentages sit to the left of the tray arrow. The app checks the USB receivers every 15 seconds and runs without a separate window.

## Getting started

1. Select **Code → Download ZIP** and extract the archive.
2. Run `build.cmd` on Windows 11 x64 with .NET Framework 4.8. It uses the system C# compiler.
3. Open `bin\ChargeTray.exe`. To start at sign-in, right-click the percentages and select **Запускать при входе в Windows**.

The menu is in Russian. Choose **Обновить сейчас** to refresh or **Выход** to quit. Left-clicking does nothing.

## Tested devices

| Device | Connection | USB VID:PID |
| --- | --- | --- |
| WLMouse Beast X Mini Pro | USB 8K | `36A7:A868` |
| HyperX Cloud Alpha Wireless | USB | `03F0:098D` |

**Seeing a dash?** Move the mouse or turn on the headset and wait 15 seconds. If the device still does not respond, reconnect its receiver. The indicators use an overlay on the primary taskbar and may hide in full-screen mode.

## Credits

[ivanovalexander121-source](https://github.com/ivanovalexander121-source) designed the app and guided hardware testing. **OpenAI Codex** was the AI co-creator for code and documentation.

USB HID protocol references · [alphabat](https://github.com/csmith/alphabat) · [Battery / WLMouse](https://github.com/ahizechi/Battery/blob/main/src/drivers/wlmouse.cpp)
