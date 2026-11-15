// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Resolves indexer arguments and their source or currency owner.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Compares path owners using WPF's invalid-cast-tolerant item equality.</summary>
    /// <param name="left">The previously resolved item.</param>
    /// <param name="right">The newly read item.</param>
    /// <returns>Whether the items compare equal.</returns>
    private static bool AreSourceItemsEqual(object? left, object? right)
    {
        try
        {
            return Equals(left, right);
        }
        catch (InvalidCastException)
        {
            return false;
        }
    }

    /// <summary>Determines whether metadata can be reused for a replacement owner.</summary>
    /// <param name="current">The new owner.</param>
    /// <param name="previousType">The previous owner's type.</param>
    /// <param name="property">The previous accessor.</param>
    /// <param name="indexer">The newly selected accessor.</param>
    /// <returns>Whether the previous accessor remains applicable.</returns>
    private static bool CanReuseAccessor(object current, Type? previousType, object? property, object? indexer) =>
        indexer is null && previousType == current.GetType() && property is not PropertyDescriptor && current is not System.Data.DataRowView;

    /// <summary>Gets the current row schema while preserving instance providers when reflection is enabled.</summary>
    /// <param name="row">The row whose schema is requested.</param>
    /// <returns>The row's column and relation descriptors.</returns>
    private static PropertyDescriptorCollection GetDataRowProperties(System.Data.DataRowView row) =>
        RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? RPF.RuntimeTypeRegistry.GetPropertiesForInstance(row)
            : ((ITypedList)row.DataView).GetItemProperties(null);

    /// <summary>Finds an exact descriptor name or an ordinal in the row schema.</summary>
    /// <param name="properties">The row schema.</param>
    /// <param name="name">The indexer argument.</param>
    /// <returns>The selected descriptor, if present.</returns>
    private static PropertyDescriptor? FindDataRowProperty(PropertyDescriptorCollection properties, string name)
    {
        var descriptor = properties[name];
        return descriptor is null && int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ordinal) && ordinal >= 0 && ordinal < properties.Count
            ? properties[ordinal]
            : descriptor;
    }

    /// <summary>Preserves indexer metadata for views RPF creates while normalizing collection sources.</summary>
    /// <param name="type">The exact candidate view type.</param>
    private static void RegisterBuiltInViewMetadata(Type type)
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return;
        }

        if (type == typeof(ListCollectionView))
        {
            RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ListCollectionView));
        }
        else if (type == typeof(CollectionView))
        {
            RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(CollectionView));
        }
    }

    /// <summary>Finds a source's collection view when it can expose currency.</summary>
    /// <param name="source">The candidate collection source.</param>
    /// <returns>The existing or default view, or null.</returns>
    private static ICollectionView? GetIndexerView(object source) =>
        source as ICollectionView ?? (source is (IEnumerable and not string) or IListSource ? CollectionViewSource.GetDefaultView(source) : null);

    /// <summary>Converts a typed indexer literal or preserves an unresolved type prefix.</summary>
    /// <param name="argument">The parsed argument.</param>
    /// <param name="result">The argument supplied to indexer matching.</param>
    /// <returns>Whether conversion produced an available argument.</returns>
    private static bool TryGetTypedIndexerArgument(PropertyPathTextConversion.Argument argument, out BindingIndexerArgument result)
    {
        var type = PropertyPathTextConversion.ResolveType(argument.Prefix, null!);
        if (type is null)
        {
            result = new(null, $"({argument.Prefix}){argument.Text}");
            return true;
        }

        var text = argument.Text.Trim();
        var value = type == typeof(string) ? text : PropertyPathValueConversion.ConvertFromString(type, text, null);
        value ??= type.IsAssignableFrom(typeof(string)) ? text : null;
        result = new(type, value);
        return value is not null;
    }

    /// <summary>Resolves either a property's currency owner or an indexer's selected owner.</summary>
    /// <param name="source">The preceding path value.</param>
    /// <param name="step">The parsed step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="indexer">The selected indexer, if any.</param>
    /// <param name="emptyCurrency">Whether a selected view has no current item.</param>
    /// <returns>The selected owner.</returns>
    private object? ResolveStepOwner(object? source, BindingPathStep step, int index, SourceRevision? revision, out object? indexer, out bool emptyCurrency)
    {
        indexer = null;
        emptyCurrency = false;
        return step.IsIndexer
            ? ResolveIndexerOwner(source, step, index, revision, out indexer, out emptyCurrency)
            : ResolveCurrentItem(source, step, index, revision, out emptyCurrency);
    }

    /// <summary>Retires descendants of a failed getter while keeping the failed accessor observed.</summary>
    /// <param name="index">The next path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>The unavailable-value marker.</returns>
    private object RetireFailedValue(int index, SourceRevision? revision)
    {
        ClearSubscriptions(index, revision);
        if (IsCurrentRelativeSource(revision))
        {
            _owner = null;
            _leaf = null;
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Handles a missing owner while retaining an empty currency subscription.</summary>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="emptyCurrency">Whether a selected view has no current item.</param>
    /// <returns>The unavailable-value marker.</returns>
    private object ClearUnavailableOwner(int index, SourceRevision? revision, bool emptyCurrency)
    {
        if (!emptyCurrency)
        {
            return ClearMissingRelativePath(index, revision);
        }

        ClearSubscriptions(index, revision, preserveCurrency: true);
        if (IsCurrentRelativeSource(revision))
        {
            _owner = null;
            _leaf = null;
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Resolves a newly selected accessor without reusing cached metadata.</summary>
    /// <param name="owner">The selected owner.</param>
    /// <param name="name">The path member name.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="indexer">The preselected indexer, if any.</param>
    /// <returns>The selected accessor, or null.</returns>
    private object? ResolveUncachedAccessor(object owner, string name, int index, object? indexer) =>
        indexer ?? ResolveParameterAccessor(index) ?? (owner is System.Data.DataRowView row ? GetDataRowProperties(row)[name] : null) ??
        (object?)ResolveNamedProperty(owner.GetType(), name) ?? (owner is DependencyObject ? DependencyProperty.FromName(name, owner.GetType()) : null);

    /// <summary>Returns WPF's public bracket suffix for an indexer source property.</summary>
    /// <returns>The indexer text, or null when the path no longer contains a bracket.</returns>
    private string? GetIndexerSourcePropertyName()
    {
        var path = _pathDefinition.Path;
        var bracket = path?.LastIndexOf('[') ?? -1;
        return bracket < 0 ? null : path![bracket..];
    }

    /// <summary>Converts a parsed indexer step into WPF's typed and untyped argument form.</summary>
    /// <param name="step">The parsed indexer.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>The arguments, or null when a referenced parameter is unavailable.</returns>
    private BindingIndexerArgument[]? GetIndexerArguments(BindingPathStep step, SourceRevision? revision)
    {
        var arguments = step.Arguments!;
        var result = new BindingIndexerArgument[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            if (!IsCurrentRelativeSource(revision) || !TryGetIndexerArgument(arguments[i], out result[i]))
            {
                return null;
            }
        }

        return result;
    }

    /// <summary>Resolves one parameter reference or typed and untyped textual argument.</summary>
    /// <param name="argument">The parsed argument.</param>
    /// <param name="result">The argument supplied to indexer matching.</param>
    /// <returns>Whether the argument is available.</returns>
    private bool TryGetIndexerArgument(PropertyPathTextConversion.Argument argument, out BindingIndexerArgument result)
    {
        result = default;
        if (argument.TypedValue is { } typed)
        {
            result = new(argument.ResolvedType, typed);
            return true;
        }

        if (string.IsNullOrEmpty(argument.Prefix))
        {
            result = new(null, argument.Text);
            return true;
        }

        if (argument.IsResolved)
        {
            if (argument.Text is not { } resolvedText || (resolvedText.Length == 0 && int.TryParse(argument.Prefix.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
            {
                return false;
            }

            result = new(null, resolvedText);
            return true;
        }

        return argument.Text.Length == 0
            ? TryGetIndexerParameter(argument.Prefix, out result)
            : TryGetTypedIndexerArgument(argument, out result);
    }

    /// <summary>Reads a typed path parameter or retains an unrecognized parenthesized string.</summary>
    /// <param name="prefix">The parenthesized argument.</param>
    /// <param name="result">The resolved argument.</param>
    /// <returns>Whether the argument is available.</returns>
    private bool TryGetIndexerParameter(string prefix, out BindingIndexerArgument result)
    {
        result = default;
        if (!int.TryParse(prefix.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            result = new(null, $"({prefix})");
            return true;
        }

        if (index < 0 || index >= _pathDefinition.PathParameters.Count || _pathDefinition.PathParameters[index] is not { } value)
        {
            return false;
        }

        result = new(value.GetType(), value);
        return true;
    }

    /// <summary>Finds a direct indexer, then a view indexer or its current item as WPF permits.</summary>
    /// <param name="source">The preceding path value.</param>
    /// <param name="step">The indexer path step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="accessor">The resolved indexer.</param>
    /// <param name="emptyCurrency">Whether a selected view has no current item.</param>
    /// <returns>The chosen owner, or null if no matching owner exists.</returns>
    private object? ResolveIndexerOwner(object? source, BindingPathStep step, int index, SourceRevision? revision, out object? accessor, out bool emptyCurrency)
    {
        accessor = null;
        emptyCurrency = false;
        if (source is null)
        {
            _ = SelectIndexerOwner(null, null, index, revision);
            return null;
        }

        if (TryGetCachedIndexer(source, step, index, out var cached))
        {
            accessor = cached;
            return SelectIndexerOwner(source, null, index, revision);
        }

        if (GetIndexerArguments(step, revision) is not { } arguments)
        {
            _ = SelectIndexerOwner(null, null, index, revision);
            return null;
        }

        if (!IsCurrentRelativeSource(revision))
        {
            return null;
        }

        var name = GetPrecedingIndexerName(index);
        var request = new IndexerRequest(name, arguments);
        if (step.DrillIn != PathDrillIn.Always)
        {
            accessor = FindIndexer(source, request, index, revision);
            if (!IsCurrentRelativeSource(revision))
            {
                return null;
            }

            if (accessor is not null)
            {
                return SelectIndexerOwner(source, null, index, revision);
            }
        }

        return ResolveIndexerView(source, step, index, revision, request, out accessor, out emptyCurrency);
    }

    /// <summary>Tries the source's default view before considering its current item.</summary>
    /// <param name="source">The original source.</param>
    /// <param name="step">The indexer step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="request">The requested name and arguments.</param>
    /// <param name="accessor">The selected indexer.</param>
    /// <param name="emptyCurrency">Whether the selected view has no current item.</param>
    /// <returns>The selected owner, or null.</returns>
    private object? ResolveIndexerView(
        object source,
        BindingPathStep step,
        int index,
        SourceRevision? revision,
        IndexerRequest request,
        out object? accessor,
        out bool emptyCurrency)
    {
        accessor = null;
        emptyCurrency = false;
        var view = GetIndexerView(source);
        if (!IsCurrentRelativeSource(revision) || view is null)
        {
            _ = SelectIndexerOwner(null, null, index, revision);
            return null;
        }

        if (step.DrillIn != PathDrillIn.Always && !ReferenceEquals(view, source))
        {
            accessor = FindIndexer(view, request, index, revision);
            if (!IsCurrentRelativeSource(revision))
            {
                return null;
            }

            if (accessor is not null)
            {
                return SelectIndexerOwner(view, null, index, revision);
            }
        }

        return ResolveIndexerCurrent(view, step, index, revision, request, out accessor, out emptyCurrency);
    }

    /// <summary>Tries the current item when the step permits currency traversal.</summary>
    /// <param name="view">The collection view.</param>
    /// <param name="step">The indexer step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="request">The requested name and arguments.</param>
    /// <param name="accessor">The selected indexer.</param>
    /// <param name="emptyCurrency">Whether the selected view has no current item.</param>
    /// <returns>The selected current item, or null.</returns>
    private object? ResolveIndexerCurrent(
        ICollectionView view,
        BindingPathStep step,
        int index,
        SourceRevision? revision,
        IndexerRequest request,
        out object? accessor,
        out bool emptyCurrency)
    {
        accessor = null;
        emptyCurrency = false;
        if (step.DrillIn == PathDrillIn.Never)
        {
            _ = SelectIndexerOwner(null, null, index, revision);
            return null;
        }

        var current = SelectIndexerOwner(view.CurrentItem, view, index, revision);
        if (current is null)
        {
            emptyCurrency = IsCurrentRelativeSource(revision);
            return null;
        }

        accessor = FindIndexer(current, request, index, revision);
        return IsCurrentRelativeSource(revision) && accessor is not null ? current : null;
    }

    /// <summary>Reuses an unchanged source type's indexer and converted arguments.</summary>
    /// <param name="owner">The candidate source or view.</param>
    /// <param name="request">The requested name and arguments.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>The matching or cached indexer.</returns>
    private object? FindIndexer(object owner, IndexerRequest request, int index, SourceRevision? revision)
    {
        var type = owner.GetType();
        if (_pathOwnerTypes[index] == type && _pathProperties[index] is BindingIndexerAccessor existing)
        {
            return existing;
        }

        var descriptor = FindDataRowIndexer(owner, request, index, revision);
        if (descriptor is not null)
        {
            return descriptor;
        }

        RegisterBuiltInViewMetadata(type);
        return BindingIndexerResolver.Resolve(type, request.Name, request.Arguments);
    }

    /// <summary>Converts a row indexer to its named column or relation property.</summary>
    /// <param name="owner">The candidate row.</param>
    /// <param name="request">The indexer request.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>The matching descriptor, if any.</returns>
    private PropertyDescriptor? FindDataRowIndexer(object owner, IndexerRequest request, int index, SourceRevision? revision)
    {
        if (owner is not System.Data.DataRowView row || request.Arguments is not [{ Value: string name }] ||
            (request.Arguments[0].ExplicitType is not null && request.Arguments[0].ExplicitType != typeof(string)))
        {
            return null;
        }

        var descriptor = FindDataRowProperty(GetDataRowProperties(row), name);
        if (descriptor is null || !IsCurrentRelativeSource(revision))
        {
            return null;
        }

        _segments[index] = new(descriptor.Name, _segments[index].DrillIn);
        return descriptor;
    }

    /// <summary>Gets an unchanged direct owner's previously resolved indexer.</summary>
    /// <param name="source">The candidate source.</param>
    /// <param name="step">The current path step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="accessor">The cached indexer, if available.</param>
    /// <returns>Whether direct cached lookup is permitted.</returns>
    private bool TryGetCachedIndexer(object source, BindingPathStep step, int index, out BindingIndexerAccessor? accessor)
    {
        accessor = _pathProperties[index] as BindingIndexerAccessor;
        return step.DrillIn != PathDrillIn.Always && ReferenceEquals(_owners[index], source) && accessor is not null;
    }

    /// <summary>Gets the previous named indexed-property token, if any.</summary>
    /// <param name="index">The current path slot.</param>
    /// <returns>The previous property token, or null.</returns>
    private string? GetPrecedingIndexerName(int index) =>
        index > 0 && ReferenceEquals(_pathProperties[index - 1], MS.Internal.Data.IndexerPropertyInfo.Instance)
            ? _segments[index - 1].Name
            : null;

    /// <summary>Updates a currency subscription before returning its selected owner.</summary>
    /// <param name="owner">The selected owner.</param>
    /// <param name="view">The observed currency view, if any.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>The selected owner while the request remains current.</returns>
    private object? SelectIndexerOwner(object? owner, ICollectionView? view, int index, SourceRevision? revision)
    {
        var previous = _currencySubscriptions[index];
        if (!ReferenceEquals(previous?.View, view) && !ReplaceCurrencySubscription(view, index, revision))
        {
            return null;
        }

        return IsCurrentRelativeSource(revision) ? owner : null;
    }

    /// <summary>Retains a named or default indexer request and its arguments.</summary>
    /// <param name="Name">The optional indexed property name.</param>
    /// <param name="Arguments">The resolved arguments.</param>
    private readonly record struct IndexerRequest(string? Name, BindingIndexerArgument[] Arguments);
}
