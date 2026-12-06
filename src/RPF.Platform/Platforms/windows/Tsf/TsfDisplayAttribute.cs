// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextServicesDisplayAttribute.cs.
namespace RPF.Platform.Windows;

/// <summary>Mirrors the <c>TF_DISPLAYATTRIBUTE</c> that a text service gives a clause of the composition, and maps it to the clause styles of the text controls.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TsfDisplayAttribute
{
    /// <summary>Gets or sets the type of the text color, <c>TF_DA_COLORTYPE</c>.</summary>
    internal int TextColorType { get; set; }

    /// <summary>Gets or sets the text color index or color reference.</summary>
    internal int TextColor { get; set; }

    /// <summary>Gets or sets the type of the background color.</summary>
    internal int BackgroundColorType { get; set; }

    /// <summary>Gets or sets the background color index or color reference.</summary>
    internal int BackgroundColor { get; set; }

    /// <summary>Gets or sets the line style, <c>TF_DA_LINESTYLE</c>.</summary>
    internal int LineStyle { get; set; }

    /// <summary>Gets or sets whether the line is bold, a <c>BOOL</c>.</summary>
    internal int BoldLine { get; set; }

    /// <summary>Gets or sets the type of the line color.</summary>
    internal int LineColorType { get; set; }

    /// <summary>Gets or sets the line color index or color reference.</summary>
    internal int LineColor { get; set; }

    /// <summary>Gets or sets the attribute that tells how far the conversion of the clause has gone, <c>TF_DA_ATTR_INFO</c>.</summary>
    internal int Attribute { get; set; }

    /// <summary>Adds a clause to a list of clauses, joining it to the clause before it when both have the same style.</summary>
    /// <param name="runs">The clauses so far.</param>
    /// <param name="start">The start of the clause in the composition text.</param>
    /// <param name="length">The length of the clause.</param>
    /// <param name="style">The style of the clause.</param>
    internal static void AddRun(List<ImePreeditRun> runs, int start, int length, ImePreeditStyle style)
    {
        if (length <= 0)
        {
            return;
        }

        if (runs.Count != 0 && runs[^1] is { } last && last.Style == style && last.Start + last.Length == start)
        {
            runs[^1] = new(last.Start, last.Length + length, style);
            return;
        }

        runs.Add(new(start, length, style));
    }

    /// <summary>Maps the display attribute to the clause style, as the composition adorner of WPF draws it: by its line style and weight.</summary>
    /// <returns>The style; no line is fixed text, and the lines that the controls cannot draw (dash, squiggle) are drawn dotted.</returns>
    internal readonly ImePreeditStyle ToStyle() => LineStyle switch
    {
        TsfConstants.LineSolid when BoldLine != 0 => ImePreeditStyle.TargetConverted,
        TsfConstants.LineSolid => ImePreeditStyle.TargetNotConverted,
        TsfConstants.LineDot or TsfConstants.LineDash or TsfConstants.LineSquiggle => ImePreeditStyle.Input,
        _ => ImePreeditStyle.FixedConverted,
    };
}
