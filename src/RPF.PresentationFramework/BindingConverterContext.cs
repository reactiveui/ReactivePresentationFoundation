// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Provides target-relative URI services to a binding's default type converter.</summary>
internal sealed class BindingConverterContext : ITypeDescriptorContext, IUriContext
{
    /// <summary>Retains the reusable context for each dispatcher without keeping it alive.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, BindingConverterContext> Contexts = new();

    /// <summary>The current target while conversion is in progress.</summary>
    private DependencyObject? _target;

    /// <summary>The base URI cached for this conversion.</summary>
    private Uri? _baseUri;

    /// <summary>Whether the reusable context is in a conversion.</summary>
    private bool _inUse;

    /// <inheritdoc />
    public IContainer? Container => null;

    /// <inheritdoc />
    public object? Instance => null;

    /// <inheritdoc />
    public PropertyDescriptor? PropertyDescriptor => null;

    /// <inheritdoc />
    public Uri BaseUri
    {
        get => _baseUri ??= _target is { } target ? BaseUriHelper.GetBaseUri(target) : BaseUriHelper.BaseUri;
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;

    /// <inheritdoc />
    public void OnComponentChanged()
    {
    }

    /// <inheritdoc />
    public bool OnComponentChanging() => false;

    /// <summary>Acquires the dispatcher context or a separate context during reentrancy.</summary>
    /// <param name="target">The target element of the binding.</param>
    /// <returns>A scope that releases the target and cached URI.</returns>
    internal static Lease Acquire(DependencyObject? target)
    {
        var reusable = Contexts.GetValue(Dispatcher.CurrentDispatcher, static _ => new());
        var context = reusable._inUse ? new() : reusable;
        context._target = target;
        context._baseUri = null;
        context._inUse = target is not null;
        return new(context);
    }

    /// <summary>Releases references associated with a completed conversion.</summary>
    private void Release()
    {
        _target = null;
        _baseUri = null;
        _inUse = false;
    }

    /// <summary>Owns one temporary target assignment.</summary>
    /// <param name="context">The acquired context.</param>
    internal readonly ref struct Lease(BindingConverterContext context)
    {
        /// <summary>Gets the context passed to the converter.</summary>
        internal BindingConverterContext Context => context;

        /// <summary>Releases the context after conversion.</summary>
        internal void Dispose() => context.Release();
    }
}
