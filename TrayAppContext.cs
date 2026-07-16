using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Caffeine
{
    /// <summary>
    /// The application's root object: owns the tray icon, its context menu,
    /// and the timeout/resume logic. There is no main window - this is a
    /// pure ApplicationContext, so the app has no taskbar button and no
    /// visible window at all (matching the macOS Caffeine menu-bar-only UX).
    /// </summary>
    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _toggleItem;
        private readonly ToolStripMenuItem _startWithWindowsItem;
        private readonly System.Windows.Forms.Timer _uiTimer;

        private AppSettings _settings;
        private Icon? _fullIcon;
        private Icon? _emptyIcon;
        private DateTime? _timeoutEndsAtUtc;

        public TrayAppContext()
        {
            _settings = AppSettings.Load();
            RebuildIcons();

            _toggleItem = new ToolStripMenuItem("Activate Caffeine", null, (_, _) => ToggleActive());

            _startWithWindowsItem = new ToolStripMenuItem("Start with Windows", null, OnStartWithWindowsClicked)
            {
                Checked = _settings.StartWithWindows,
                CheckOnClick = true
            };

            _menu = new ContextMenuStrip();
            _menu.Items.Add(_toggleItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(BuildTimeoutMenu());
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_startWithWindowsItem);
            _menu.Items.Add("Preferences...", null, OnPreferencesClicked);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("Quit Caffeine", null, OnQuitClicked);

            _trayIcon = new NotifyIcon
            {
                Icon = _emptyIcon,
                Text = "Caffeine - inactive",
                ContextMenuStrip = _menu,
                Visible = true
            };
            _trayIcon.MouseUp += OnTrayIconMouseUp;

            // Drives both the countdown tooltip and the "did the timer expire" check.
            _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _uiTimer.Tick += OnUiTimerTick;
            _uiTimer.Start();

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            if (_settings.ActivateOnLaunch)
            {
                Activate(_settings.DefaultTimeoutMinutes);
            }
        }

        // ----- Tray icon interaction ------------------------------------------------------

        private void OnTrayIconMouseUp(object? sender, MouseEventArgs e)
        {
            // Left click toggles active/inactive. Right click opens the context
            // menu automatically because it's assigned to NotifyIcon.ContextMenuStrip.
            if (e.Button == MouseButtons.Left)
            {
                ToggleActive();
            }
        }

        private void ToggleActive()
        {
            if (PowerManager.IsActive)
            {
                Deactivate();
            }
            else
            {
                Activate(_settings.DefaultTimeoutMinutes);
            }
        }

        // ----- Activation / deactivation ---------------------------------------------------

        private void Activate(int timeoutMinutes)
        {
            PowerManager.Activate(_settings.KeepDisplayOn);
            _timeoutEndsAtUtc = timeoutMinutes > 0
                ? DateTime.UtcNow.AddMinutes(timeoutMinutes)
                : null;

            UpdateUi();
        }

        private void Deactivate()
        {
            PowerManager.Deactivate();
            _timeoutEndsAtUtc = null;
            UpdateUi();
        }

        // ----- "Activate for..." timeout submenu -------------------------------------------

        private ToolStripMenuItem BuildTimeoutMenu()
        {
            var root = new ToolStripMenuItem("Activate for...");
            (string Label, int Minutes)[] options =
            {
                ("15 Minutes", 15),
                ("30 Minutes", 30),
                ("1 Hour", 60),
                ("2 Hours", 120),
                ("4 Hours", 240),
                ("Indefinitely", 0),
            };

            foreach (var option in options)
            {
                int minutes = option.Minutes; // local copy for the closure
                root.DropDownItems.Add(option.Label, null, (_, _) => Activate(minutes));
            }

            return root;
        }

        // ----- Preferences ------------------------------------------------------------------

        private void OnPreferencesClicked(object? sender, EventArgs e)
        {
            using var form = new SettingsForm(_settings);
            if (form.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            _settings = form.Settings;
            _settings.Save();
            AutoStartHelper.SetEnabled(_settings.StartWithWindows);
            _startWithWindowsItem.Checked = _settings.StartWithWindows;

            // If display-on preference changed while already active, re-apply immediately.
            if (PowerManager.IsActive)
            {
                PowerManager.Activate(_settings.KeepDisplayOn);
            }
        }

        private void OnStartWithWindowsClicked(object? sender, EventArgs e)
        {
            _settings.StartWithWindows = _startWithWindowsItem.Checked;
            _settings.Save();
            AutoStartHelper.SetEnabled(_settings.StartWithWindows);
        }

        // ----- Quit -----------------------------------------------------------------------------

        private void OnQuitClicked(object? sender, EventArgs e)
        {
            PowerManager.Deactivate(); // Always leave the machine's power state clean on exit.
            _trayIcon.Visible = false;

            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

            _uiTimer.Stop();
            ExitThread();
        }

        // ----- System events -----------------------------------------------------------------

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            // Re-assert the execution-state flags on resume: some drivers / the OS
            // itself can effectively drop them across a sleep -> resume transition.
            if (e.Mode == PowerModes.Resume)
            {
                PowerManager.Reapply();
            }
        }

        private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
        {
            // Re-assert on unlock too, for the same reason as above.
            if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                PowerManager.Reapply();
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            // Redraw the tray icon if the user flips Windows between light/dark mode.
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle)
            {
                RebuildIcons();
                UpdateUi();
            }
        }

        // ----- Timer / tooltip ------------------------------------------------------------------

        private void OnUiTimerTick(object? sender, EventArgs e)
        {
            if (PowerManager.IsActive && _timeoutEndsAtUtc.HasValue && DateTime.UtcNow >= _timeoutEndsAtUtc.Value)
            {
                Deactivate();
                return;
            }

            UpdateUi();
        }

        // ----- UI refresh -----------------------------------------------------------------------

        private void RebuildIcons()
        {
            _fullIcon?.Dispose();
            _emptyIcon?.Dispose();
            _fullIcon = IconFactory.CreateCupIcon(full: true);
            _emptyIcon = IconFactory.CreateCupIcon(full: false);
        }

        private void UpdateUi()
        {
            bool active = PowerManager.IsActive;
            _trayIcon.Icon = active ? _fullIcon : _emptyIcon;
            _toggleItem.Text = active ? "Deactivate Caffeine" : "Activate Caffeine";

            if (active)
            {
                string remaining = _timeoutEndsAtUtc.HasValue
                    ? FormatRemaining(_timeoutEndsAtUtc.Value - DateTime.UtcNow)
                    : "indefinitely";
                _trayIcon.Text = Truncate($"Caffeine - active ({remaining})");
            }
            else
            {
                _trayIcon.Text = "Caffeine - inactive";
            }
        }

        private static string FormatRemaining(TimeSpan span)
        {
            if (span < TimeSpan.Zero) span = TimeSpan.Zero;
            return span.TotalHours >= 1
                ? $"{(int)span.TotalHours}h {span.Minutes}m remaining"
                : $"{span.Minutes}m {span.Seconds}s remaining";
        }

        // NotifyIcon.Text is limited to 127 characters by the Win32 shell API.
        private static string Truncate(string text) => text.Length <= 127 ? text : text[..127];
    }
}
