![ChargeTray · Windows 11](docs/banner.svg)

<div align="center">

[Русский](README.md) · **English**　 · 　[Builds](https://github.com/swagshk/ChargeTray/actions/workflows/build.yml)　 · 　[MIT](LICENSE)

</div>

**ChargeTray shows mouse, keyboard and headset battery levels next to the Windows 11 clock.** It checks every 15 seconds and runs without a separate window.

## Getting started

1. [Download ChargeTray.exe](https://github.com/swagshk/ChargeTray/releases/latest/download/ChargeTray.exe) to a permanent folder.
2. Run it on Windows 11 x64. To update an existing copy, quit it first using **Выход**.
3. Right-click for all readings, refresh (**Обновить сейчас**) and startup (**Запускать при входе в Windows**). Left-click does nothing.

The primary taskbar displays up to four readings. The menu lists the rest. If you see a dash, wake the device and wait 15 seconds.

## Compatibility

| Source | Coverage |
| --- | --- |
| Windows Plug and Play | Bluetooth and USB peripherals whose drivers report a percentage. Windows may cache the last value. |
| USB HID | Standard Battery Strength in a readable Feature Report |
| Hardware tested | WLMouse Beast X Mini Pro 8K (`36A7:A868`) and HyperX Cloud Alpha Wireless (`03F0:098D`) |

Some proprietary 2.4 GHz receivers require a dedicated driver in ChargeTray. Wired devices without batteries have no percentage to show.

**Build from source** by running `build.cmd` with .NET Framework 4.8. The output is `bin\ChargeTray.exe`.


## Credits

[swagshk](https://github.com/swagshk) designed the app and guided hardware testing. **OpenAI Codex** was the AI co-creator for code and documentation.

USB HID protocol references · [alphabat](https://github.com/csmith/alphabat) · [Battery / WLMouse](https://github.com/ahizechi/Battery/blob/main/src/drivers/wlmouse.cpp)
