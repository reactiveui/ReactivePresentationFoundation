// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>
/// Chooses the input method of the Linux windows: the <c>zwp_text_input_v3</c> input method of the compositor or an IBus client. <c>RPF_IM_MODULE</c>
/// set to <c>ibus</c> or <c>wayland</c> decides; otherwise <c>GTK_IM_MODULE=ibus</c> selects IBus as it does for GTK, and without either
/// IBus is used when the compositor offers no text input protocol.
/// </summary>
internal static class LinuxInputMethodChoice
{
    /// <summary>The environment variable that selects the input method of RPF.</summary>
    internal const string ModuleVariable = "RPF_IM_MODULE";

    /// <summary>The environment variable that selects the input method of GTK, which RPF follows for IBus.</summary>
    internal const string GtkModuleVariable = "GTK_IM_MODULE";

    /// <summary>The module name of IBus.</summary>
    private const string IBusModule = "ibus";

    /// <summary>The module name of the input method of the compositor.</summary>
    private const string WaylandModule = "wayland";

    /// <summary>Tells whether the windows use IBus.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="hasCompositorInputMethod">Tells whether the compositor offers a text input protocol; called only when the environment does not decide.</param>
    /// <returns>Whether IBus is used.</returns>
    internal static bool UsesIBus(Func<string, string?> environment, Func<bool> hasCompositorInputMethod)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(hasCompositorInputMethod);
        var module = environment(ModuleVariable);
        if (string.Equals(module, IBusModule, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(module, WaylandModule, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.Equals(environment(GtkModuleVariable), IBusModule, StringComparison.OrdinalIgnoreCase) || !hasCompositorInputMethod();
    }
}
