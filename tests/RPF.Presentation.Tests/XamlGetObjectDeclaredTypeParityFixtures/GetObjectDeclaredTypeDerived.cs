// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Declares distinguishable runtime-type receiver callbacks.</summary>
[XamlSetTypeConverter(nameof(ReceiveDerivedConverter))]
[XamlSetMarkupExtension(nameof(ReceiveDerivedMarkup))]
public sealed class GetObjectDeclaredTypeDerived : GetObjectDeclaredTypeBase
{
    /// <summary>Records a derived converter callback.</summary>
    /// <param name="sender">The actual retrieved object.</param>
    /// <param name="args">The callback arguments.</param>
    public static void ReceiveDerivedConverter(object sender, XamlSetTypeConverterEventArgs args)
    {
        ((GetObjectDeclaredTypeDerived)sender).DerivedConverterCalls++;
        args.CallBase();
    }

    /// <summary>Records a derived markup callback.</summary>
    /// <param name="sender">The actual retrieved object.</param>
    /// <param name="args">The callback arguments.</param>
    public static void ReceiveDerivedMarkup(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        ((GetObjectDeclaredTypeDerived)sender).DerivedMarkupCalls++;
        args.CallBase();
    }
}
