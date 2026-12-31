// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextServicesDisplayAttribute.cs.
using RPF.Platform.Windows.Interop;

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
    internal static void AddRun(List<ImePreeditRun> runs, int start, int length, ImePreeditStyle style) =>
        AddRun(runs, new(start, length, style));

    /// <summary>Coalesces only adjacent clauses of identical appearance.</summary>
    /// <param name="runs">The clauses so far.</param>
    /// <param name="run">The new clause.</param>
    internal static void AddRun(List<ImePreeditRun> runs, in ImePreeditRun run)
    {
        var (start, length, style) = run;
        if (length <= 0)
        {
            return;
        }

        if (runs.Count != 0 && runs[^1] is { } last && last.Style == style && last.Start + last.Length == start
            && last.BoldUnderline == run.BoldUnderline && last.UnderlineArgb == run.UnderlineArgb)
        {
            runs[^1] = last with { Length = last.Length + length };
            return;
        }

        runs.Add(run);
    }

    /// <summary>Decodes the line appearance before adjacent ranges are combined.</summary>
    /// <param name="start">The UTF-16 offset in the composition.</param>
    /// <param name="length">The length of the clause.</param>
    /// <returns>The decorated clause.</returns>
    internal readonly ImePreeditRun ToRun(int start, int length)
    {
        const int SystemColor = 1;
        const int ColorReference = 2;
        const uint Opaque = 0xFF000000;
        const uint GreenMask = 0xFF00;
        const int BlueShift = 16;
        uint? value = LineColorType switch
        {
            ColorReference => unchecked((uint)LineColor),
            SystemColor when OperatingSystem.IsWindows() => UnsafeNativeMethods.GetSysColor(LineColor),
            _ => null,
        };
        return new(start, length, ToStyle())
        {
            BoldUnderline = BoldLine != 0,
            UnderlineArgb = value is uint rgb ? Opaque | ((rgb & byte.MaxValue) << BlueShift) | (rgb & GreenMask) | ((rgb >> BlueShift) & byte.MaxValue) : null,
        };
    }

    /// <summary>Maps the display attribute to the clause style, as the composition adorner of WPF draws it: by its line style and weight.</summary>
    /// <returns>The line style, with no line represented by fixed text.</returns>
    internal readonly ImePreeditStyle ToStyle() => LineStyle switch
    {
        TsfConstants.LineSolid when BoldLine != 0 => ImePreeditStyle.TargetConverted,
        TsfConstants.LineSolid => ImePreeditStyle.TargetNotConverted,
        TsfConstants.LineDot => ImePreeditStyle.Input,
        TsfConstants.LineDash => ImePreeditStyle.Dashed,
        TsfConstants.LineSquiggle => ImePreeditStyle.Squiggle,
        _ => ImePreeditStyle.FixedConverted,
    };
}
