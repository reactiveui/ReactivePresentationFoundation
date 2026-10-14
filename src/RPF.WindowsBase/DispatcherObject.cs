// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Associates an object with its creating thread's dispatcher.</summary>
[Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "Preserves the public WPF abstract DispatcherObject contract, which declares no abstract members.")]
public abstract class DispatcherObject
{
    /// <summary>Stores the creating dispatcher until immutable detachment.</summary>
    private Dispatcher? _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>Initializes a new instance of the <see cref="DispatcherObject"/> class.</summary>
    protected DispatcherObject()
    {
    }

    /// <summary>Gets the owner; frozen detached objects return null.</summary>
    public Dispatcher Dispatcher => Volatile.Read(ref _dispatcher)!;

    /// <summary>Gets whether an immutable derived object permits independent read access.</summary>
    internal virtual bool IsDispatcherAccessThreadIndependent => false;

    /// <summary>Determines whether this thread may read the object.</summary>
    /// <returns>Whether access is permitted.</returns>
    public bool CheckAccess() => IsDispatcherAccessThreadIndependent || Dispatcher?.CheckAccess() != false;

    /// <summary>Throws when another thread owns the object.</summary>
    public void VerifyAccess()
    {
        if (CheckAccess())
        {
            return;
        }

        throw new InvalidOperationException("The calling thread cannot access this object because another thread owns it.");
    }

    /// <summary>Releases dispatcher ownership after immutable values have been installed.</summary>
    internal void DetachFromDispatcher() => Volatile.Write(ref _dispatcher, null);
}
