// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Compiles supported numeric resource declarations.</summary>
internal sealed partial class ResourceEmitter
{
    /// <summary>Compiles a WPF-compatible CLR double resource.</summary>
    /// <param name="element">The numeric declaration.</param>
    /// <returns>The numeric construction expression.</returns>
    private string EmitDoubleResource(XamlElement element)
    {
        ValidateAttributes(element, []);
        if (element.HasElements || !double.TryParse(element.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            throw _syntax.Error(element, "Double resources require a numeric literal without child elements.");
        }

        return $"global::System.Double.Parse({XamlSyntax.Quote(element.Value)}, global::System.Globalization.NumberStyles.Float, global::System.Globalization.CultureInfo.InvariantCulture)";
    }
}
