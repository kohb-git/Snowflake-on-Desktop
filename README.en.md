# snowlit

[Русский](README.md) · **English**

Snow for your Windows desktop. Flakes settle on window frames, string lights sway when you move a window, and a tractor loads snow into a tipper along the bottom of the screen.

[Stable release for Windows](https://github.com/kohb-git/Snowflake-on-Desktop/releases/latest) · **[Download Snowlit 2.0 Beta 1 for Windows (.exe)](https://github.com/kohb-git/Snowflake-on-Desktop/releases/download/v2.0.0-beta.1/Snowlit-2.0.0-beta.1.exe)**

To try all four seasons, quit Snowlit from the system tray and run the downloaded EXE. [Beta release notes](https://github.com/kohb-git/Snowflake-on-Desktop/releases/tag/v2.0.0-beta.1)

![Snow collecting on a window, glowing lights and a tractor loading a truck](docs/media/snowlit-preview.gif)

[Changelog](CHANGELOG.md) · [Report an issue](https://github.com/kohb-git/Snowflake-on-Desktop/issues)

The animation uses the current snowlit renderer in a staged desktop scene.

## Getting started

1. Download the EXE under **Assets** in the latest release. Save it in a writable folder and launch it.
2. Right-click the snowflake in the notification area and choose **Настройки…** (Settings). The **Экраны** (Displays) tab lets you keep snow on one monitor and lights on another.
3. Double-click the tray icon to pause animation. To hide the effects temporarily, choose **Снег** and select 30 minutes or two hours.

## Things to try

- **Move a window.** The light cord follows the frame while the bulbs sway. Adjust the offset and sag in the preview. Lights appear on non-maximized windows.
- **Let the snow build up.** After roughly two minutes with enough snow on the ground, a plow, a tractor with a tipper, and a car that can get stuck take turns crossing the screen.
- **Inspect your displays.** Choose **Справка и обновления → Проверить экраны…** for monitor coordinates, scaling, and effect status. Copy the report when filing a display issue.

## Updates

Choose **Справка и обновления → Проверить обновления…** (Check for updates) and confirm. Since version 1.1.1, snowlit verifies the download against the release asset’s SHA-256, replaces the executable in place, and restarts. **Справка и обновления → Что нового?** (What’s new?) opens the GitHub notes for the installed version.

[Build instructions, tests, and source history](docs/DEVELOPMENT.md)
