// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks AccessText text-pointer topology against genuine WPF observations.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>The publicly enumerated outer run's identity role.</summary>
    private const string OuterRunRole = "outer";

    /// <summary>The private mnemonic run's identity role.</summary>
    private const string HiddenRunRole = "hidden";

    /// <summary>Checks every forward context boundary, including hidden mnemonic Run identities.</summary>
    /// <param name="text">The assigned access text.</param>
    /// <param name="rawText">The publicly exposed Run and TextRange text.</param>
    /// <param name="expected">Offset, parent identity, contexts, text runs and adjacent element identities.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("_A", "_A", "0|owner|ElementStart|None|||outer|-\n1|outer|ElementStart|ElementStart|||hidden|outer\n2|hidden|Text|ElementStart|A||-|hidden\n3|hidden|ElementEnd|Text||A|hidden|-\n4|outer|ElementEnd|ElementEnd|||outer|hidden\n5|owner|None|ElementEnd|||-|outer")]
    [Arguments("A_B_C", "A_B_C", "0|owner|ElementStart|None|||outer|-\n1|outer|Text|ElementStart|A||-|outer\n2|outer|ElementStart|Text||A|hidden|-\n3|hidden|Text|ElementStart|B||-|hidden\n4|hidden|ElementEnd|Text||B|hidden|-\n5|outer|Text|ElementEnd|_C||-|hidden\n7|outer|ElementEnd|Text||_C|outer|-\n8|owner|None|ElementEnd|||-|outer")]
    [Arguments("___A", "__A", "0|owner|ElementStart|None|||outer|-\n1|outer|Text|ElementStart|_||-|outer\n2|outer|ElementStart|Text||_|hidden|-\n3|hidden|Text|ElementStart|A||-|hidden\n4|hidden|ElementEnd|Text||A|hidden|-\n5|outer|ElementEnd|ElementEnd|||outer|hidden\n6|owner|None|ElementEnd|||-|outer")]
    public async Task TextPointersExposeNestedMnemonicRun(string text, string rawText, string expected)
    {
        var control = new AccessText { Text = text };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var run = (Run)child.Inlines.FirstInline;
        List<string> contexts = [];
        Run? mnemonic = null;
        for (var pointer = child.ContentStart; pointer is not null; pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetAdjacentElement(LogicalDirection.Forward) is Run candidate && !ReferenceEquals(candidate, run))
            {
                mnemonic = candidate;
            }

            var offset = child.ContentStart.GetOffsetToPosition(pointer);
            var parent = Role(pointer.Parent, control, run);
            var forward = pointer.GetPointerContext(LogicalDirection.Forward);
            var backward = pointer.GetPointerContext(LogicalDirection.Backward);
            var forwardText = pointer.GetTextInRun(LogicalDirection.Forward);
            var backwardText = pointer.GetTextInRun(LogicalDirection.Backward);
            var forwardElement = Role(pointer.GetAdjacentElement(LogicalDirection.Forward), control, run);
            var backwardElement = Role(pointer.GetAdjacentElement(LogicalDirection.Backward), control, run);
            contexts.Add(string.Create(CultureInfo.InvariantCulture, $"{offset}|{parent}|{forward}|{backward}|{forwardText}|{backwardText}|{forwardElement}|{backwardElement}"));
            if (pointer.CompareTo(child.ContentEnd) == 0)
            {
                break;
            }
        }

        await Assert.That(string.Join('\n', contexts)).IsEqualTo(expected);
        await Assert.That(run.Text).IsEqualTo(rawText);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(rawText);
        await Assert.That(child.Inlines.Count).IsEqualTo(1);
        await Assert.That(run.Parent).IsSameReferenceAs(control);
        await Assert.That(mnemonic).IsNotNull();
        await Assert.That(mnemonic!.Parent).IsSameReferenceAs(run);
        await Assert.That(mnemonic.Text).IsEqualTo(control.AccessKey.ToString());
        await Assert.That(new TextRange(mnemonic.ContentStart, mnemonic.ContentEnd).Text).IsEqualTo($"_{control.AccessKey}");
    }

    /// <summary>Checks that a private mnemonic retains a complete Unicode text element.</summary>
    /// <param name="key">The complete key text element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("😀")]
    [Arguments("A\u0301")]
    public async Task MnemonicPointersRetainUnicodeTextElement(string key)
    {
        var control = new AccessText { Text = $"_{key}" };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)!;
        await Assert.That(hidden.Text).IsEqualTo(key);
        await Assert.That(hidden.ContentStart.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(key);
        await Assert.That(new TextRange(hidden.ContentStart, hidden.ContentEnd).Text).IsEqualTo($"_{key}");
        await Assert.That(new TextRange(hidden.ContentStart, hidden.ContentStart.GetPositionAtOffset(1)!).Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(hidden.ContentStart.GetPositionAtOffset(1)!, hidden.ContentEnd).Text).IsEqualTo(string.Empty);
    }

    /// <summary>Checks the native private-scope edit projections and live pointer movement.</summary>
    /// <param name="edit">The public editing operation.</param>
    /// <param name="raw">The retained outer Run.Text value.</param>
    /// <param name="rangeText">The resulting physical range projection.</param>
    /// <param name="key">The first mnemonic character, or zero.</param>
    /// <param name="offset">The surviving private content pointer offset.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(HiddenRunRole, "_Z", "_Z", 'Z', 2)]
    [Arguments("prefix", "Q_A", "Q_A", 'A', 3)]
    [Arguments("range", "Z_", "Z", '\0', 3)]
    [Arguments(OuterRunRole, "_B", "_B", 'A', 1)]
    public async Task MnemonicEditsRetainNativePhysicalAndCachedText(string edit, string raw, string rangeText, char key, int offset)
    {
        var control = new AccessText { Text = "_A" };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)!;
        var pointer = hidden.ContentStart;
        Dictionary<string, Action> edits = new(StringComparer.Ordinal)
        {
            [HiddenRunRole] = () => hidden.Text = "Z",
            ["prefix"] = () => outer.ContentStart.InsertTextInRun("Q"),
            ["range"] = () => new TextRange(hidden.ContentStart, hidden.ContentEnd).Text = "Z",
            [OuterRunRole] = () => outer.Text = "_B",
        };
        edits[edit]();

        await Assert.That(control.Text).IsEqualTo("_A");
        await Assert.That(outer.Text).IsEqualTo(raw);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(rangeText);
        await Assert.That(control.AccessKey).IsEqualTo(key);
        await Assert.That(child.ContentStart.GetOffsetToPosition(pointer)).IsEqualTo(offset);
        await Assert.That(hidden.Parent).IsSameReferenceAs(edit == OuterRunRole ? null : outer);
    }

    /// <summary>Checks that detached mnemonic graphs survive replacing the AccessText source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextReplacementRetainsOldGraphAndMovesExistingPointerToContainerStart()
    {
        const string InitialText = "_A";
        const string ReplacementText = "_B";
        var control = new AccessText { Text = InitialText };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)!;
        var live = hidden.ContentStart;
        control.Text = ReplacementText;
        await Assert.That(control.AccessKey).IsEqualTo('B');
        await Assert.That(child.Inlines.FirstInline).IsNotSameReferenceAs(outer);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(ReplacementText);
        await Assert.That(outer.Parent).IsNull();
        await Assert.That(outer.Text).IsEqualTo(InitialText);
        await Assert.That(hidden.Text).IsEqualTo("A");
        await Assert.That(hidden.Parent).IsSameReferenceAs(outer);
        await Assert.That(outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(hidden);
        await Assert.That(new TextRange(outer.ContentStart, outer.ContentEnd).Text).IsEqualTo(InitialText);
        await Assert.That(new TextRange(hidden.ContentStart, hidden.ContentEnd).Text).IsEqualTo(InitialText);
        await Assert.That(child.ContentStart.GetOffsetToPosition(live)).IsEqualTo(0);
        await Assert.That(live.Parent).IsSameReferenceAs(control);
        await Assert.That(live.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.ElementStart);
        await Assert.That(live.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.None);
    }

    /// <summary>Checks that replacing outer text removes its private scope independently of prior pointer reads.</summary>
    /// <param name="readPointer">Whether a pointer observes the original private scope first.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OuterTextReplacementDoesNotDependOnPriorPointerObservation(bool readPointer)
    {
        const string Replacement = "_B";
        var control = new AccessText { Text = "_A" };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        if (readPointer)
        {
            _ = outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward);
        }

        outer.Text = Replacement;
        await Assert.That(outer.Text).IsEqualTo(Replacement);
        await Assert.That(control.AccessKey).IsEqualTo('A');
        await Assert.That(outer.ContentStart.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.Text);
        await Assert.That(outer.ContentStart.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(Replacement);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(Replacement);
    }

    /// <summary>Classifies objects using identity rather than only their shared Run type.</summary>
    /// <param name="value">The pointer parent or adjacent object.</param>
    /// <param name="owner">The logical AccessText owner.</param>
    /// <param name="outer">The single publicly enumerated Run.</param>
    /// <returns>An identity role.</returns>
    private static string Role(object? value, AccessText owner, Run outer) => value switch
    {
        null => "-",
        _ when ReferenceEquals(value, owner) => "owner",
        _ when ReferenceEquals(value, outer) => OuterRunRole,
        Run => HiddenRunRole,
        _ => value.GetType().Name,
    };
}
