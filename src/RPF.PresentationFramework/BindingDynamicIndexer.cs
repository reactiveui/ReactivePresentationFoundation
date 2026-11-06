// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Dynamic binder semantics adapted from MIT-licensed .NET Foundation WPF source.
using System.Collections.Concurrent;
using System.Dynamic;
using System.Linq.Expressions;
using System.Reflection;
using LinqExpression = System.Linq.Expressions.Expression;

namespace System.Windows.Data;

/// <summary>Invokes the dynamic indexer protocol with one pair of call sites per argument count.</summary>
/// <param name="getValue">The compiled getter.</param>
/// <param name="setValue">The compiled setter.</param>
internal sealed class BindingDynamicIndexer(
    Func<object, object?[], object?> getValue,
    Action<object, object?[], object?> setValue)
{
    /// <summary>Explains why dynamic indexers require a JIT runtime.</summary>
    private const string DynamicCodeReason = "Dynamic indexers require DLR call sites generated for the indexer argument count.";

    /// <summary>The owner and assigned value surrounding the index arguments.</summary>
    private const int ExtraOperands = 2;

    /// <summary>Shares call sites across bindings with the same number of arguments.</summary>
    private static readonly ConcurrentDictionary<int, BindingDynamicIndexer> Accessors = new();

    /// <summary>Gets the accessor for the given number of index arguments.</summary>
    /// <param name="rank">The number of index arguments, excluding the assigned value.</param>
    /// <returns>The cached accessor.</returns>
    [RequiresDynamicCode(DynamicCodeReason)]
    internal static BindingDynamicIndexer ForRank(int rank) => Accessors.GetOrAdd(rank, Create);

    /// <summary>Reads a dynamic indexer value.</summary>
    /// <param name="owner">The dynamic object.</param>
    /// <param name="arguments">The index arguments.</param>
    /// <returns>The indexed value.</returns>
    internal object? GetValue(object owner, object?[] arguments)
    {
        try
        {
            return getValue(owner, arguments);
        }
        catch (Exception exception)
        {
            // WPF invokes the DLR site through Delegate.DynamicInvoke, which wraps failures.
            throw new TargetInvocationException(exception);
        }
    }

    /// <summary>Writes a dynamic indexer value.</summary>
    /// <param name="owner">The dynamic object.</param>
    /// <param name="arguments">The index arguments.</param>
    /// <param name="value">The assigned value.</param>
    internal void SetValue(object owner, object?[] arguments, object? value)
    {
        try
        {
            setValue(owner, arguments, value);
        }
        catch (Exception exception)
        {
            // Preserve the same invocation wrapper even for critical application failures.
            throw new TargetInvocationException(exception);
        }
    }

    /// <summary>Creates DLR call sites without reflection over generated delegate types.</summary>
    /// <param name="rank">The number of index arguments.</param>
    /// <returns>The accessor for this rank.</returns>
    [RequiresDynamicCode(DynamicCodeReason)]
    private static BindingDynamicIndexer Create(int rank)
    {
        var owner = LinqExpression.Parameter(typeof(object), "owner");
        var arguments = LinqExpression.Parameter(typeof(object[]), "arguments");
        var value = LinqExpression.Parameter(typeof(object), "value");
        var operands = new LinqExpression[rank + ExtraOperands];
        operands[0] = owner;
        for (var i = 0; i < rank; i++)
        {
            operands[i + 1] = LinqExpression.ArrayIndex(arguments, LinqExpression.Constant(i));
        }

        operands[^1] = value;
        var callInfo = new CallInfo(rank);
        var get = LinqExpression.Dynamic(new IndexGetterBinder(callInfo), typeof(object), operands[..^1]);
        var set = LinqExpression.Dynamic(new IndexSetterBinder(callInfo), typeof(object), operands);
        return new(
            LinqExpression.Lambda<Func<object, object?[], object?>>(get, owner, arguments).Compile(),
            LinqExpression.Lambda<Action<object, object?[], object?>>(set, owner, arguments, value).Compile());
    }

    /// <summary>Builds the WPF error for a dynamic provider that declines the operation.</summary>
    /// <param name="target">The target metaobject.</param>
    /// <returns>The throwing fallback rule.</returns>
    private static DynamicMetaObject MissingIndexer(DynamicMetaObject target)
    {
        var constructor = typeof(InvalidOperationException).GetConstructor([typeof(string)])!;
        var message = $"Property path is not valid. '{target}' does not have a public property named 'Items'.";
        var exception = LinqExpression.New(constructor, LinqExpression.Constant(message));
        return new(LinqExpression.Throw(exception, typeof(object)), BindingRestrictions.Empty);
    }

    /// <summary>Lets the target's metaobject resolve the index read.</summary>
    /// <param name="callInfo">The index argument count.</param>
    [RequiresDynamicCode(DynamicCodeReason)]
    private sealed class IndexGetterBinder(CallInfo callInfo) : GetIndexBinder(callInfo)
    {
        /// <inheritdoc/>
        public override DynamicMetaObject FallbackGetIndex(DynamicMetaObject target, DynamicMetaObject[] indexes, DynamicMetaObject? errorSuggestion) =>
            errorSuggestion ?? MissingIndexer(target);
    }

    /// <summary>Lets the target's metaobject resolve the index write.</summary>
    /// <param name="callInfo">The index argument count.</param>
    [RequiresDynamicCode(DynamicCodeReason)]
    private sealed class IndexSetterBinder(CallInfo callInfo) : SetIndexBinder(callInfo)
    {
        /// <inheritdoc/>
        public override DynamicMetaObject FallbackSetIndex(
            DynamicMetaObject target,
            DynamicMetaObject[] indexes,
            DynamicMetaObject value,
            DynamicMetaObject? errorSuggestion) => errorSuggestion ?? MissingIndexer(target);
    }
}
