// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies the native extension entry points of the deployed Servo engine.</summary>
[NotInParallel]
public sealed class ServoExtensionExportsEngineTests
{
    /// <summary>The engine path used for the genuine-engine integration suite.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The C ABI prefix shared by the RPF extension exports.</summary>
    private const string ExportPrefix = "rpf_servo_engine_";

    /// <summary>Entry points for the full extension surface, including optional loader features.</summary>
    private static readonly string[] ExtensionExports =
    [
        "capture_live",
        "clear_text",
        "commit_text",
        "composition",
        "current_url",
        "dialog_enable",
        "dialog_next",
        "dialog_respond",
        "evaluate",
        "external_keyboard",
        "focus",
        "history_flags",
        "is_closed",
        "keyboard",
        "load_headers",
        "load_request",
        "load_target_navigation",
        "navigation_create",
        "navigation_enable",
        "navigation_next",
        "navigation_respond",
        "pointer",
        "pointer_with_modifiers",
        "popup_enable",
        "popup_pending",
        "popup_take",
        "reload",
        "reload_navigation",
        "reload_no_cache",
        "resize",
        "traverse",
        "wheel",
        "wheel_with_modifiers",
    ];

    /// <summary>Checks that the configured genuine engine exports the full RPF extension ABI.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task EngineExportsEveryRpfExtensionEntryPoint()
    {
        var path = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to an absolute path of the genuine Servo engine library.");
        }

        var library = NativeLibrary.Load(path);
        try
        {
            var missing = new List<string>();
            foreach (var suffix in ExtensionExports)
            {
                var name = ExportPrefix + suffix;
                if (!NativeLibrary.TryGetExport(library, name, out _))
                {
                    missing.Add(name);
                }
            }

            await Assert.That(missing.Count).IsEqualTo(0).Because($"Missing exports: {string.Join(", ", missing)}");
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }
}
