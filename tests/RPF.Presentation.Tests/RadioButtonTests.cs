// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies radio selection scopes and stable activation.</summary>
public sealed class RadioButtonTests
{
    /// <summary>A checked sibling is deselected before the new selection's event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnonymousGroupUsesImmediateParentAndUpdatesBeforeCheckedEvent()
    {
        var first = new RadioButton();
        var second = new RadioButton();
        var other = new RadioButton { IsChecked = true };
        var parent = new StackPanel();
        _ = parent.Children.Add(first);
        _ = parent.Children.Add(second);
        var anotherParent = new StackPanel();
        _ = anotherParent.Children.Add(other);
        first.IsChecked = true;
        bool? previousStateAtEvent = null;
        second.Checked += (_, _) => previousStateAtEvent = first.IsChecked;
        second.IsChecked = true;
        await Assert.That(previousStateAtEvent).IsFalse();
        await Assert.That(second.IsChecked).IsTrue();
        await Assert.That(other.IsChecked).IsTrue();
    }

    /// <summary>Named options group across parents within one window and isolate other windows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedGroupsShareWindowScopeAndIsolateSeparateWindows()
    {
        const string Group = "selection";
        var first = new RadioButton { GroupName = Group };
        var second = new RadioButton { GroupName = Group };
        var other = new RadioButton { GroupName = Group };
        var panel = new StackPanel();
        _ = panel.Children.Add(new Border { Child = first });
        _ = panel.Children.Add(new Border { Child = second });
        var window = new Window { Content = panel };
        var anotherWindow = new Window { Content = other };
        first.IsChecked = true;
        other.IsChecked = true;
        second.IsChecked = true;
        await Assert.That(first.IsChecked).IsFalse();
        await Assert.That(second.IsChecked).IsTrue();
        await Assert.That(other.IsChecked).IsTrue();
        await Assert.That(window.Content).IsSameReferenceAs(panel);
        await Assert.That(anotherWindow.Content).IsSameReferenceAs(other);
    }

    /// <summary>Repeated activation stays selected without an intermediate unchecked event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedRadioCannotDeselectItselfAndPreservesBinding()
    {
        var source = new CheckBox();
        var radio = new RadioButton { IsThreeState = true };
        _ = radio.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(ToggleButton.IsChecked)) { Source = source });
        var checkedEvents = 0;
        var uncheckedEvents = 0;
        radio.Checked += (_, _) => checkedEvents++;
        radio.Unchecked += (_, _) => uncheckedEvents++;
        radio.RaiseEvent(new(ButtonBase.ClickEvent));
        radio.RaiseEvent(new(ButtonBase.ClickEvent));
        var sourceAfterClicks = source.IsChecked;
        source.IsChecked = false;
        await Assert.That(sourceAfterClicks).IsTrue();
        await Assert.That(checkedEvents).IsEqualTo(1);
        await Assert.That(uncheckedEvents).IsEqualTo(1);
        await Assert.That(radio.IsChecked).IsFalse();
    }

    /// <summary>Preselected attachment and moving groups enforce the destination selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreselectedAttachmentAndGroupChangeReconcilePeers()
    {
        var first = new RadioButton { IsChecked = true, GroupName = "one" };
        var second = new RadioButton { IsChecked = true, GroupName = "two" };
        var parent = new StackPanel();
        _ = parent.Children.Add(first);
        _ = parent.Children.Add(second);
        second.GroupName = "one";
        var afterGroupChange = first.IsChecked;
        var third = new RadioButton { IsChecked = true, GroupName = "one" };
        _ = parent.Children.Add(third);
        await Assert.That(afterGroupChange).IsFalse();
        await Assert.That(second.IsChecked).IsFalse();
        await Assert.That(third.IsChecked).IsTrue();
    }
}
