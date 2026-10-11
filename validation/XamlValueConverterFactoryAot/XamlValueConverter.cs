// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml.Schema;

/// <summary>Minimal descriptor contract used only by the generator fixture.</summary>
/// <typeparam name="TConverterBase">The converter base type.</typeparam>
public sealed class XamlValueConverter<TConverterBase>
    where TConverterBase : class
{
    /// <summary>The converter implementation type.</summary>
    private readonly Type _converterType;

    /// <summary>Initializes a new instance of the <see cref="XamlValueConverter{TConverterBase}"/> class.</summary>
    /// <param name="converterType">The implementation type.</param>
    /// <param name="targetType">The optional fixture target.</param>
    public XamlValueConverter(Type converterType, XamlType? targetType)
    {
        _converterType = converterType;
        TargetType = targetType;
    }

    /// <summary>Gets the optional fixture target.</summary>
    public XamlType? TargetType { get; }

    /// <summary>Gets a newly created registered fixture converter.</summary>
    public TConverterBase ConverterInstance => (TConverterBase)RPF.XamlValueConverterRegistry.CreateInstance(_converterType)!;
}
