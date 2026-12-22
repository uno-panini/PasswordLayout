<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/name-dark.svg">
    <img alt="PasswordLayout" src="docs/name-light.svg" width="370">
  </picture>
</h1>

<p align="center">
  Switch to English in password fields.<br>Restore your previous layout on exit.
</p>

<p align="center">
  <a href="https://github.com/uno-panini/PasswordLayout/releases/latest/download/PasswordLayout.exe"><img src="docs/download-en.svg" alt="Download EXE for Windows x64" height="32"></a>
  <a href="https://github.com/uno-panini/PasswordLayout/releases/tag/v1.0.0"><img src="docs/version.svg" alt="v1.0.0" height="32"></a>
  <a href="LICENSE"><img src="docs/license.svg" alt="MIT" height="32"></a>
  <a href="README.md"><img src="docs/ru.svg" alt="Русский" height="32"></a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/focus-dark.svg">
    <img src="docs/focus-light.svg" width="760" alt="The keyboard changes from Russian to English when focus moves to the password field.">
  </picture>
</p>

## Quick start

1. Download [**PasswordLayout.exe**](https://github.com/uno-panini/PasswordLayout/releases/latest/download/PasswordLayout.exe) (19 KiB). Save it somewhere permanent, such as `%LOCALAPPDATA%\Programs\PasswordLayout`.
2. Run the file. Look for **EN** in the notification area near the clock. It may be under hidden icons.
3. To start at sign-in, right-click **EN** and select **Запускать при входе в Windows**.

You'll need Windows x64, .NET Framework 4.8 and an English keyboard layout. The tray menu is in Russian. No browser extension or administrator rights are required.

<details>
<summary>Verify the download</summary>

The executable is unsigned. Open PowerShell in the download folder and calculate its SHA-256 checksum.

```powershell
Get-FileHash .\PasswordLayout.exe -Algorithm SHA256
```

Compare the result with [SHA256SUMS.txt](https://github.com/uno-panini/PasswordLayout/releases/latest/download/SHA256SUMS.txt) for the same release. You can also [build from source](#build-from-source).

</details>

## Layout changes

| Action | Result |
| --- | --- |
| Click a password field or press <kbd>Tab</kbd> to reach it | Switch to English |
| Move directly to a password confirmation field | Keep English |
| Return to a regular field or another window | Restore the previous layout |
| Manually switch languages in the password field | Keep your choice |

If an English layout is already active, it stays active. Otherwise, PasswordLayout prefers US English and falls back to another installed English layout.

## Privacy and compatibility

When focus changes, [Switcher.cs](src/Switcher.cs) asks Windows UI Automation for the [`IsPassword` property](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-supporteditcontroltype). [Keyboard.cs](src/Keyboard.cs) sends a [layout change request](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-inputlangchangerequest) to the active window and checks whether the application accepted it.

PasswordLayout never reads field contents, intercepts keystrokes, accesses the clipboard, writes activity logs or connects to the network.

The utility runs in your desktop session. It cannot reach the Windows sign-in screen or the UAC secure desktop. Custom fields may omit the password flag, and some applications may reject layout changes.

## Tray controls

Double-click **EN** to pause or resume. To uninstall, uncheck **Запускать при входе в Windows** (start at sign-in), select **Выйти** (quit) and delete the EXE.

<details>
<summary>Command line and startup</summary>

| Command | Action |
| --- | --- |
| `PasswordLayout.exe --enable-startup` | Start this copy when you sign in |
| `PasswordLayout.exe --disable-startup` | Remove this copy from startup |
| `PasswordLayout.exe --stop` | Quit in the current session |

Startup is off by default. Enabling it sets the `PasswordLayout` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Disable it before moving the EXE, then re-enable it from the new location.

</details>

## Build from source

Run the build script in PowerShell from the repository root.

```powershell
.\build.ps1
```

The only file you need to run is `build\PasswordLayout.exe`. The script uses the .NET Framework C# compiler and the Windows UI Automation type library. It does not download any packages.

<details>
<summary>Test in a browser without typing a password</summary>

Open [tests/check.html](tests/check.html) locally. Set the first field to Russian and click **Проверить переходы** (run the test). The page moves focus between empty fields. Expect `RU → EN → EN → RU → EN → RU → RU → EN → RU`.

For an independent check, run the separate layout probe, then repeat the browser test within 15 seconds.

```powershell
.\build.ps1 -WithProbe
.\build\CheckLayout.exe 15000
```

The probe reports layout changes for the active window. Its code is excluded from the main executable.

</details>

Tested on Windows 11 25H2 with Microsoft Edge 159 and Google Chrome 159, including switching between browsers.
