# ImeRightShow
Display IME input method at second screen to resolve the pain that Win11 only display the same at main screen.

> [!info] Overview
> A lightweight Windows 11 utility that displays the current input method status on a secondary monitor.
>
> When the input method indicator appears in the primary monitor's system tray, ImeRightShow mirrors the input status near the bottom-right corner of the secondary monitor's taskbar.
>
> It does not modify the Windows taskbar and does not require administrator privileges.

## Status Indicators

| Indicator | Color | Description |
|---|---|---|
| `中` | Blue | Chinese IME in Chinese input mode |
| `英` | Cyan | Chinese IME in English input mode |
| `A` | Dark gray | English keyboard layout (e.g., US Keyboard) |

> [!note]
> `英` represents English mode within a Chinese IME, which is different from an English keyboard layout (`A`).

Hovering over the indicator displays detailed information about the active input method and mode.

## Usage

Run:

`publish\ImeRightShow.exe`

On first launch, the utility automatically selects the first secondary monitor and positions the indicator near the bottom-right corner of its taskbar.

### Mouse Controls

- **Left-click and drag**: Reposition the indicator.
  - When moved onto the taskbar, it stays above the taskbar without stealing input focus.
  - When moved away, it returns to normal always-on-top behavior.
- **Double-click**: Reset the indicator to the bottom-right corner of the current monitor's taskbar.
- **Right-click**:
  - Select a monitor
  - Pause the indicator
  - Enable startup with Windows
  - Exit

### Automatic Behavior

- **Display changes**: Automatically adjusts the indicator position when monitors or screen resolutions change.
- **Multiple instances**: If the utility is already running, launching it again displays a notification.
- **Startup errors**: Check `%LOCALAPPDATA%\ImeRightShow\startup.log` for troubleshooting.

> [!warning] Administrator Privileges
> If the target application is running with administrator privileges, ImeRightShow running with standard user privileges may be unable to detect its input method status.
>
> In this case, run ImeRightShow as administrator as well.

## Build

**Requirements:** .NET 5 SDK or later (targeting .NET 5).

Double-click `build.cmd`, or run the following command in the project directory:

```bat
dotnet publish ImeRightShow.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Diagnostics

Run the following command in a terminal:

```bat
ImeRightShow.exe --probe
```

This displays the following information about the current foreground window every **0.5 seconds**:

- Keyboard layout
- IME conversion status

This helps verify compatibility with different input methods.


tags:
  - Windows
  - Windows11
  - Utilities
  - IME
category: Tools
platform: Windows 11
