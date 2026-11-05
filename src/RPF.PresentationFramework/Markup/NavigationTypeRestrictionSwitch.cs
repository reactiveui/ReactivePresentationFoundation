// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Reads the WPF navigation-type restriction compatibility switch.</summary>
internal static class NavigationTypeRestrictionSwitch
{
    /// <summary>The name of the WPF compatibility switch.</summary>
    private const string SwitchName = "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";

    /// <summary>Whether switch caching was disabled before this helper was initialized.</summary>
    private static readonly bool DisableCaching;

    /// <summary>The cached value: zero is unread, positive is enabled, negative is disabled.</summary>
    private static int _optOut;

    /// <summary>Initializes static members of the <see cref="NavigationTypeRestrictionSwitch"/> class.</summary>
    static NavigationTypeRestrictionSwitch() => DisableCaching = AppContext.TryGetSwitch("TestSwitch.LocalAppContext.DisableCaching", out var enabled) && enabled;

    /// <summary>Gets a value indicating whether navigation type restrictions are disabled.</summary>
    internal static bool OptOutOfNavigationTypeRestrictiveXamlBlock => DisableCaching ? ReadSwitch() : ReadCachedSwitch();

    /// <summary>Reads the current application switch value.</summary>
    /// <returns>Whether navigation type restrictions are disabled.</returns>
    private static bool ReadSwitch() => AppContext.TryGetSwitch(SwitchName, out var enabled) && enabled;

    /// <summary>Reads and retains the first switch value.</summary>
    /// <returns>Whether navigation type restrictions are disabled.</returns>
    private static bool ReadCachedSwitch()
    {
        var cached = Volatile.Read(ref _optOut);
        if (cached == 0)
        {
            var configured = ReadSwitch() ? 1 : -1;
            var previous = Interlocked.CompareExchange(ref _optOut, configured, 0);
            cached = previous == 0 ? configured : previous;
        }

        return cached > 0;
    }
}
