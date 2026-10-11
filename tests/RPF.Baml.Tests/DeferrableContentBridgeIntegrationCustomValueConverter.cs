// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace DeferredFixture;

/// <summary>Records conversion and services selected by the destination member.</summary>
public sealed class DeferrableContentBridgeIntegrationCustomValueConverter : TypeConverter
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationCustomValueConverter"/> class.</summary>
    public DeferrableContentBridgeIntegrationCustomValueConverter()
    {
        var state = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        if (state is null)
        {
            return;
        }

        state.ConverterConstructions++;
    }

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        var state = DeferrableContentBridgeIntegrationCustomConverterState.Current
            ?? throw new InvalidOperationException("The converter test state is unavailable.");
        state.Conversions++;
        state.Input = value;
        state.Context = context;
        state.Culture = culture;
        var provider = (IProvideValueTarget?)context?.GetService(typeof(IProvideValueTarget));
        state.Target = provider?.TargetObject;
        state.TargetProperty = provider?.TargetProperty;
        if (state.Failure is not null)
        {
            throw state.Failure;
        }

        return new DeferrableContentBridgeIntegrationCustomConverterValue(text);
    }
}
