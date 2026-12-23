![ChargeTray · Windows 11](docs/banner.svg)

<div align="center">

**Русский** · [English](README.en.md)　 · 　[Сборки](https://github.com/ivanovalexander121-source/ChargeTray/actions/workflows/build.yml)　 · 　[MIT](LICENSE)

</div>

**ChargeTray показывает заряд мыши и наушников рядом с часами Windows 11.** Слева от стрелки трея видны два процента. Программа опрашивает USB-приёмники каждые 15 секунд и работает без отдельного окна.

## Первый запуск

1. Скачай исходники через **Code → Download ZIP** и распакуй архив.
2. Запусти `build.cmd` на Windows 11 x64 с .NET Framework 4.8. Сборка использует системный компилятор C#.
3. Открой `bin\ChargeTray.exe`. Для автозапуска нажми правой кнопкой на проценты и выбери **Запускать при входе в Windows**.

В этом же меню можно обновить показания вручную или выйти. Левый клик ничего не открывает.

## Проверенные устройства

| Устройство | Подключение | USB VID:PID |
| --- | --- | --- |
| WLMouse Beast X Mini Pro | USB 8K | `36A7:A868` |
| HyperX Cloud Alpha Wireless | USB | `03F0:098D` |

**Вместо процента прочерк?** Подвигай мышью или включи наушники и подожди 15 секунд. Если устройство не отвечает, переподключи приёмник. Индикаторы размещены поверх панели задач основного монитора и могут скрываться в полноэкранном режиме.

## Авторы

[ivanovalexander121-source](https://github.com/ivanovalexander121-source) — идея, дизайн и тестирование на устройствах. **OpenAI Codex** — ИИ-соавтор кода и документации.

Источники по протоколам USB HID · [alphabat](https://github.com/csmith/alphabat) · [Battery / WLMouse](https://github.com/ahizechi/Battery/blob/main/src/drivers/wlmouse.cpp)
