# Center Window

A lightweight, open-source Windows utility that centers the active window when you press **Alt+C**. Instead of looping or polling in the background, it registers a Windows shortcut so it stays efficient.

I got the idea from KDE, which has this feature and which I really liked, so I implemented a simple version for Windows.

## Build from Source

Open PowerShell in the folder containing your `.cs` file (change `CenterWindow.cs` if yours has a different name) and run:

```powershell
$csc = Get-ChildItem "$env:WINDIR\Microsoft.NET\Framework64\v*\csc.exe" | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
& $csc /target:winexe /out:CenterWindow.exe .\CenterWindow.cs
```

If your code uses extra assemblies (such as `System.Windows.Forms`), add `/reference:System.Windows.Forms.dll` to the `& $csc` line.

## Auto-Start After a Reinstall

Keep `CenterWindow.exe`, `Install-CenterWindowTask.ps1`, `install_task.bat`, and `Center Window.xml` in the same folder, then run `install_task.bat` as Administrator to register the scheduled task using the folder's current path.