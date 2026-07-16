<div align="center">

# ☕ Caffeine for Windows

**Keep your PC awake with one click.**

A tiny, free system-tray utility that stops Windows from sleeping, dimming your screen, or starting the screensaver — inspired by the classic macOS *Caffeine* app.

</div>

---

## What it does

Ever been in the middle of a presentation, a long download, a video call, or watching something on a second monitor, only to have Windows dim the screen or fall asleep on you?

Caffeine sits quietly in your system tray as a little coffee cup. Click it, and your PC stays awake for as long as you need. Click it again, and everything goes back to normal.

- ☕ **Full cup** = Caffeine is active, your PC will not sleep
- 🥛 **Empty cup** = Caffeine is off, Windows behaves normally

No windows to manage, no settings to fight with — just a cup in your tray.

## Download

Grab the latest `Caffeine.exe` from the **[Releases](../../releases)** page.

- No installer
- No admin rights required
- Nothing gets written to your system besides an optional startup entry (see below)

## Getting started

1. Download `Caffeine.exe`.
2. Double-click it to run. A coffee cup icon appears in your system tray (you may need to click the little **^** arrow in your taskbar to see it — Windows sometimes hides new tray icons).
3. **Left-click** the cup to turn Caffeine on or off.
4. **Right-click** the cup for more options.

That's it — no setup required to get the basic on/off behavior working.

> 💡 Tip: Windows lets you keep an icon always visible in the taskbar. Right-click your taskbar → **Taskbar settings** → **Other system tray icons**, and turn Caffeine's icon on.

## Right-click menu

| Option | What it does |
|---|---|
| **Activate / Deactivate Caffeine** | Same as left-clicking the cup |
| **Activate for...** | Turn Caffeine on for a set amount of time: 15 min, 30 min, 1 hour, 2 hours, 4 hours, or indefinitely |
| **Start with Windows** | Launch Caffeine automatically the next time you log in |
| **Preferences...** | Open the settings window (see below) |
| **Quit Caffeine** | Close the app and restore normal sleep behavior |

While a timer is running, hover over the tray icon to see how much time is left.

## Preferences

Open **Preferences...** from the right-click menu to configure:

- **Start with Windows** — launch automatically at login
- **Activate automatically on launch** — turn Caffeine on as soon as it starts, instead of waiting for you to click it
- **Keep display on** — when checked, your screen also stays on (not just your PC awake); uncheck this if you just want to stop your PC from going to sleep but don't mind the screen turning off
- **Default duration when activated** — how long Caffeine stays on when you toggle it with a click, unless you pick a specific duration from the "Activate for..." menu

Your preferences are saved automatically and remembered the next time you open Caffeine.

## Frequently asked questions

**Does this need to run as Administrator?**
No. Caffeine runs entirely with normal user permissions.

**Will it slow down my PC or drain my laptop battery?**
No noticeably. Caffeine simply tells Windows "don't go to sleep" using the same official mechanism other legitimate apps (like video players) use — it isn't simulating clicks or keeping your CPU busy.

**Does it work on both Windows 10 and Windows 11?**
Yes, both are supported.

**Can I only run one copy at a time?**
Yes — if you try to open Caffeine while it's already running, it'll just let you know it's already active in the tray instead of opening a second copy.

**What happens if my PC sleeps or locks anyway?**
Caffeine automatically re-applies itself when your PC wakes up or you unlock your session, so it keeps working exactly as expected afterward.

**Is my data collected or sent anywhere?**
No. Caffeine doesn't connect to the internet, collect data, or phone home. Your preferences are stored only on your own PC.

**How do I uninstall it?**
Quit Caffeine from the tray menu, turn off "Start with Windows" first if you had enabled it, then simply delete `Caffeine.exe`. There's no installer to reverse and nothing else is left behind, aside from a small preferences file which you can delete from `%APPDATA%\Caffeine` if you want a completely clean removal.

## Support

Found a bug or have a feature request? Please [open an issue](../../issues).

## License

See [LICENSE](LICENSE) for details.
