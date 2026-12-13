# Snow Tale · Kar Masalı 1.4

[Download for Windows](https://kar-masali.prettygardenia282765.chatgpt.site/KarMasali-Setup.exe) · [Website](https://kar-masali.prettygardenia282765.chatgpt.site/) · [Türkçe](README.md) · [MIT](LICENSE)

Snow falls on your Windows desktop and collects on exposed window ledges and above the taskbar. Turn a drift into a snowman or send a little plow across the screen. The tracks turn with the vehicle's motion. Snow packs against the blade, rolls down the pile and tumbles off the edge.

![A snowman on a window ledge and a plow above the taskbar](docs/Masaustu.png)

## Get started

Use Windows 10 version 1607 or later, or Windows 11, with .NET Framework 4.8. Run the installer and launch Snow Tale from the Start menu. It installs for the current user, runs offline and does not add a Windows startup entry. The installer is unsigned. Compare your download with the [published SHA-256 checksum](https://kar-masali.prettygardenia282765.chatgpt.site/SHA256SUMS.txt).

- Left-click the plow to clear the taskbar. Click again once it parks to send it back.
- Right-click the plow or click the tray snowflake to change snowfall, frame rate and accumulation.
- Turn on **Auto plow** and use the arrows to choose 30 seconds or 1, 2, 5, 10, 15 or 30 minutes. The menu shows the countdown. Auto plow is off by default and remembers your settings.
- Choose **Build a snowman** and click a highlighted drift. Press Esc to cancel. Right-click a snowman to turn it back into snow.
- Choose **Pause** to hide the overlay or **Exit** to close it. To uninstall, exit first and remove Snow Tale under Windows Settings → Apps.

You can still plow manually at any time. After each pass the countdown restarts when the plow parks. It pauses while you place a snowman, disable snow on the taskbar or pause the app. Switching off **Auto plow** lets the current pass finish.

Only the primary display is used. Leave room above a window for snow to accumulate. Automatic frame rate follows the display refresh rate. Actual FPS depends on workload. Settings are stored under `%LOCALAPPDATA%\KarMasali\ayarlar.txt`.

The app reads the Windows display language on launch. It supports English, Turkish, German, French, Italian, Portuguese, Russian and Spanish. Other languages fall back to English. The setup wizard uses Turkish or English.

## Build and test

Run from the repository root in PowerShell on Windows.

```powershell
.\build.ps1 -Test
.\installer\build.ps1 -Test
```

The first script uses the .NET Framework compiler and creates a portable `KarMasali.exe`. The optional installer step downloads and checks the portable NSIS compiler, tests both language variants in temporary directories and writes the installer and checksum to `release`. Supply `-Compiler` with a local path to `makensis.exe` for an offline build. Copy these two release files into `website` to test the static download page.

Use `.\build.ps1 -Benchmark` to measure frame times on a Windows desktop with GPU acceleration. The main overlay uses Direct2D and DirectComposition with a System.Drawing fallback. The frame clock, snow simulation and window detection live in [src](src).

## Contributing

[Report issues](https://github.com/sunofl/kar-masali/issues) with the steps to reproduce, your Windows version, display scaling and refresh rate. Remove personal information from screenshots. For changes to the snow simulation or controls, add a regression test under [tests](tests) and run the suite before opening a pull request.
