// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;

namespace EventSetterConverterOracle;

/// <summary>Calls the converter with the genuine writer context.</summary>
public sealed class ProbeExtension : MarkupExtension
{
    /// <summary>Gets or sets whether the source is an integer.</summary>
    public bool NonString { get; set; }

    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        const int IntegerSource = 42;
        ArgumentNullException.ThrowIfNull(serviceProvider);
        var root = (Root)((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject;
        var target = ((IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!).TargetObject;
        root.ProviderType = serviceProvider.GetType().FullName;
        root.TargetType = target.GetType().FullName;
        try
        {
            root.Probe = new EventSetterHandlerConverter().ConvertFrom(
                (ITypeDescriptorContext)serviceProvider,
                CultureInfo.InvariantCulture,
                NonString ? IntegerSource : "Handler");
        }
        catch (Exception exception)
        {
            root.Probe = exception;
        }

        return target is EventSetter ? new RoutedEventHandler(root.Handler) : root.Probe!;
    }
}
