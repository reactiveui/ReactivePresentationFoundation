// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Automation;

/// <summary>Runs the static initializers that register every built-in automation identifier.</summary>
internal static class AutomationIdentifierInitializer
{
    /// <summary>Stores whether the identifier classes have been initialized.</summary>
    private static int _initialized;

    /// <summary>Registers every built-in identifier so that a lookup by numeric identifier can find it.</summary>
    /// <returns><see langword="true"/> when this call performed the registration and a failed lookup should be retried.</returns>
    internal static bool EnsureInitialized()
    {
        if (Interlocked.Exchange(ref _initialized, 1) != 0)
        {
            return false;
        }

        RuntimeHelpers.RunClassConstructor(typeof(AutomationElementIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(DockPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ExpandCollapsePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(GridItemPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(GridPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(InvokePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ItemContainerPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(MultipleViewPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(RangeValuePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ScrollItemPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ScrollPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(SelectionItemPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(SelectionPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(SynchronizedInputPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(TableItemPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(TablePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(TextPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(TogglePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(TransformPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ValuePatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(VirtualizedItemPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(WindowPatternIdentifiers).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(ControlType).TypeHandle);
        return true;
    }
}
