// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace ServoNativeAot.Tests;

/// <summary>Checks the preserved public C ABI export surface.</summary>
public sealed partial class ServoAdapterTests
{
    /// <summary>Checks every original Rust public C export remains available under its original name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllOriginalRustExportsRemainAvailable()
    {
        // This baseline comes from the preserved Rust fixture, not the C# port.
        string[] originalExports =
        [
            "rpf_servo_abandon_script", "rpf_servo_abi_version", "rpf_servo_clear_text",
            "rpf_servo_close", "rpf_servo_commit_text", "rpf_servo_composition",
            "rpf_servo_copy_frame", "rpf_servo_copy_script", "rpf_servo_current_url",
            "rpf_servo_dialog_enable", "rpf_servo_dialog_next", "rpf_servo_dialog_respond",
            "rpf_servo_evaluate", "rpf_servo_event_size", "rpf_servo_external_keyboard",
            "rpf_servo_history_flags", "rpf_servo_is_closed", "rpf_servo_keyboard",
            "rpf_servo_last_error", "rpf_servo_load", "rpf_servo_load_headers",
            "rpf_servo_load_request", "rpf_servo_load_target_navigation", "rpf_servo_navigation_enable",
            "rpf_servo_navigation_next", "rpf_servo_navigation_respond", "rpf_servo_next_event",
            "rpf_servo_next_script", "rpf_servo_open", "rpf_servo_pointer",
            "rpf_servo_pointer_with_modifiers", "rpf_servo_popup_enable", "rpf_servo_popup_take",
            "rpf_servo_pump", "rpf_servo_reload", "rpf_servo_reload_no_cache",
            "rpf_servo_resize", "rpf_servo_set_focus", "rpf_servo_shutdown_thread",
            "rpf_servo_traverse", "rpf_servo_wheel", "rpf_servo_wheel_with_modifiers",
        ];
        var missing = new List<string>();
        foreach (var adapter in new[] { RustOraclePath, "artifacts/servo-native/win-x64/rpf_servo.dll" })
        {
            var library = NativeLibrary.Load(Path.Combine(FindRoot(), adapter));
            foreach (var name in originalExports)
            {
                if (!NativeLibrary.TryGetExport(library, name, out _))
                {
                    missing.Add($"{adapter}: {name}");
                }
            }
        }

        await Assert.That(missing).IsEmpty();
    }
}
