// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Retains explicit path accessor identities independently of their display names.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Counts the delimiters surrounding a parameter index.</summary>
    private const int ParenthesisLength = 2;

    /// <summary>Retains the path whose early-bound parameter collection may be revised.</summary>
    private readonly PropertyPath _pathDefinition;

    /// <summary>Identifies the current path refresh, including synchronous application reentry.</summary>
    private ulong _pathRevision;

    /// <summary>Gets whether writable-path validation rejected the current source accessor.</summary>
    internal bool HasReadOnlySourceFailure { get; private set; }

    /// <summary>Reads the declared value type of the exact resolved accessor.</summary>
    /// <param name="accessor">The resolved accessor.</param>
    /// <returns>The accessor's value type or the direct-path object type.</returns>
    private static Type GetAccessorType(object? accessor) => accessor switch
    {
        DependencyProperty property => property.PropertyType,
        BindingIndexerAccessor property => property.ValueType,
        Reflection.PropertyInfo property => property.PropertyType,
        PropertyDescriptor property => property.PropertyType,
        _ => typeof(object),
    };

    /// <summary>Reads the actual resolved accessor name.</summary>
    /// <param name="accessor">The resolved accessor.</param>
    /// <returns>The property name, or null for a direct path.</returns>
    private static string? GetAccessorName(object? accessor) => accessor switch
    {
        DependencyProperty property => property.Name,
        BindingIndexerAccessor => Binding.IndexerName,
        Reflection.PropertyInfo property => property.Name,
        PropertyDescriptor property => property.Name,
        _ => null,
    };

    /// <summary>Reads the accessor directly, retaining dependency properties without CLR wrappers.</summary>
    /// <param name="accessor">The exact resolved accessor.</param>
    /// <param name="owner">The runtime owner.</param>
    /// <returns>The resolved property value.</returns>
    private static object? GetAccessorValue(object accessor, object owner) => accessor switch
    {
        DependencyProperty property => ((DependencyObject)owner).GetValue(property),
        BindingIndexerAccessor property => property.TryGetValue(owner, out var value) ? value : DependencyProperty.UnsetValue,
        Reflection.PropertyInfo property => property.GetValue(owner),
        PropertyDescriptor property => property.GetValue(owner),
        _ => DependencyProperty.UnsetValue,
    };

    /// <summary>Writes through the exact supplied accessor.</summary>
    /// <param name="accessor">The exact resolved accessor.</param>
    /// <param name="owner">The runtime owner.</param>
    /// <param name="value">The source value.</param>
    /// <param name="direct">Whether WPF uses a direct named CLR property setter.</param>
    private static void SetAccessorValue(object accessor, object owner, object? value, bool direct)
    {
        if (accessor is DependencyProperty dependency)
        {
            ((DependencyObject)owner).SetValue(dependency, value);
            return;
        }

        if (accessor is Reflection.PropertyInfo property)
        {
            property.SetValue(owner, value, direct ? Reflection.BindingFlags.DoNotWrapExceptions : Reflection.BindingFlags.Default, null, null, null);
            return;
        }

        if (accessor is BindingIndexerAccessor indexer)
        {
            indexer.SetValue(owner, value);
            return;
        }

        if (accessor is not PropertyDescriptor descriptor)
        {
            return;
        }

        descriptor.SetValue(owner, value);
    }

    /// <summary>Matches WPF's public-setter check while allowing custom property bags.</summary>
    /// <param name="property">The supplied property information.</param>
    /// <returns>Whether the property disallows source writes.</returns>
    private static bool IsReadOnly(Reflection.PropertyInfo property)
    {
        if (!property.CanWrite)
        {
            return true;
        }

        try
        {
            return property.GetSetMethod(true) is { IsPublic: false };
        }
        catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
        {
            // Custom PropertyInfo implementations may provide SetValue without method metadata.
            return false;
        }
    }

    /// <summary>Recognizes a numeric accessor reference without interpreting its property name.</summary>
    /// <param name="name">The parsed property token.</param>
    /// <param name="parameter">The referenced parameter index.</param>
    /// <returns>Whether the token has numeric accessor syntax.</returns>
    private static bool TryGetParameterIndex(string name, out int parameter)
    {
        parameter = 0;
        return name.Length > ParenthesisLength && name[0] == '(' && name[^1] == ')' &&
            int.TryParse(name.AsSpan(1, name.Length - ParenthesisLength), NumberStyles.Integer, CultureInfo.InvariantCulture, out parameter);
    }

    /// <summary>Rejects source writes through read-only accessors before invoking their getters.</summary>
    /// <param name="accessor">The exact leaf accessor.</param>
    /// <param name="owner">The leaf owner used in diagnostics.</param>
    private void CheckWritable(object accessor, object owner)
    {
        var readOnly = accessor switch
        {
            DependencyProperty property => property.ReadOnly,
            BindingIndexerAccessor { Property: { } property } => IsReadOnly(property),
            PropertyDescriptor property => property.IsReadOnly,
            Reflection.PropertyInfo property => IsReadOnly(property),
            _ => false,
        };
        HasReadOnlySourceFailure = readOnly;
        if (!readOnly)
        {
            return;
        }

        var name = accessor is BindingIndexerAccessor { Property: { } indexer } ? indexer.Name : GetAccessorName(accessor);
        throw new InvalidOperationException($"A TwoWay or OneWayToSource binding cannot write to the read-only property '{name}' on type '{owner.GetType()}'.");
    }

    /// <summary>Validates the final write accessor while preserving reentrant source authority.</summary>
    /// <param name="accessor">The exact resolved accessor.</param>
    /// <param name="owner">The property owner.</param>
    /// <param name="index">The path step index.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>Whether resolution may continue.</returns>
    private bool CheckWritableLeaf(object accessor, object owner, int index, SourceRevision? revision)
    {
        if (!_writesSource || index != _segments.Length - 1)
        {
            return true;
        }

        CheckWritable(accessor, owner);
        return IsCurrentRelativeSource(revision);
    }

    /// <summary>Rechecks a previously rejected accessor before its cached owner can expose a value.</summary>
    /// <param name="accessor">The cached accessor, when available.</param>
    /// <param name="owner">The cached source owner.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="revision">The current source authority.</param>
    /// <returns>Whether the accessor may be read.</returns>
    private bool AcceptCachedAccessor(object? accessor, object owner, int index, SourceRevision? revision) =>
        accessor is not null && (!HasReadOnlySourceFailure || CheckWritableLeaf(accessor, owner, index, revision));

    /// <summary>Gets the supplied accessor when a changed owner requires new resolution.</summary>
    /// <param name="index">The path step index.</param>
    /// <returns>The exact currently supplied parameter, or null for an ordinary property.</returns>
    private object? ResolveParameterAccessor(int index)
    {
        var name = _segments[index].Name;
        return TryGetParameterIndex(name, out var parameter) && parameter >= 0 && parameter < _pathDefinition.PathParameters.Count
            ? _pathDefinition.PathParameters[parameter]
            : null;
    }

    /// <summary>
    /// Gets the source of a path whose first step is a static property supplied as a path parameter. Such a path needs no item: the
    /// stand-in of the declaring type is its source, as in WPF.
    /// </summary>
    /// <returns>The stand-in of the type that declares the property; null for any other path.</returns>
    private StaticPropertySource? ResolveStaticSource()
    {
        if (_segments.Length == 0 || _segments[0].IsIndexer ||
            ResolveParameterAccessor(0) is not Reflection.PropertyInfo { GetMethod.IsStatic: true, DeclaringType: { } declaringType })
        {
            return null;
        }

        if (_target is FrameworkElement)
        {
            ClearNameSubscriptions();
            ClearRelativeSubscriptions();
        }

        return StaticPropertySource.For(declaringType);
    }

    /// <summary>Resolves an ordinary property while preserving the existing CLR lookup policy.</summary>
    /// <param name="ownerType">The runtime owner type.</param>
    /// <param name="name">The path member name.</param>
    /// <returns>The resolved ordinary property.</returns>
    private Reflection.PropertyInfo? ResolveNamedProperty(Type ownerType, string name)
    {
        var key = (ownerType, name);
        ref var resolved = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_properties ??= [], key, out _);
        resolved ??= PropertyPathIndexedAccessor.Resolve(ownerType, name);
        return resolved;
    }

    /// <summary>Combines tree-context authority with path refresh authority.</summary>
    /// <param name="Relative">The optional relative-context revision.</param>
    /// <param name="Path">The path refresh revision.</param>
    private readonly record struct SourceRevision(ulong? Relative, ulong Path);
}
