![ChargeTray · Windows 11](docs/banner.svg)

<div align="center">

**Русский** · [English](README.en.md)　 · 　[Сборки](https://github.com/swagshk/ChargeTray/actions/workflows/build.yml)　 · 　[MIT](LICENSE)

</div>

**ChargeTray показывает заряд мышей, клавиатур и гарнитур рядом с часами Windows 11.** Показания обновляются каждые 15 секунд. Отдельного окна нет.

## Запуск

1. [Скачай ChargeTray.exe](https://github.com/swagshk/ChargeTray/releases/latest/download/ChargeTray.exe) и сохрани в постоянной папке.
2. Запусти файл на Windows 11 x64. Для обновления старой версии сначала выбери **Выход** в меню индикатора.
3. Правый клик открывает список устройств, ручное обновление и автозапуск. Левый клик ничего не открывает.

На основной панели задач помещаются до четырёх индикаторов. Остальные показания доступны в меню. Если видишь прочерк, разбуди устройство и подожди 15 секунд.

## Совместимость

| Источник | Что поддерживается |
| --- | --- |
| Windows Plug and Play | Bluetooth и USB, если драйвер сообщает процент заряда. Windows может сохранять последнее значение. |
| USB HID | Стандартное поле Battery Strength в доступном для чтения Feature Report |
| Проверено на ПК | WLMouse Beast X Mini Pro 8K (`36A7:A868`) и HyperX Cloud Alpha Wireless (`03F0:098D`) |

Некоторые приёмники 2,4 ГГц используют закрытый протокол. Для них требуется отдельная поддержка. Проводные устройства без аккумулятора не показывают заряд.

**Сборка из исходников** — запусти `build.cmd` с .NET Framework 4.8. Результат появится в `bin\ChargeTray.exe`.


## Авторы

[swagshk](https://github.com/swagshk) — идея, дизайн и тестирование на устройствах. **OpenAI Codex** — ИИ-соавтор кода и документации.

Источники по протоколам USB HID · [alphabat](https://github.com/csmith/alphabat) · [Battery / WLMouse](https://github.com/ahizechi/Battery/blob/main/src/drivers/wlmouse.cpp)
