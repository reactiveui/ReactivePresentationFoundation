// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace RpfNativeXamlProbe;

/// <summary>Parses framework objects before any direct framework object construction or reflection roots.</summary>
internal static class Program
{
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static void Main()
    {
        // Keep this first: direct construction must not seed schema, constructor or member metadata.
        var empty = (TextBlock)XamlReader.Parse($"<TextBlock xmlns=\"{PresentationNamespace}\" />");
        Require(empty.Text == string.Empty, "default text block constructed through public XAML");
        Console.WriteLine("native-public-xaml-constructor: PASS");

        foreach (var tag in new[] { "FlowDocument", "Paragraph", "Run" })
        {
            var instance = XamlReader.Parse($"<{tag} xmlns=\"{PresentationNamespace}\" />");
            Require(instance.GetType().FullName == "System.Windows.Documents." + tag, "exact document factory type");
        }

        Console.WriteLine("native-public-xaml-document-constructors: PASS");

        var automatic = (TextBlock)XamlReader.Parse($"<TextBlock xmlns=\"{PresentationNamespace}\" LineHeight=\"Auto\" LineStackingStrategy=\"BlockLineHeight\" Text=\"A&#10;B\" />");
        Require(double.IsNaN(automatic.LineHeight) && automatic.LineStackingStrategy == LineStackingStrategy.BlockLineHeight && automatic.Text == "A\nB", "Auto and strategy conversion");
        var numeric = (TextBlock)XamlReader.Parse($"<TextBlock xmlns=\"{PresentationNamespace}\" LineHeight=\"18pt\" LineStackingStrategy=\"MaxHeight\" Text=\"C\" />");
        Require(numeric.LineHeight == 24 && numeric.LineStackingStrategy == LineStackingStrategy.MaxHeight && numeric.Text == "C", "length-unit and enum conversion");
        Require(!ReferenceEquals(empty, automatic) && !ReferenceEquals(automatic, numeric), "cached schema creates independent instances");
        Console.WriteLine("native-public-xaml-line-properties: PASS");

        var rejected = false;
        try
        {
            _ = XamlReader.Parse($"<TextBlock xmlns=\"{PresentationNamespace}\" LineHeight=\"0\" />");
        }
        catch (XamlParseException)
        {
            rejected = true;
        }

        Require(rejected, "invalid line height retains XAML validation failure");
        Console.WriteLine("native-public-xaml-validation: PASS");
    }

    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }
}
