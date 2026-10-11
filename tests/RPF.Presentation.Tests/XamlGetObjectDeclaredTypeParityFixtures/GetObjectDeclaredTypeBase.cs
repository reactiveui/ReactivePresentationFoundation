// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Declares receiver callbacks for the property's schema type.</summary>
[XamlSetTypeConverter(nameof(ReceiveConverter))]
[XamlSetMarkupExtension(nameof(ReceiveMarkup))]
public class GetObjectDeclaredTypeBase
{
    /// <summary>Gets or sets a number requiring a converter.</summary>
    public int Number { get; set; }

    /// <summary>Gets or sets the markup extension result.</summary>
    public string? Text { get; set; }

    /// <summary>Gets or sets the number of base converter callbacks.</summary>
    public int BaseConverterCalls { get; set; }

    /// <summary>Gets or sets the number of derived converter callbacks.</summary>
    public int DerivedConverterCalls { get; set; }

    /// <summary>Gets or sets the number of base markup callbacks.</summary>
    public int BaseMarkupCalls { get; set; }

    /// <summary>Gets or sets the number of derived markup callbacks.</summary>
    public int DerivedMarkupCalls { get; set; }

    /// <summary>Gets or sets the converter callback sender.</summary>
    public object? ConverterSender { get; set; }

    /// <summary>Gets or sets the converter service target.</summary>
    public object? ConverterTarget { get; set; }

    /// <summary>Gets or sets the markup callback sender.</summary>
    public object? MarkupSender { get; set; }

    /// <summary>Gets or sets the markup service target.</summary>
    public object? MarkupTarget { get; set; }

    /// <summary>Records the converter receiver and its service target.</summary>
    /// <param name="sender">The actual retrieved object.</param>
    /// <param name="args">The callback arguments.</param>
    public static void ReceiveConverter(object sender, XamlSetTypeConverterEventArgs args)
    {
        var target = (GetObjectDeclaredTypeBase)sender;
        target.BaseConverterCalls++;
        target.ConverterSender = sender;
        target.ConverterTarget = ((IProvideValueTarget)args.ServiceProvider.GetService(typeof(IProvideValueTarget))!).TargetObject;
    }

    /// <summary>Records the markup receiver and its service target.</summary>
    /// <param name="sender">The actual retrieved object.</param>
    /// <param name="args">The callback arguments.</param>
    public static void ReceiveMarkup(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        var target = (GetObjectDeclaredTypeBase)sender;
        target.BaseMarkupCalls++;
        target.MarkupSender = sender;
        target.MarkupTarget = ((IProvideValueTarget)args.ServiceProvider.GetService(typeof(IProvideValueTarget))!).TargetObject;
    }
}
