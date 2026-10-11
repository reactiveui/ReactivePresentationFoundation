// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks nested inline content and visual child access against WPF.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>Checks that nested inline text is parsed in document order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NestedSpansParseEscapesAndFirstMnemonic()
    {
        var control = new AccessText();
        var nested = new Span();
        nested.Inlines.Add(new Run("__Escaped _A"));
        var outer = new Span();
        outer.Inlines.Add(nested);
        outer.Inlines.Add(new Run("_B"));

        ((IAddChild)control).AddChild(outer);

        var renderer = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(control.AccessKey).IsEqualTo('A');
        await Assert.That(new TextRange(renderer.ContentStart, renderer.ContentEnd).Text).IsEqualTo("_Escaped _A_B");
    }

    /// <summary>Checks the renderer and exception data exposed to subclasses.</summary>
    /// <param name="index">An invalid visual child index.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(1)]
    public async Task VisualChildRejectsInvalidIndex(int index)
    {
        var control = new ExposedAccessText();
        await Assert.That(control.GetChild(0)).IsSameReferenceAs(VisualTreeHelper.GetChild(control, 0));
        var exception = await Assert.That(() => control.GetChild(index)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception?.ActualValue).IsEqualTo(index);
        await Assert.That(exception?.ParamName).IsEqualTo("index");
    }

    /// <summary>Checks edits to the detached old mnemonic after replacing the control's text.</summary>
    /// <param name="editOuter">Whether to replace the outer run instead of its mnemonic run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedMnemonicEditsDoNotChangeReplacementText(bool editOuter)
    {
        var control = new AccessText { Text = "_A" };
        var renderer = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)renderer.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)!;
        control.Text = "_B";

        if (editOuter)
        {
            outer.Text = "_Z";
        }
        else
        {
            hidden.Text = "Z";
        }

        await Assert.That(control.Text).IsEqualTo("_B");
        await Assert.That(control.AccessKey).IsEqualTo('B');
        await Assert.That(new TextRange(renderer.ContentStart, renderer.ContentEnd).Text).IsEqualTo("_B");
        await Assert.That(outer.Parent).IsNull();
        await Assert.That(outer.Text).IsEqualTo("_Z");
        await Assert.That(hidden.Text).IsEqualTo(editOuter ? "A" : "Z");
        await Assert.That(hidden.Parent).IsSameReferenceAs(editOuter ? null : outer);
    }

    /// <summary>Exposes the protected visual-child contract.</summary>
    private sealed class ExposedAccessText : AccessText
    {
        /// <summary>Gets the visual at the specified index.</summary>
        /// <param name="index">The child index.</param>
        /// <returns>The visual child.</returns>
        public Visual GetChild(int index) => GetVisualChild(index);
    }
}
