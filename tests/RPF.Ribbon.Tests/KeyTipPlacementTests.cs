// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the key tip that shows at an element: where it is placed, what it says and how it looks.</summary>
[NotInParallel]
public sealed class KeyTipPlacementTests
{
    /// <summary>The stage of the service outside key tip mode.</summary>
    private const string None = "None";

    /// <summary>The stage of the service while key tips are showing.</summary>
    private const string Enabled = "Enabled";

    /// <summary>The key tip of the tests.</summary>
    private const string KeyTip = "k";

    /// <summary>The key tip of the tests as it shows.</summary>
    private const string KeyTipShown = "K";

    /// <summary>Half of an extent.</summary>
    private const double Half = 0.5;

    /// <summary>The horizontal offset a handler asks for.</summary>
    private const double HorizontalOffset = 5;

    /// <summary>The vertical offset a handler asks for.</summary>
    private const double VerticalOffset = -2;

    /// <summary>The smallest width of a key tip.</summary>
    private const double SmallestWidth = 20;

    /// <summary>Verifies a key tip shows the key tip of its element in capitals, centered on the element, in a key tip control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AKeyTipIsCenteredOnItsElement()
    {
        var (shown, size, offset) = await KeyTipScene.Run(static () =>
        {
            var target = KeyTipScene.CreateTarget(KeyTip);
            using var scene = new KeyTipScene(target);
            scene.TapAlt();
            var keyTip = scene.FindKeyTip(target)!;
            KeyTipScene.Pump();
            var state = (keyTip.Text, keyTip.IsEnabled, keyTip.IsLoaded, keyTip.Style is null, keyTip.MinWidth);
            return (state, keyTip.RenderSize, keyTip.RenderTransform.Transform(default));
        });

        await Assert.That(shown).IsEqualTo((KeyTipShown, true, true, true, SmallestWidth));
        await Assert.That(size.Width).IsGreaterThanOrEqualTo(SmallestWidth);
        await Assert.That(size.Height).IsGreaterThan(0);
        await Assert.That(offset).IsEqualTo(new((KeyTipScene.TargetWidth - size.Width) * Half, (KeyTipScene.TargetHeight - size.Height) * Half));
    }

    /// <summary>Verifies a handler of the activating event places the key tip: at a corner of the element, moved by offsets.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AHandlerPlacesTheKeyTip()
    {
        var (sourceIsTheElement, height, offset) = await KeyTipScene.Run(static () =>
        {
            var target = KeyTipScene.CreateTarget(KeyTip);
            object? source = null;
            KeyTipService.AddActivatingKeyTipHandler(target, (_, e) =>
            {
                source = e.OriginalSource;
                e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetRight;
                e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipBottomAtTargetBottom;
                e.KeyTipHorizontalOffset = HorizontalOffset;
                e.KeyTipVerticalOffset = VerticalOffset;
            });
            using var scene = new KeyTipScene(target);
            scene.TapAlt();
            var keyTip = scene.FindKeyTip(target)!;
            return (ReferenceEquals(source, target), keyTip.RenderSize.Height, keyTip.RenderTransform.Transform(default));
        });

        await Assert.That(sourceIsTheElement).IsTrue();
        await Assert.That(height).IsGreaterThan(0);
        await Assert.That(offset).IsEqualTo(new(KeyTipScene.TargetWidth + HorizontalOffset, KeyTipScene.TargetHeight - height + VerticalOffset));
    }

    /// <summary>Verifies a handler can place the key tip at another element, where its adorner is then added.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AHandlerPlacesTheKeyTipAtAnotherElement()
    {
        var (isAtTarget, atOther) = await KeyTipScene.Run(static () =>
        {
            var target = KeyTipScene.CreateTarget(KeyTip);
            var other = KeyTipScene.CreateTarget(null);
            KeyTipService.AddActivatingKeyTipHandler(target, (_, e) => e.PlacementTarget = other);
            using var scene = new KeyTipScene(target, other);
            scene.TapAlt();
            return (scene.FindKeyTip(target) is not null, scene.FindKeyTip(other)?.Text);
        });

        await Assert.That(isAtTarget).IsFalse();
        await Assert.That(atOther).IsEqualTo(KeyTipShown);
    }

    /// <summary>Verifies a hidden key tip is not shown but can be typed, and that a collapsed key tip is neither shown nor typed.</summary>
    /// <param name="visibility">The visibility a handler of the activating event asks for.</param>
    /// <param name="stateAfterTyping">The stage of the service after the key tip was typed.</param>
    /// <param name="accessedAfterTyping">How often the element was accessed.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(Visibility.Hidden, None, 1)]
    [Arguments(Visibility.Collapsed, Enabled, 0)]
    public async Task AHandlerHidesTheKeyTip(Visibility visibility, string stateAfterTyping, int accessedAfterTyping)
    {
        var (shown, after) = await KeyTipScene.Run(() =>
        {
            var target = KeyTipScene.CreateTarget(KeyTip);
            var accessed = 0;
            KeyTipService.AddActivatingKeyTipHandler(target, (_, e) => e.KeyTipVisibility = visibility);
            KeyTipService.AddKeyTipAccessedHandler(target, (_, _) => accessed++);
            using var scene = new KeyTipScene(target, KeyTipScene.CreateTarget("z"));
            scene.TapAlt();
            var keyTips = scene.ShownKeyTips;
            _ = scene.Type(KeyTip);
            return (keyTips, (KeyTipScene.State, accessed));
        });

        await Assert.That(shown).IsEqualTo("Z");
        await Assert.That(after).IsEqualTo((stateAfterTyping, accessedAfterTyping));
    }

    /// <summary>Verifies a key tip that would lie partly outside the adorner layer is moved inside it once the key tips are laid out.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AKeyTipIsMovedInsideTheAdornerLayer()
    {
        var (placed, width, moved) = await KeyTipScene.Run(static () =>
        {
            var target = KeyTipScene.CreateTarget(KeyTip);
            KeyTipService.AddActivatingKeyTipHandler(target, static (_, e) => e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetLeft);
            using var scene = new KeyTipScene(target);
            scene.TapAlt();
            var keyTip = scene.FindKeyTip(target)!;
            var before = keyTip.RenderTransform.Transform(default).X;
            KeyTipScene.Pump();
            return (before, keyTip.RenderSize.Width, keyTip.RenderTransform.Transform(default).X);
        });

        await Assert.That(placed).IsEqualTo(-width * Half);
        await Assert.That(moved).IsEqualTo(0);
    }

    /// <summary>Verifies the key tip control takes the style its element names, and the default look without one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheKeyTipTakesTheStyleOfItsElement()
    {
        var (styledHasTheStyle, styledIsRed, plainHasNoStyle, plainColor) = await KeyTipScene.Run(static () =>
        {
            var styled = KeyTipScene.CreateTarget(KeyTip);
            var plain = KeyTipScene.CreateTarget("p");
            var style = new Style(typeof(KeyTipControl));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
            KeyTipService.SetKeyTipStyle(styled, style);
            using var scene = new KeyTipScene(styled, plain);
            scene.TapAlt();
            var styledKeyTip = scene.FindKeyTip(styled)!;
            var plainKeyTip = scene.FindKeyTip(plain)!;
            return (
                ReferenceEquals(styledKeyTip.Style, style),
                ReferenceEquals(styledKeyTip.Background, Brushes.Red),
                plainKeyTip.Style is null,
                (plainKeyTip.Background as SolidColorBrush)?.Color);
        });

        await Assert.That(styledHasTheStyle).IsTrue();
        await Assert.That(styledIsRed).IsTrue();
        await Assert.That(plainHasNoStyle).IsTrue();
        await Assert.That(plainColor).IsEqualTo(Color.FromRgb(0xDF, 0xE9, 0xF5));
    }

    /// <summary>Verifies a key tip is put in capitals, and matched, by the rules of the language of its element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AKeyTipFollowsTheLanguageOfItsElement()
    {
        const string Turkish = "tr-TR";
        const string DotlessCapital = "I";
        var (text, afterDotless, afterDotted) = await KeyTipScene.Run(static () =>
        {
            var target = KeyTipScene.CreateTarget("i");
            target.Language = XmlLanguage.GetLanguage(Turkish);
            using var scene = new KeyTipScene(target);
            var accessed = 0;
            KeyTipService.AddKeyTipAccessedHandler(target, (_, _) => accessed++);
            scene.TapAlt();
            var shown = scene.FindKeyTip(target)!.Text;
            _ = scene.Type(DotlessCapital);
            var dotless = accessed;
            _ = scene.Type(shown);
            return (shown, dotless, accessed);
        });

        var expected = "i".ToUpper(CultureInfo.GetCultureInfo(Turkish));
        await Assert.That(text).IsEqualTo(expected);
        await Assert.That(afterDotless).IsEqualTo(expected == DotlessCapital ? 1 : 0);
        await Assert.That(afterDotted).IsEqualTo(1);
    }
}
