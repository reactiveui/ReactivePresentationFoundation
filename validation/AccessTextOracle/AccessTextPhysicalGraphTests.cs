// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AccessTextOracle;

/// <summary>Checks native access-key scope routing and the physical text-container graph.</summary>
[STAThreadExecutor]
public sealed class AccessTextPhysicalGraphTests
{
    /// <summary>Checks that registrations require matching routed scope and a usable target.</summary>
    /// <param name="accessText">Whether registration comes from AccessText rather than an explicit Border registration.</param>
    /// <param name="targetMode">Whether the event supplies no target, self, another target, or an unusable registered element.</param>
    /// <param name="expected">Whether a matching scope query succeeds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, "none", false)]
    [Arguments(false, "self", true)]
    [Arguments(false, "other", true)]
    [Arguments(false, "disabled", false)]
    [Arguments(false, "hidden", false)]
    [Arguments(true, "none", false)]
    [Arguments(true, "self", true)]
    [Arguments(true, "other", true)]
    [Arguments(true, "disabled", false)]
    [Arguments(true, "hidden", false)]
    public async Task RegistrationUsesRoutedScopeAndTarget(bool accessText, string targetMode, bool expected)
    {
        UIElement element = accessText ? new AccessText { Text = "_A" } : new Border();
        var scope = new object();
        var other = new Border();
        if (!accessText)
        {
            AccessKeyManager.Register("A", element);
        }

        AccessKeyPressedEventHandler handler = (_, args) =>
        {
            args.Scope = scope;
            if (targetMode == "none")
            {
                return;
            }

            args.Target = targetMode == "other" ? other : element;
        };
        try
        {
            await Assert.That(AccessKeyManager.IsKeyRegistered(element, "A")).IsFalse();
            element.IsEnabled = targetMode != "disabled";
            element.Visibility = targetMode == "hidden" ? Visibility.Hidden : Visibility.Visible;
            AccessKeyManager.AddAccessKeyPressedHandler(element, handler);
            await Assert.That(AccessKeyManager.IsKeyRegistered(scope, "A")).IsEqualTo(expected);
            await Assert.That(AccessKeyManager.IsKeyRegistered(element, "A")).IsFalse();
        }
        finally
        {
            AccessKeyManager.RemoveAccessKeyPressedHandler(element, handler);
            AccessKeyManager.Unregister("A", element);
        }
    }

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

    /// <summary>Checks distinct mutation paths and live pointer movement in the private mnemonic run.</summary>
    /// <param name="mode">The editing API to invoke.</param>
    /// <param name="expectedOuter">The outer Run.Text projection.</param>
    /// <param name="expectedRange">The full container TextRange projection.</param>
    /// <param name="expectedKey">The resulting registered mnemonic code unit.</param>
    /// <param name="expectedOffset">The offset of the previously captured nested content pointer.</param>
    /// <param name="detached">Whether the original nested Run is detached.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("hiddenText", "_Z", "_Z", 'Z', 2, false)]
    [Arguments("insertQ", "Q_A", "Q_A", 'A', 3, false)]
    [Arguments("hiddenRange", "Z_", "Z", '\0', 3, false)]
    [Arguments("outerText", "_B", "_B", 'A', 1, true)]
    public async Task EditingApisHaveDistinctMnemonicAndPointerEffects(string mode, string expectedOuter, string expectedRange, char expectedKey, int expectedOffset, bool detached)
    {
        var control = new AccessText { Text = "_A" };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var inner = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward);
        var live = inner.ContentStart;
        if (mode == "hiddenText")
        {
            inner.Text = "Z";
        }
        else if (mode == "insertQ")
        {
            outer.ContentStart.InsertTextInRun("Q");
        }
        else if (mode == "hiddenRange")
        {
            new TextRange(inner.ContentStart, inner.ContentEnd).Text = "Z";
        }
        else if (mode == "outerText")
        {
            outer.Text = "_B";
        }

        await Assert.That(outer.Text).IsEqualTo(expectedOuter);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(expectedRange);
        await Assert.That(control.AccessKey).IsEqualTo(expectedKey);
        await Assert.That(control.Text).IsEqualTo("_A");
        await Assert.That(child.ContentStart.GetOffsetToPosition(live)).IsEqualTo(expectedOffset);
        await Assert.That(inner.Parent is null).IsEqualTo(detached);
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

    /// <summary>Checks retained detached runs and relocation of an existing live pointer after Text replacement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextReplacementRetainsOldGraphAndMovesExistingPointerToContainerStart()
    {
        const int InitialLiveOffset = 2;
        var control = new AccessText { Text = "_A" };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var inner = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward);
        var live = inner.ContentStart;
        await Assert.That(control.AccessKey).IsEqualTo('A');
        await Assert.That(outer.Parent).IsSameReferenceAs(control);
        await Assert.That(inner.Parent).IsSameReferenceAs(outer);
        await Assert.That(live.Parent).IsSameReferenceAs(inner);
        await Assert.That(child.ContentStart.GetOffsetToPosition(live)).IsEqualTo(InitialLiveOffset);
        await Assert.That(live.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.Text);
        await Assert.That(live.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.ElementStart);
        await Assert.That(live.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("A");
        control.Text = "_B";
        await Assert.That(control.Text).IsEqualTo("_B");
        await Assert.That(control.AccessKey).IsEqualTo('B');
        await Assert.That(child.Inlines.FirstInline).IsNotSameReferenceAs(outer);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo("_B");
        await Assert.That(outer.Parent).IsNull();
        await Assert.That(outer.Text).IsEqualTo("_A");
        await Assert.That(inner.Text).IsEqualTo("A");
        await Assert.That(inner.Parent).IsSameReferenceAs(outer);
        await Assert.That(outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(inner);
        await Assert.That(new TextRange(outer.ContentStart, outer.ContentEnd).Text).IsEqualTo("_A");
        await Assert.That(new TextRange(inner.ContentStart, inner.ContentEnd).Text).IsEqualTo("_A");
        await Assert.That(child.ContentStart.GetOffsetToPosition(live)).IsEqualTo(0);
        await Assert.That(live.Parent).IsSameReferenceAs(control);
        await Assert.That(live.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.ElementStart);
        await Assert.That(live.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.None);
        await Assert.That(live.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(string.Empty);
        await Assert.That(live.GetTextInRun(LogicalDirection.Backward)).IsEqualTo(string.Empty);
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
        _ when ReferenceEquals(value, outer) => "outer",
        Run => "hidden",
        _ => value.GetType().Name,
    };
}
