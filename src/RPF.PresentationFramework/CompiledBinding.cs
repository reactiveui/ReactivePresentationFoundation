// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Core.CompiledBindings;

namespace RPF.CompiledBindings;

/// <summary>Creates reusable binding definitions from statically compiled source delegates.</summary>
public static class CompiledBinding
{
    /// <summary>Creates a definition with an independent source lifetime for every target.</summary>
    /// <typeparam name="TSource">The statically known source root type.</typeparam>
    /// <typeparam name="TValue">The statically known source leaf type.</typeparam>
    /// <param name="read">The generated source getter.</param>
    /// <param name="write">The optional generated source setter.</param>
    /// <param name="observe">The optional generated route subscriptions.</param>
    /// <returns>A reusable dependency-property binding definition.</returns>
    public static CompiledBinding<TValue> Create<TSource, TValue>(
        Func<TSource, CompiledBindingValue<TValue>> read,
        Func<TSource, TValue, bool>? write,
        Action<TSource, CompiledBindingObserver>? observe)
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(read);
        return new(observeChanges => new DelegateCompiledBindingSource<TSource, TValue>(read, write, observeChanges ? observe : null), write is not null);
    }
}
