// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Xaml.Schema;

/// <summary>Describes and lazily creates a converter for a XAML type.</summary>
/// <typeparam name="TConverterBase">The required converter base type.</typeparam>
[SuppressMessage("Design", "SST2301", Justification = "The canonical API is an extensible class implementing IEquatable of itself.")]
public class XamlValueConverter<TConverterBase> : IEquatable<XamlValueConverter<TConverterBase>>
    where TConverterBase : class
{
    /// <summary>Retains the immutable descriptor name.</summary>
    private readonly string _name;

    /// <summary>Retains the immutable converter implementation type.</summary>
    private readonly Type _converterType;

    /// <summary>Retains the immutable target XAML type.</summary>
    private readonly XamlType _targetType;

    /// <summary>Retains the successfully created converter instance.</summary>
    private TConverterBase _instance;

    /// <summary>Distinguishes successful null creation from an uninitialized converter.</summary>
    private volatile bool _instanceIsSet;

    /// <summary>Initializes a new instance of the <see cref="XamlValueConverter{TConverterBase}"/> class.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="targetType">The target XAML type.</param>
    public XamlValueConverter(Type converterType, XamlType targetType)
        : this(converterType, targetType, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlValueConverter{TConverterBase}"/> class.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="targetType">The target XAML type.</param>
    /// <param name="name">The descriptor name, or null to derive a name.</param>
    public XamlValueConverter(Type converterType, XamlType targetType, string name)
    {
        if (converterType is null && targetType is null && name is null)
        {
            throw new ArgumentException("One of the following arguments must be non-null: 'converterType, targetType, name'.");
        }

        _converterType = converterType;
        _targetType = targetType;
        _name = name ?? GetDefaultName();
    }

    /// <summary>Gets the converter instance, creating it on first successful access.</summary>
    public TConverterBase ConverterInstance
    {
        get
        {
            if (!_instanceIsSet)
            {
                _ = Interlocked.CompareExchange(ref _instance, CreateInstance(), null);
                _instanceIsSet = true;
            }

            return Volatile.Read(ref _instance);
        }
    }

    /// <summary>Gets the descriptor name.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public string Name
    {
        get => _name;
    }

    /// <summary>Gets the converter implementation type.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public Type ConverterType
    {
        get => _converterType;
    }

    /// <summary>Gets the target XAML type.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public XamlType TargetType
    {
        get => _targetType;
    }

    /// <summary>Compares two converter descriptors for equality.</summary>
    /// <param name="converter1">The first descriptor.</param>
    /// <param name="converter2">The second descriptor.</param>
    /// <returns>Whether both descriptors are equal.</returns>
    [SuppressMessage("Design", "SST2464", Justification = "Equality and hashing use only immutable constructor-supplied descriptor identity; the lazy converter cache is excluded.")]
    public static bool operator ==(XamlValueConverter<TConverterBase> converter1, XamlValueConverter<TConverterBase> converter2)
    {
        if (converter1 is null)
        {
            return converter2 is null;
        }

        if (converter2 is null)
        {
            return false;
        }

        return converter1.ConverterType == converter2.ConverterType && converter1.TargetType == converter2.TargetType && converter1.Name == converter2.Name;
    }

    /// <summary>Compares two converter descriptors for inequality.</summary>
    /// <param name="converter1">The first descriptor.</param>
    /// <param name="converter2">The second descriptor.</param>
    /// <returns>Whether the descriptors differ.</returns>
    [SuppressMessage("Style", "SST1172", Justification = "Inequality must complement the canonical equality operator without recursively calling itself.")]
    public static bool operator !=(XamlValueConverter<TConverterBase> converter1, XamlValueConverter<TConverterBase> converter2) => !(converter1 == converter2);

    /// <inheritdoc/>
    public override string ToString() => Name;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is XamlValueConverter<TConverterBase> other && this == other;

    /// <summary>Compares converter descriptors.</summary>
    /// <param name="other">The descriptor to compare.</param>
    /// <returns>Whether all descriptor components are equal.</returns>
    public bool Equals(XamlValueConverter<TConverterBase> other) => this == other;

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = Name.GetHashCode();
        if (ConverterType is not null)
        {
            hash ^= ConverterType.GetHashCode();
        }

        if (TargetType is not null)
        {
            hash ^= TargetType.GetHashCode();
        }

        return hash;
    }

    /// <summary>Creates the converter instance.</summary>
    /// <returns>The converter instance, or null when no implementation type exists.</returns>
    [SuppressMessage("Style", "RCS1146", Justification = "Canonical behavior dereferences a null target for EnumConverter and must retain that exception.")]
    protected virtual TConverterBase CreateInstance()
    {
        if (ConverterType == typeof(EnumConverter) && TargetType.UnderlyingType is not null && TargetType.UnderlyingType.IsEnum)
        {
            return (TConverterBase)(object)new EnumConverter(TargetType.UnderlyingType);
        }

        if (ConverterType is null)
        {
            return null;
        }

        if (!typeof(TConverterBase).IsAssignableFrom(ConverterType))
        {
            throw new XamlSchemaException($"Converter type '{ConverterType}' must derive from '{typeof(TConverterBase)}'.");
        }

        return (TConverterBase)(RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && RPF.XamlValueConverterRegistry.ReflectionFallbackEnabled
            ?CreateInstanceWithReflection(ConverterType)
            : RPF.XamlValueConverterRegistry.CreateInstance(ConverterType));
    }

    /// <summary>Creates a converter through its public parameterless constructor, which trimming may have removed.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <returns>The newly constructed instance.</returns>
    [RequiresUnreferencedCode("Converter construction by type requires the converter's public constructor to be preserved.")]
    private static object CreateInstanceWithReflection(Type converterType) => Activator.CreateInstance(converterType, null);

    /// <summary>Derives the descriptor name from its available type information.</summary>
    /// <returns>The default converter name.</returns>
    private string GetDefaultName()
    {
        if (ConverterType is null)
        {
            return TargetType.Name;
        }

        return TargetType is null ? ConverterType.Name : $"{ConverterType.Name}({TargetType.Name})";
    }
}
