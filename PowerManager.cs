using System;
using System.Runtime.InteropServices;

namespace Caffeine
{
    /// <summary>
    /// Wraps the Windows power-management API used to prevent the system from
    /// sleeping, dimming the display, or starting the screensaver.
    ///
    /// This uses SetThreadExecutionState exclusively - no synthetic keypresses,
    /// no mouse-jiggling, no F15 tricks. This is the officially documented,
    /// modern way to tell Windows "keep me awake", and it is what shows up
    /// correctly (tagged with this process's name) under:
    ///
    ///     powercfg /requests          (run elevated)
    ///
    /// under the DISPLAY: and SYSTEM: sections while Caffeine is active.
    /// </summary>
    internal static class PowerManager
    {
        [Flags]
        private enum ExecutionState : uint
        {
            ES_CONTINUOUS = 0x80000000,       // Flags apply until explicitly reset.
            ES_SYSTEM_REQUIRED = 0x00000001,  // Prevent idle-sleep.
            ES_DISPLAY_REQUIRED = 0x00000002, // Prevent display dimming/screensaver.
            // ES_AWAYMODE_REQUIRED is intentionally NOT used: it changes media-playback
            // away-mode semantics that are unrelated to Caffeine's purpose.
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern ExecutionState SetThreadExecutionState(ExecutionState esFlags);

        private static bool _keepDisplayOn;

        /// <summary>True while Caffeine is actively preventing sleep.</summary>
        public static bool IsActive { get; private set; }

        /// <summary>
        /// Tells Windows to stay awake (and optionally keep the display on).
        /// Safe to call repeatedly - each call simply re-asserts the flags.
        /// </summary>
        public static void Activate(bool keepDisplayOn)
        {
            _keepDisplayOn = keepDisplayOn;

            var flags = ExecutionState.ES_CONTINUOUS | ExecutionState.ES_SYSTEM_REQUIRED;
            if (keepDisplayOn)
            {
                flags |= ExecutionState.ES_DISPLAY_REQUIRED;
            }

            ExecutionState previous = SetThreadExecutionState(flags);
            if (previous == 0)
            {
                int error = Marshal.GetLastWin32Error();
                throw new InvalidOperationException($"SetThreadExecutionState failed (Win32 error {error}).");
            }

            IsActive = true;
        }

        /// <summary>Restores normal, default Windows power behavior.</summary>
        public static void Deactivate()
        {
            // Resetting to ES_CONTINUOUS alone clears SYSTEM_REQUIRED/DISPLAY_REQUIRED
            // and returns control of idle timers to Windows' normal power plan.
            SetThreadExecutionState(ExecutionState.ES_CONTINUOUS);
            IsActive = false;
        }

        /// <summary>
        /// Re-applies the current state. Windows (and some display/GPU drivers)
        /// can effectively reset the calling thread's execution-state flags across
        /// sleep/resume or session-lock transitions, since a *new* thread may service
        /// the process afterward, or the flag simply doesn't survive a full suspend.
        /// Call this from TrayAppContext's PowerModeChanged/SessionSwitch handlers.
        /// </summary>
        public static void Reapply()
        {
            if (IsActive)
            {
                Activate(_keepDisplayOn);
            }
        }
    }
}
