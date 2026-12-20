# Codex Pulse for Stream Dock

[Download v1.0.0](https://raw.githubusercontent.com/dequrio/codex-pulse-streamdock/v1.0.0/docs/CodexPulse.zip) · [Interactive demo](https://dequrio.github.io/codex-pulse-streamdock/) · [Русский](README.ru.md) · [Release notes](CHANGELOG.md) · [GPL-3.0-only](LICENSE)

Codex Pulse puts your Codex limits, daily tokens, activity and credits on AJAZZ Stream Dock keys. Press a key to refresh all visible actions using your Codex desktop sign-in.

**Windows x64 · English and Russian · v1.0.0**

Download CodexPulse.zip from Releases or run the build script below.

![Remaining usage](screenshots/preview.png) ![Local reset times](screenshots/reset.png)

The screenshots use sample data. **5h** and **7d** show the percentage remaining in each window. Reset dates use **DD.MM** and local 24-hour time.

## Install on Windows

1. Install AJAZZ Stream Dock and sign in to the Codex desktop app. Manual refresh requires the Windows app package named OpenAI.Codex with a compatible bundled app-server.
2. Download CodexPulse.zip from a release or build it below. Quit Stream Dock from the system tray.
3. Extract the folder named com.dequrio.codexpulse.sdPlugin into `%APPDATA%\HotSpot\StreamDock\plugins`. Check that manifest.json sits directly inside the .sdPlugin folder.
4. Start Stream Dock and drag **Codex Pulse → Limits** onto a key.

If you used a preview build with a different plugin ID, add the new Codex Pulse actions to your profile. Keep the previous profile until you have verified the new keys.

## Language / Язык

Choose **Advanced → Language (all)** on any key. One preference applies to every Codex action and profile for this Windows user. It is stored in `%LOCALAPPDATA%\CodexPulse\language.txt`. The plugin starts in English unless a preference has been saved. Stream Dock controls the action list tooltips separately.

Откройте любую кнопку Codex и выберите **Advanced → Language (all) → Russian**. Язык общий для всех кнопок и профилей. Подсказки в списке действий зависят от языка Stream Dock. Переводятся настройки, подписи на экране и сообщения о состоянии. Названия групп предоставляет Codex.

![Русская версия](screenshots/ru.png)

## Actions

Drag an action from **Codex** onto each key. All four actions share the same plugin and connection.

| Action | Main controls |
| --- | --- |
| Limits | Window, indicator, remaining or used percentage, reset format |
| Daily Tokens | Usage date |
| Activity | Streaks, token totals, records or longest turn |
| Credits | Balance and available resets |

Expand **Advanced** for online sync, connection testing and, for quotas, the group and warning thresholds. Existing Limits keys with a statistics or credit view keep their saved mode.

## Key settings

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

The script compiles Pulse.cs and creates CodexPulse.zip. The executable is unsigned. The plugin reads session files under `CODEX_HOME\sessions` or `%USERPROFILE%\.codex\sessions` and sends button images to Stream Dock over localhost.

Independent project. Tested with a simulated Stream Dock connection on Windows. Hardware compatibility may vary.

## License

Codex Pulse is licensed under the [GNU General Public License, version 3 only](LICENSE) (SPDX: GPL-3.0-only). It comes without warranty. The release archive includes the corresponding source and build script in the source folder.

