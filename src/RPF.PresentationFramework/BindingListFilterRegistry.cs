// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers trim-safe custom-filter operations for binding-list views.</summary>
/// <remarks>
/// When collection-view reflection fallback is disabled, register each exact filtering list type before
/// setting <c>BindingListCollectionView.CustomFilter</c>. A registered operation
/// must preserve the same filtering behavior as the list's <see cref="IBindingListView.Filter"/> setter.
/// The application remains responsible for preserving any metadata used by its filter implementation.
/// Ordinary WPF-compatible operation continues to call the list's setter directly.
/// </remarks>
public static class BindingListFilterRegistry
{
    /// <summary>Retains operations without keeping their list types alive.</summary>
    private static readonly ConditionalWeakTable<Type, FilterRegistration> Registrations = new();

    /// <summary>Registers or replaces the filtering operation for an exact binding-list type.</summary>
    /// <typeparam name="T">The concrete list type.</typeparam>
    /// <param name="applyFilter">The trim-safe operation that applies a nonempty filter.</param>
    public static void Register<T>(Action<T, string> applyFilter)
        where T : class, IBindingListView
    {
        ArgumentNullException.ThrowIfNull(applyFilter);
        var registration = Registrations.GetValue(typeof(T), static _ => new());
        registration.Set((list, filter) => applyFilter((T)list, filter));
    }

    /// <summary>Applies a filter through the default or explicitly registered path.</summary>
    /// <param name="list">The filtering list.</param>
    /// <param name="filter">The nonempty filter expression.</param>
    internal static void ApplyFilter(IBindingListView list, string filter)
    {
        if (XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && CollectionViewTypeRegistry.FallbackSwitchEnabled)
        {
            ApplyFilterWithFallback(list, filter);
            return;
        }

        if (!Registrations.TryGetValue(list.GetType(), out var registration) || registration.Apply is not { } apply)
        {
            throw new InvalidOperationException($"Type '{list.GetType()}' needs RPF.BindingListFilterRegistry.Register<T>() before registered-only custom filtering.");
        }

        apply(list, filter);
    }

    /// <summary>Uses the WPF-compatible list setter, which may inspect trimmed item metadata.</summary>
    /// <param name="list">The filtering list.</param>
    /// <param name="filter">The filter expression.</param>
    [RequiresUnreferencedCode("The list may inspect item properties named by the filter expression.")]
    private static void ApplyFilterWithFallback(IBindingListView list, string filter) => list.Filter = filter;

    /// <summary>Holds the current operation for one exact list type.</summary>
    private sealed class FilterRegistration
    {
        /// <summary>The current operation, read and replaced atomically.</summary>
        private Action<IBindingListView, string>? _apply;

        /// <summary>Gets the current registered operation.</summary>
        internal Action<IBindingListView, string>? Apply => Volatile.Read(ref _apply);

        /// <summary>Replaces the current operation.</summary>
        /// <param name="apply">The new operation.</param>
        internal void Set(Action<IBindingListView, string> apply) => Volatile.Write(ref _apply, apply);
    }
}
