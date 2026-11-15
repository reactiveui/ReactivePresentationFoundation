// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the fragment navigation of the provider of a window and the registry of the roots.</summary>
[NotInParallel]
public sealed class ProviderFragmentTests
{
    /// <summary>The automation identifier of the button.</summary>
    private const string ButtonId = "okButton";

    /// <summary>The divisor that finds the middle of a rectangle.</summary>
    private const double Half = 2;

    /// <summary>Verifies a shown window answers for its handle, and a closed window and an unknown handle do not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AnswersTheHostProviderOfAShownWindowOnly()
    {
        var (shown, closed, unknown) = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var shownRoot = AutomationInteropProvider.HostProviderFromHandle(scene.Handle);
            scene.Window.Close();
            return (shownRoot is IRawElementProviderFragmentRoot, AutomationInteropProvider.HostProviderFromHandle(scene.Handle), AutomationInteropProvider.HostProviderFromHandle(1));
        });

        await Assert.That(shown).IsTrue();
        await Assert.That(closed).IsNull();
        await Assert.That(unknown).IsNull();
    }

    /// <summary>Verifies a zero handle is refused as in WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RefusesAZeroHandle() =>
        await Assert.That(static () => AutomationInteropProvider.HostProviderFromHandle(IntPtr.Zero)).Throws<ArgumentNullException>();

    /// <summary>Verifies navigation reaches the children and returns to the parent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NavigatesDownAndBackUp()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var root = (IRawElementProviderFragmentRoot)AutomationInteropProvider.HostProviderFromHandle(scene.Handle)!;
            var button = ProviderSide.FindById(root, ButtonId)!;
            var parent = button.Navigate(NavigateDirection.Parent)!;
            var sibling = button.Navigate(NavigateDirection.NextSibling);
            return (
                (string)button.GetPropertyValue(ProviderSide.NameProperty),
                root.Navigate(NavigateDirection.Parent) is null,
                parent.Navigate(NavigateDirection.FirstChild)!.GetRuntimeId().SequenceEqual(button.GetRuntimeId()),
                sibling?.Navigate(NavigateDirection.PreviousSibling)?.GetRuntimeId().SequenceEqual(button.GetRuntimeId()),
                button.FragmentRoot.GetRuntimeId().SequenceEqual(root.GetRuntimeId()),
                parent.Navigate(NavigateDirection.LastChild)!.Navigate(NavigateDirection.NextSibling) is null);
        });

        await Assert.That(result).IsEqualTo(("OK", true, true, (bool?)true, true, true));
    }

    /// <summary>Verifies runtime identifiers are stable per element and differ between elements.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GivesStableUniqueRuntimeIds()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var root = (IRawElementProviderFragmentRoot)AutomationInteropProvider.HostProviderFromHandle(scene.Handle)!;
            var first = ProviderSide.FindById(root, ButtonId)!.GetRuntimeId();
            var again = ProviderSide.FindById(root, ButtonId)!.GetRuntimeId();
            var other = ProviderSide.FindById(root, "rememberBox")!.GetRuntimeId();
            return (first.SequenceEqual(again), first.SequenceEqual(other), first[0]);
        });

        await Assert.That(result).IsEqualTo((true, false, AutomationInteropProvider.AppendRuntimeId));
    }

    /// <summary>Verifies the root finds the element at a point from its bounding rectangle.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FindsTheElementAtAPoint()
    {
        var name = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var root = (IRawElementProviderFragmentRoot)AutomationInteropProvider.HostProviderFromHandle(scene.Handle)!;
            var box = ProviderSide.FindById(root, "rememberBox")!.BoundingRectangle;
            var hit = root.ElementProviderFromPoint(box.X + (box.Width / Half), box.Y + (box.Height / Half));
            return hit?.GetPropertyValue(ProviderSide.AutomationIdProperty);
        });

        await Assert.That(name).IsNotNull();
    }

    /// <summary>Verifies calls from another thread run on the thread of the window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MarshalsCallsFromOtherThreads()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var root = (IRawElementProviderFragmentRoot)AutomationInteropProvider.HostProviderFromHandle(scene.Handle)!;
            return ProviderSide.FromOtherThread(() =>
            {
                var button = ProviderSide.FindById(root, ButtonId)!;
                return ((string)button.GetPropertyValue(ProviderSide.NameProperty), button.BoundingRectangle.Width > 0, button.Navigate(NavigateDirection.Parent) is not null);
            });
        });

        await Assert.That(result).IsEqualTo(("OK", true, true));
    }
}
