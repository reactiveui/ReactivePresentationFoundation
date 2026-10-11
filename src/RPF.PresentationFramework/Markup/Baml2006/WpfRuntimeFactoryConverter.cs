// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using System.Xaml.Schema;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Combines ordinary converter descriptor identity with a directly callable converter factory.</summary>
internal sealed class WpfRuntimeFactoryConverter : XamlValueConverter<TypeConverter>
{
    /// <summary>The directly callable converter constructor.</summary>
    private readonly Func<TypeConverter> _factory;

    /// <summary>Initializes a new instance of the <see cref="WpfRuntimeFactoryConverter"/> class.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="targetType">The ordinary descriptor's target type.</param>
    /// <param name="name">The ordinary descriptor's name.</param>
    /// <param name="factory">The directly callable converter constructor.</param>
    internal WpfRuntimeFactoryConverter(Type converterType, XamlType targetType, string name, Func<TypeConverter> factory)
        : base(converterType, targetType, name)
    {
        _factory = factory;
    }

    /// <summary>Creates the converter without discovering a constructor through reflection.</summary>
    /// <returns>The converter instance.</returns>
    protected override TypeConverter CreateInstance() => _factory();
}
