<p align="center"><img src="screenshots/pulse-en.gif" width="100%" alt="Codex Pulse for Stream Dock — limits, reset times and usage on four keys"></p>

<p align="center">
<a href="https://github.com/dequrio/codex-pulse/releases/latest"><img src="https://img.shields.io/github/v/release/dequrio/codex-pulse?color=13786b&amp;label=Release" alt="Release"></a>
<img src="https://img.shields.io/badge/Windows-x64-1466a0" alt="Windows x64">
<a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-13786b" alt="GPL-3.0-only"></a>
<a href="README.ru.md"><img src="https://img.shields.io/badge/Language-EN%20%2F%20RU-1466a0" alt="EN / RU"></a>
<a href="https://github.com/dequrio/codex-pulse/stargazers"><img src="https://img.shields.io/github/stars/dequrio/codex-pulse?style=flat&amp;color=13786b" alt="Stars"></a>
</p>

<p align="center"><a href="https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse.zip"><b>Download v1.0.1</b></a> · <a href="https://github.tr0llik.ru/codex-pulse/"><b>Interactive demo</b></a> · <a href="README.ru.md"><b>Русский</b></a> · <a href="CHANGELOG.md"><b>Release notes</b></a> · <a href="LICENSE"><b>GPL-3.0-only</b></a></p>

**Codex Pulse for Stream Dock** puts your Codex usage on AJAZZ keys. The examples below use sample data.

## Four actions for your keys

<table>
<tr><td width="100" align="center"><img src="screenshots/en-0.png" width="80" alt="Limits"></td><td><strong>Limits</strong><br>Show your 5-hour and weekly limits as rings or bars. Press to see both reset times.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/en-1.png" width="80" alt="Daily Tokens"></td><td><strong>Daily Tokens</strong><br>Track today, yesterday or the day before. Pin a date to keep it on screen.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/en-2.png" width="80" alt="Activity"></td><td><strong>Activity</strong><br>Check your current streak, personal best, total tokens or longest turn.</td></tr>
<tr><td width="100" align="center"><img src="screenshots/en-3.png" width="80" alt="Credits"></td><td><strong>Credits</strong><br>See your balance and available resets if your account reports them.</td></tr>
</table>

## How updates work

Local Codex logs update limits without network requests. The first visible key triggers a shared online refresh at startup, even in manual mode. Sync runs every **15 minutes** by default while keys are visible. Press any Codex Pulse key to refresh all visible actions.

## Install on Windows

Windows x64 · .NET Framework 4.8 · AJAZZ Stream Dock · Codex

1. Install AJAZZ Stream Dock and sign in to the Codex desktop app. Manual refresh requires the Windows app package named OpenAI.Codex with a compatible bundled app-server.
2. Download [CodexPulse.zip](https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse.zip) or build it below. Quit Stream Dock from the system tray.
3. Extract the folder named com.dequrio.codexpulse.sdPlugin into `%APPDATA%\HotSpot\StreamDock\plugins`. Check that manifest.json sits directly inside the .sdPlugin folder.
4. Start Stream Dock and drag **Codex Pulse → Limits** onto a key.

If you used a preview build with a different plugin ID, add the new Codex Pulse actions to your profile. Keep the previous profile until you have verified the new keys.

## Language / Язык

Choose **Advanced → Language (all)** on any key. One preference applies to every Codex action and profile for this Windows user. It is stored in `%LOCALAPPDATA%\CodexPulse\language.txt`. The plugin starts in English unless a preference has been saved. Stream Dock controls the action list tooltips separately.

Откройте любую кнопку Codex и выберите **Advanced → Language (all) → Russian**. Язык общий для всех кнопок и профилей. Подсказки в списке действий зависят от языка Stream Dock. Переводятся настройки, подписи на экране и сообщения о состоянии. Названия групп предоставляет Codex.

![Русская версия](screenshots/ru.png)

## Key settings

![Remaining usage](screenshots/preview.png) ![Local reset times](screenshots/reset.png)

The **5h** and **7d** windows use local 24-hour reset times and DD.MM dates.

Expand **Advanced** for online sync, connection testing and, for quotas, the group and warning thresholds. Existing Limits keys with a statistics or credit view keep their saved mode.



![Two rings](screenshots/rings.png) ![Used with countdown](screenshots/used.png) ![Single window](screenshots/single.png)

Select a key in Stream Dock to configure it. New keys show both windows as rings with remaining percentages and a reset countdown. Daily Tokens defaults to Today and Activity to Current streak. Each key can use its own settings.

| Setting | Options |
| --- | --- |
| Window | Both windows, primary or secondary |
| Limit group | Shown only when an online refresh reports multiple groups |
| Indicator | Horizontal bars or rings |
| Percentage | Remaining or used. Warning colors always reflect remaining capacity. |
| Reset | Local date and 24-hour time or countdown. Press a dual key to see both times. |
| Thresholds | Amber at 20% remaining and red at 10% by default. Choose a lower critical threshold than the warning threshold. |
| Online sync | Every 15 minutes by default. Other options are manual, 5 or 30 minutes. Choose Advanced → Online sync (all) on any key. One schedule applies to all actions and profiles for this Windows user. It runs only while a Codex key is visible. Previous per-key schedules are ignored. Existing global settings are preserved. Local log monitoring is unchanged. |

Press a key or click **Refresh / test connection** after choosing a new data source. After a key press, confirmation lasts three seconds on single-window and statistics keys. The dual-window view shows reset details for ten seconds after refresh. Single-window keys keep the gauge, percentage and reset time visible. No credits are spent or resets applied by this action.

- **Daily tokens** follows Today, Yesterday or Day before yesterday in local time. Choose Custom date and enter YYYY-MM-DD or DD.MM.YYYY to pin a date. Only days reported by Codex are available. Missing data is shown as unavailable. Press the key to refresh on demand.
- **Activity** supports current and best streaks, lifetime and peak daily tokens, and longest turn in days, hours, minutes and seconds.
- **Credits** shows the reported balance, available reset count and a spend-cap warning when supplied.
- **SYNC …** means pending. **✓** confirms the quota request succeeded. Extra statistics depend on account and client support. A dash or unavailable message indicates missing data.
- Readings at least 15 minutes old show their age, such as **1h ago** or **25m ago**. **SYNC !** means refresh failed. Check sign-in and connectivity. Local logs can belong to a prior login on a shared computer.

## Data and privacy

Local monitoring uses a file watcher and checks tracked file sizes once per minute while keys are visible. This catches appends even when Windows delays modification timestamps. Only changed logs are read after initialization. Clock and age updates do not need new log entries. Manual or scheduled refreshes launch the official Codex app-server and call account/rateLimits/read. Visible Daily Tokens and Activity cards share account/usage/read. Log changes never trigger online requests. On plugin startup, the first visible Codex keys trigger one shared refresh after a one-second delay, even in manual mode. Manual mode disables subsequent scheduled sync. Account data may lag behind local activity. The client can contact OpenAI using its existing sign-in. No separate API key or model prompt is required. Group and activity data are kept in memory.

## Acknowledgments

The feature set was inspired by [LimitBeacon](https://github.com/jelicanin/limitbeacon-streamdeck) by Milan Jelicanin. This independent C# implementation targets AJAZZ keypad actions. Elgato dial hardware, swipe animations and Neo Infobar are not supported.


## Build

On 64-bit Windows with .NET Framework 4.8, run the following in PowerShell from the repository root.

```powershell
.\build.ps1
```

The script compiles Pulse.cs and creates the installable `CodexPulse.zip`, the separate `CodexPulse-source.zip` and `SHA256SUMS.txt`. The executable is unsigned. The plugin reads session files under `CODEX_HOME\sessions` or `%USERPROFILE%\.codex\sessions` and sends button images to Stream Dock over localhost.

Independent project. Tested with a simulated Stream Dock connection on Windows. Hardware compatibility may vary.

## License

Codex Pulse is licensed under the [GNU General Public License, version 3 only](LICENSE) (SPDX: GPL-3.0-only). It comes without warranty. Download the [corresponding source and build script](https://github.com/dequrio/codex-pulse/releases/download/v1.0.1/CodexPulse-source.zip) separately.


<p align="center"><a href="https://github.com/dequrio">dequrio</a> · <a href="LICENSE">GPL-3.0-only</a> · <a href="https://github.com/jelicanin/limitbeacon-streamdeck">LimitBeacon</a></p>
