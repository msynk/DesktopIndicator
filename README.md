# Desktop Indicator

Desktop Indicator is an 8.5 KiB portable Windows tray app that shows the number of your current virtual desktop. The number follows the desktop's position in Task View, starting at **1**.

## Run

1. Double-click [Desktop Indicator.exe](<Desktop Indicator.exe>).
2. If the icon appears under the **^** arrow, drag it from the overflow menu into the visible system tray. You only need to do this once.
3. Switch desktops with **Win + Ctrl + Left/Right** or open Task View with **Win + Tab**. The icon checks for changes every 250 milliseconds.

Hover over the icon to read the desktop number in its tooltip. Right-click it and select **Exit** to quit. The app runs in the background without opening a window. Only one instance runs per Windows session.

### Start automatically at sign-in

Press **Win + R**, enter `shell:startup`, and place a shortcut to the executable in the folder that opens. Keep the executable at the location the shortcut points to.

## Build from source

The app uses Windows Forms and the .NET Framework included with Windows 10 and 11. From this folder, run the following command in PowerShell. Exit any running instance first so the compiler can replace the executable.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:"Desktop Indicator.exe" DesktopIndicator.cs
```

## How it works

The app reads the current desktop ID and the ordered desktop list from Explorer's per-user registry values. It reads both the Windows 11 location and the Windows 10 session-specific location for the current desktop ID. These values are internal to Explorer and may change in a Windows update. A **?** appears if the app reads an ID it cannot match to the list.
