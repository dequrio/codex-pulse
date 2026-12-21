<p align="center"><img src="screenshots/pulse-ru.gif" width="100%" alt="Codex Pulse for Stream Dock — лимиты, время сброса и статистика на четырёх кнопках"></p>

<p align="center">
<a href="https://github.com/dequrio/codex-pulse/releases/latest"><img src="https://img.shields.io/github/v/release/dequrio/codex-pulse?color=13786b&amp;label=Release" alt="Release"></a>
<img src="https://img.shields.io/badge/Windows-x64-1466a0" alt="Windows x64">
<a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-13786b" alt="GPL-3.0-only"></a>
<a href="README.md"><img src="https://img.shields.io/badge/Language-EN%20%2F%20RU-1466a0" alt="EN / RU"></a>
<a href="https://github.com/dequrio/codex-pulse/stargazers"><img src="https://img.shields.io/github/stars/dequrio/codex-pulse?style=flat&amp;color=13786b" alt="Stars"></a>
</p>

<p align="center"><a href="https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse.zip"><b>Скачать v1.0.1</b></a> · <a href="https://github.tr0llik.ru/codex-pulse/ru.html"><b>Демонстрация</b></a> · <a href="README.md"><b>English</b></a> · <a href="LICENSE"><b>GPL-3.0-only</b></a></p>

**Codex Pulse for Stream Dock** выводит статистику Codex на кнопки AJAZZ. На иллюстрациях показаны демонстрационные данные.

## Четыре действия для кнопок

<table>
<tr><td width="100" align="center"><img src="screenshots/ru-0.png" width="80" alt="Limits"></td><td><strong>Limits</strong><br>Следите за лимитами на 5 часов и неделю. Нажмите, чтобы увидеть время сброса обоих лимитов.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/ru-1.png" width="80" alt="Daily Tokens"></td><td><strong>Daily Tokens</strong><br>Выберите сегодня, вчера или позавчера. Можно закрепить конкретную дату.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/ru-2.png" width="80" alt="Activity"></td><td><strong>Activity</strong><br>Смотрите текущую или рекордную серию, общее число токенов или самый долгий запрос.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/ru-3.png" width="80" alt="Credits"></td><td><strong>Credits</strong><br>Проверьте баланс и доступные сбросы, если эти данные есть в вашем аккаунте.</td></tr>
</table>

## Как обновляются данные

Язык и интервал общие. При появлении кнопок после запуска плагин один раз обновляет данные через Codex, даже в ручном режиме. Затем можно обновлять их вручную или каждые 5, 15 либо 30 минут. По умолчанию выбран интервал 15 минут. Изменения локальных журналов обновляют лимиты без интернет-запросов.

Нажатие на любую кнопку плагина обновляет все видимые действия. В режиме двух периодов время сброса видно 10 секунд. На остальных кнопках подтверждение появляется на 3 секунды.

## Установка

Windows x64 · .NET Framework 4.8 · AJAZZ Stream Dock · Codex

1. Установите AJAZZ Stream Dock и войдите в настольное приложение Codex для Windows. Для синхронизации нужен встроенный Codex App Server.
2. Скачайте [CodexPulse.zip](https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse.zip). Закройте Stream Dock через трей. Скопируйте папку `com.dequrio.codexpulse.sdPlugin` из CodexPulse.zip в `%APPDATA%\HotSpot\StreamDock\plugins`. Внутри неё должен сразу находиться manifest.json.
3. Запустите Stream Dock. В категории **Codex Pulse** перетащите действие на кнопку. В **Advanced → Language (all)** выберите **Russian**.
4. Если использовали тестовую версию с другим идентификатором, добавьте кнопки заново. Сохраните старый профиль до проверки.

## Настройки кнопок

![Кольца](screenshots/ru.png)

В разделе **Дополнительно** можно выбрать ручное обновление или общий таймер. Для лимитов доступны кольца и полосы, остаток или расход, местное время сброса или обратный отсчёт. По умолчанию предупреждение появляется при остатке 20%, критический уровень — 10%. Для закрепления дня в Daily Tokens введите дату в формате ДД.ММ.ГГГГ или ГГГГ-ММ-ДД. В Activity также доступен дневной рекорд по токенам.

## Сборка и лицензия

[Исходники и скрипт сборки](https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse-source.zip) доступны отдельным архивом. Для установки нужен только `CodexPulse.zip`.

Сборка из корня проекта в PowerShell — `.\build.ps1`. Исполняемый файл без цифровой подписи. Проект независимый. Совместимость с конкретной моделью панели может различаться.


Идея функций основана на [LimitBeacon](https://github.com/jelicanin/limitbeacon-streamdeck) Милана Елицанина. Реализация для AJAZZ написана на C#.

<p align="center"><a href="https://github.com/dequrio">dequrio</a> · <a href="LICENSE">GPL-3.0-only</a> · <a href="https://github.com/jelicanin/limitbeacon-streamdeck">LimitBeacon</a></p>
