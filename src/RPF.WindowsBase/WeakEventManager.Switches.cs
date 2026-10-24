// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Contains compatibility switches for weak-event lifetime operations.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Reads and caches the WindowsBase weak-event compatibility switches.</summary>
    internal static class CompatibilitySwitches
    {
        /// <summary>Whether switch reads bypass caching for this helper's lifetime.</summary>
        private static readonly bool DisableCaching;

        /// <summary>The cached cleanup scheduling switch: zero is unread, positive is enabled, and negative is disabled.</summary>
        private static int _enableCleanupSchedulingImprovements;

        /// <summary>The cached weak-event memory switch: zero is unread, positive is enabled, and negative is disabled.</summary>
        private static int _enableWeakEventMemoryImprovements;

        /// <summary>The cached shutdown invocation switch: zero is unread, positive is enabled, and negative is disabled.</summary>
        private static int _doNotInvokeInWeakEventTableShutdownListener;

        /// <summary>Initializes static members of the <see cref="CompatibilitySwitches"/> class.</summary>
        static CompatibilitySwitches() => DisableCaching = AppContext.TryGetSwitch("TestSwitch.LocalAppContext.DisableCaching", out var enabled) && enabled;

        /// <summary>Gets a value indicating whether improved cleanup scheduling is enabled.</summary>
        internal static bool EnableCleanupSchedulingImprovements =>
            GetCachedSwitchValue("Switch.MS.Internal.EnableCleanupSchedulingImprovements", ref _enableCleanupSchedulingImprovements);

        /// <summary>Gets a value indicating whether weak-event memory improvements are enabled.</summary>
        internal static bool EnableWeakEventMemoryImprovements =>
            GetCachedSwitchValue("Switch.MS.Internal.EnableWeakEventMemoryImprovements", ref _enableWeakEventMemoryImprovements);

        /// <summary>Gets a value indicating whether shutdown skips invoking the owner dispatcher from another thread.</summary>
        internal static bool DoNotInvokeInWeakEventTableShutdownListener =>
            GetCachedSwitchValue("Switch.MS.Internal.DoNotInvokeInWeakEventTableShutdownListener", ref _doNotInvokeInWeakEventTableShutdownListener);

        /// <summary>Reads a switch with a false default and retains its first value unless caching was disabled at initialization.</summary>
        /// <param name="switchName">The application context switch name.</param>
        /// <param name="cachedValue">The switch's mutable cache, with zero indicating an unread value.</param>
        /// <returns>Whether the switch is enabled.</returns>
        private static bool GetCachedSwitchValue(string switchName, ref int cachedValue)
        {
            if (DisableCaching)
            {
                return AppContext.TryGetSwitch(switchName, out var uncachedEnabled) && uncachedEnabled;
            }

            var value = Volatile.Read(ref cachedValue);
            if (value == 0)
            {
                var enabled = AppContext.TryGetSwitch(switchName, out var configuredEnabled) && configuredEnabled;
                var configuredValue = enabled ? 1 : -1;
                var previous = Interlocked.CompareExchange(ref cachedValue, configuredValue, 0);
                value = previous == 0 ? configuredValue : previous;
            }

            return value > 0;
        }
    }
}
