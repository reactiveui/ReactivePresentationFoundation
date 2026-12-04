// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using MS.Internal.Text;
using InlineTextEffectCapture = System.Windows.Controls.TextEffectRenderSupport.TextEffectCapture;

namespace System.Windows.Controls;

/// <summary>Projects private mnemonic content without changing exposed logical runs.</summary>
public partial class TextBlock
{
    /// <summary>Retains native cue styling when a private mnemonic Run becomes a directly hosted inline.</summary>
    /// <param name="run">The current leaf.</param>
    /// <param name="decorations">Decorations already captured from the leaf and its enclosing scopes.</param>
    /// <returns>The complete transferred mnemonic decoration scopes.</returns>
    private static InlineDecoration[] CaptureTransferredMnemonicDecorations(Run run, InlineDecoration[] decorations)
    {
        if (!run.IsAccessTextMnemonicScope)
        {
            return decorations;
        }

        if (run.HasNonDefaultValueSource(Inline.TextDecorationsProperty))
        {
            return CaptureInlineDecorations(run.TextDecorations, run.Foreground, decorations);
        }

        if (!KeyboardNavigation.GetShowKeyboardCues(run))
        {
            return decorations;
        }

        var cues = CaptureInlineDecorations(System.Windows.TextDecorations.Underline, run.Foreground, decorations);
        return CaptureInlineDecorations(System.Windows.TextDecorations.Underline, run.Foreground, cues);
    }

    /// <summary>Captures a mnemonic run with its marker omitted and its cue scoped to the key.</summary>
    /// <param name="run">The exposed physical run.</param>
    /// <param name="style">Its effective appearance.</param>
    /// <param name="text">The drawing text buffer.</param>
    /// <param name="ranges">The captured appearance ranges.</param>
    /// <param name="decorations">The enclosing decoration scopes.</param>
    /// <param name="effectCapture">The current text effect capture.</param>
    /// <returns>Whether the run supplied a private mnemonic projection.</returns>
    private static bool TryAppendAccessTextRun(
        Run run,
        InlineLayoutStyle style,
        StringBuilder text,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] decorations,
        InlineTextEffectCapture effectCapture)
    {
        var owner = FindAccessTextOwner(run);
        if (owner is null || !owner.TryGetRenderingMnemonic(run, out var marker, out var length))
        {
            return false;
        }

        var value = run.PhysicalText;
        var mnemonic = run.GetAccessTextMnemonic(out _, out _)!;
        var position = effectCapture.Position;
        AppendLayoutRange(value[..marker], style, null, text, ranges, decorations, effectCapture.Capture(run.TextEffects));
        effectCapture.Position += marker + 1;
        var keyStyle = new InlineLayoutStyle(
            mnemonic.FontFamily,
            mnemonic.FontStyle,
            mnemonic.FontWeight,
            mnemonic.FontStretch,
            mnemonic.FontSize,
            mnemonic.Foreground,
            mnemonic.RenderingBackground,
            mnemonic.HasNonDefaultValueSource(Inline.BaselineAlignmentProperty) ? mnemonic.BaselineAlignment : style.Alignment)
        {
            Culture = DynamicPropertyReader.GetCultureInfo(mnemonic),
            Numbers = DynamicPropertyReader.GetNumberSubstitutionOrNull(mnemonic),
            Language = DynamicPropertyReader.GetShapingLanguage(mnemonic),
        };
        var keyDecorations = decorations;
        var ownDecorations = mnemonic.TextDecorations;
        if (!mnemonic.HasNonDefaultValueSource(Inline.TextDecorationsProperty) &&
            KeyboardNavigation.GetShowKeyboardCues(mnemonic))
        {
            ownDecorations = System.Windows.TextDecorations.Underline;
        }

        keyDecorations = CaptureInlineDecorations(ownDecorations, mnemonic.Foreground, keyDecorations);
        keyDecorations = CaptureInlineDecorations(ownDecorations, mnemonic.Foreground, keyDecorations);
        AppendLayoutRange(value.Substring(marker + 1, length), keyStyle, null, text, ranges, keyDecorations, effectCapture.Capture(mnemonic.TextEffects));
        effectCapture.Position += length + 1;
        AppendLayoutRange(value[(marker + 1 + length)..], style, null, text, ranges, decorations, effectCapture.Capture(run.TextEffects));
        effectCapture.Position = position + 1;
        return true;
    }

    /// <summary>Finds the logical access-text owner through any enclosing inline scopes.</summary>
    /// <param name="run">The current text leaf.</param>
    /// <returns>The owning mnemonic host, or null.</returns>
    private static AccessText? FindAccessTextOwner(Run run)
    {
        for (DependencyObject? current = run.Parent; current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (current is AccessText accessText)
            {
                return accessText;
            }
        }

        return null;
    }
}
