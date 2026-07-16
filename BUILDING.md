# Caffeine for Windows

A direct Windows equivalent of the macOS "Caffeine" utility: a system-tray
coffee cup that, when active, stops your PC from sleeping, dimming the
display, or launching the screensaver.

## Project structure

```
Caffeine/
├── Caffeine.csproj      Project file (single-file publish settings)
├── app.manifest          DPI-awareness + Win10/11 compatibility manifest
├── Program.cs             Entry point, single-instance guard
├── TrayAppContext.cs      Tray icon, context menu, timeout, resume/lock handling
├── PowerManager.cs        SetThreadExecutionState wrapper (the actual "keep awake")
├── AppSettings.cs         JSON-persisted preferences (%APPDATA%\Caffeine)
├── AutoStartHelper.cs     HKCU Run-key management ("Start with Windows")
├── IconFactory.cs         Runtime-drawn coffee cup icons (full/empty, light/dark)
├── SettingsForm.cs        Preferences dialog (built in code, no .resx)
└── README.md              This file
```

No `.resx`, no `.ico` binaries, no NuGet packages beyond the .NET runtime
itself — everything needed is plain, readable C#.

## How it works

- **Power management**: `PowerManager.cs` calls the Win32 API
  `SetThreadExecutionState` with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED`
  (and `ES_DISPLAY_REQUIRED` if "keep display on" is enabled). This is
  the officially documented mechanism apps use to prevent idle sleep —
  no synthetic keypresses, no mouse jiggling. Deactivating resets to
  plain `ES_CONTINUOUS`, handing idle timers back to Windows.
- **`powercfg /requests`**: while active, running `powercfg /requests`
  (elevated Command Prompt) will show `Caffeine.exe` listed under the
  `DISPLAY:` and/or `SYSTEM:` sections — the standard, expected way a
  well-behaved background app shows up there.
- **Resume/lock handling**: `TrayAppContext` subscribes to
  `SystemEvents.PowerModeChanged` (resume from sleep) and
  `SystemEvents.SessionSwitch` (unlock) and re-asserts the execution
  state flags, since some drivers effectively drop them across a full
  suspend/resume cycle.
- **Single instance**: a named `Mutex` in `Program.cs` prevents a second
  copy from starting; launching it again just shows a short message box.
- **Icons**: `IconFactory.cs` draws the full/empty cup with GDI+ at
  runtime and tints it for the current taskbar theme (reads
  `HKCU\...\Themes\Personalize\SystemUsesLightTheme`), so you never have
  to ship or update `.ico` binaries. See "Using your own icons" below if
  you'd rather supply hand-drawn artwork.

## Building the .exe

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) and
Windows (Windows Forms only builds/runs on Windows).

```powershell
cd Caffeine
dotnet restore
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The portable executable will be at:

```
bin\Release\net8.0-windows\win-x64\publish\Caffeine.exe
```

Copy that single file anywhere and run it — no installer, no other files
needed. Framework-dependent (smaller, requires the .NET 8 Desktop Runtime
already on the target machine) is also possible by dropping
`--self-contained true`.

### Optional: trimmed build

Windows Forms is not fully trim-safe, so trimming is off by default. If
you want to experiment with a smaller binary:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:PublishTrimmed=true -p:TrimMode=partial
```

Test every menu item, the Preferences dialog, and both icon states
afterward — trimming can silently remove reflection-only code paths.

## Using your own icons instead of runtime-drawn ones

If you'd rather ship real `.ico` artwork:

1. Create `coffee_full.ico` and `coffee_empty.ico` (multi-size, e.g.
   16/20/24/32/48 px) and add them to the project as embedded resources:
   ```xml
   <ItemGroup>
     <EmbeddedResource Include="Resources\coffee_full.ico" />
     <EmbeddedResource Include="Resources\coffee_empty.ico" />
   </ItemGroup>
   ```
2. Replace the body of `IconFactory.CreateCupIcon` with something like:
   ```csharp
   var asm = System.Reflection.Assembly.GetExecutingAssembly();
   string name = full ? "Caffeine.Resources.coffee_full.ico"
                       : "Caffeine.Resources.coffee_empty.ico";
   using Stream s = asm.GetManifestResourceStream(name)!;
   return new Icon(s);
   ```
3. Also set `<ApplicationIcon>app.ico</ApplicationIcon>` in the `.csproj`
   if you want a custom Explorer/taskbar icon for the `.exe` itself
   (separate from the tray icon).

## Features checklist

- [x] Tray-only app, no window/taskbar button
- [x] Left-click toggles active/inactive
- [x] Right-click context menu: toggle, "Activate for..." submenu
      (15m/30m/1h/2h/4h/indefinite), Start with Windows, Preferences, Quit
- [x] `SetThreadExecutionState` for sleep/dim/screensaver prevention
- [x] "Keep display on" vs "just prevent system sleep" option
- [x] Start-with-Windows via HKCU Run key
- [x] Activate automatically on launch (optional)
- [x] Default timeout preference
- [x] Tooltip shows remaining time while on a timer
- [x] Re-applies state after resume from sleep / unlock
- [x] Single-instance enforcement
- [x] Light/dark aware tray icon and Preferences dialog
- [x] Single-file, self-contained, portable publish (no installer)
