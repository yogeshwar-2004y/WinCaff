using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Caffeine
{
    /// <summary>
    /// Simple preferences dialog. Built entirely in code (no .resx/.Designer.cs)
    /// to keep the project a flat, portable set of .cs files.
    /// </summary>
    public sealed class SettingsForm : Form
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly CheckBox _startWithWindowsCheck;
        private readonly CheckBox _activateOnLaunchCheck;
        private readonly CheckBox _keepDisplayOnCheck;
        private readonly ComboBox _defaultTimeoutCombo;

        /// <summary>The edited copy of settings. Only committed to the caller if OK is pressed.</summary>
        public AppSettings Settings { get; private set; }

        public SettingsForm(AppSettings currentSettings)
        {
            Settings = currentSettings.Clone();
            bool dark = IconFactory.IsTaskbarDark();

            Text = "Caffeine Preferences";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(360, 230);
            Font = new Font("Segoe UI", 9f);
            BackColor = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
            ForeColor = dark ? Color.WhiteSmoke : SystemColors.ControlText;

            _startWithWindowsCheck = new CheckBox
            {
                Text = "Start with Windows",
                Location = new Point(16, 16),
                AutoSize = true,
                Checked = Settings.StartWithWindows,
                ForeColor = ForeColor
            };

            _activateOnLaunchCheck = new CheckBox
            {
                Text = "Activate automatically on launch",
                Location = new Point(16, 46),
                AutoSize = true,
                Checked = Settings.ActivateOnLaunch,
                ForeColor = ForeColor
            };

            _keepDisplayOnCheck = new CheckBox
            {
                Text = "Keep display on (not just prevent system sleep)",
                Location = new Point(16, 76),
                AutoSize = true,
                Checked = Settings.KeepDisplayOn,
                ForeColor = ForeColor
            };

            var timeoutLabel = new Label
            {
                Text = "Default duration when activated:",
                Location = new Point(16, 114),
                AutoSize = true,
                ForeColor = ForeColor
            };

            _defaultTimeoutCombo = new ComboBox
            {
                Location = new Point(16, 136),
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _defaultTimeoutCombo.Items.AddRange(new object[]
            {
                "Indefinitely", "15 Minutes", "30 Minutes", "1 Hour", "2 Hours", "4 Hours"
            });
            _defaultTimeoutCombo.SelectedIndex = MinutesToIndex(Settings.DefaultTimeoutMinutes);

            var okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(180, 185),
                Width = 80
            };
            okButton.Click += OnOkClicked;

            var cancelButton = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(268, 185),
                Width = 80
            };

            Controls.AddRange(new Control[]
            {
                _startWithWindowsCheck, _activateOnLaunchCheck, _keepDisplayOnCheck,
                timeoutLabel, _defaultTimeoutCombo, okButton, cancelButton
            });

            AcceptButton = okButton;
            CancelButton = cancelButton;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            TryEnableDarkTitleBar(IconFactory.IsTaskbarDark());
        }

        private void TryEnableDarkTitleBar(bool dark)
        {
            try
            {
                int value = dark ? 1 : 0;
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
            }
            catch
            {
                // DWM attribute unsupported on this Windows build; harmless to ignore.
            }
        }

        private void OnOkClicked(object? sender, EventArgs e)
        {
            Settings.StartWithWindows = _startWithWindowsCheck.Checked;
            Settings.ActivateOnLaunch = _activateOnLaunchCheck.Checked;
            Settings.KeepDisplayOn = _keepDisplayOnCheck.Checked;
            Settings.DefaultTimeoutMinutes = IndexToMinutes(_defaultTimeoutCombo.SelectedIndex);
        }

        private static int MinutesToIndex(int minutes) => minutes switch
        {
            15 => 1,
            30 => 2,
            60 => 3,
            120 => 4,
            240 => 5,
            _ => 0 // 0 or unrecognized -> "Indefinitely"
        };

        private static int IndexToMinutes(int index) => index switch
        {
            1 => 15,
            2 => 30,
            3 => 60,
            4 => 120,
            5 => 240,
            _ => 0
        };
    }
}
