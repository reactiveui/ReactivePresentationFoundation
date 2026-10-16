// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;

namespace RPF.Validation.DispatcherLookup;

/// <summary>Compiles the same public caller against genuine WPF and the product.</summary>
public static class LookupCaller
{
    /// <summary>Performs the canonical non-creating lookup.</summary>
    /// <param name="thread">The requested owner.</param>
    /// <returns>The existing dispatcher, if any.</returns>
    public static Dispatcher? Lookup(Thread thread) => Dispatcher.FromThread(thread);

    /// <summary>Uses the official oblivious signature in a non-null assignment.</summary>
    /// <param name="thread">The requested owner.</param>
    /// <returns>The existing dispatcher, which can be null at runtime.</returns>
    [SuppressMessage("Roslynator", "RCS1124", Justification = "The explicit non-null local assignment verifies canonical oblivious metadata under warnings-as-errors.")]
    public static Dispatcher ObliviousAssignment(Thread thread)
    {
        Dispatcher dispatcher = Dispatcher.FromThread(thread);
        return dispatcher;
    }
}
