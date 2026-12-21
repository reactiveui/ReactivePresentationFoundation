// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Automation;

/// <summary>Runs the static initializers that register every built-in automation identifier.</summary>
internal static class AutomationIdentifierInitializer
{
    /// <summary>Completes registration before any caller can query the shared identifier tables.</summary>
    static AutomationIdentifierInitializer()
    {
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
    }

    /// <summary>Reads a table only after the runtime has finished initializing the built-in identifiers.</summary>
    /// <typeparam name="T">The registered identifier type.</typeparam>
    /// <param name="registry">The table shared with the registering constructors.</param>
    /// <param name="id">The numeric identifier to find.</param>
    /// <returns>The identifier, or null for an unknown id.</returns>
    internal static T? Lookup<T>(Dictionary<int, T> registry, int id)
        where T : AutomationIdentifier
    {
        lock (registry)
        {
            return registry.TryGetValue(id, out var identifier) ? identifier : null;
        }
    }
}
