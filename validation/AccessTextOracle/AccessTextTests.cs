// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AccessTextOracle;

/// <summary>Checks AccessText against the genuine Microsoft Windows Desktop 10.0.13 runtime.</summary>
[STAThreadExecutor]
public sealed class AccessTextTests
{
    /// <summary>Defines the expected oracle value.</summary>
    private const int DeclaredPropertyCount = 16;

    /// <summary>Defines the expected oracle value.</summary>
    private const int AppendedRunCount = 2;

    /// <summary>Defines the expected oracle value.</summary>
    private const int InvalidChild = 42;

    /// <summary>Defines the expected oracle value.</summary>
    private const double DefaultFontSize = 12D;

    /// <summary>Defines the expected oracle value.</summary>
    private const double LayoutExtent = 1000;

    /// <summary>Defines the expected oracle value.</summary>
    private const TextWrapping InvalidWrapping = (TextWrapping)12_345;

    /// <summary>Checks that the oracle executes against the intended Microsoft runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RuntimeIsGenuinePinnedWpf()
    {
        await Assert.That(typeof(AccessText).Assembly.Location).Contains("Microsoft.WindowsDesktop.App");
        await Assert.That(typeof(AccessText).Assembly.Location).Contains("10.0.13");
        await Assert.That(Environment.Version.ToString()).IsEqualTo("10.0.13");
        await Assert.That(Thread.CurrentThread.GetApartmentState()).IsEqualTo(ApartmentState.STA);
        await Assert.That(typeof(AccessText).BaseType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(typeof(AccessText).GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        await Assert.That(typeof(AccessText).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(DeclaredPropertyCount);
    }

    /// <summary>Checks the raw inline representation and first unescaped mnemonic.</summary>
    /// <param name="text">The assigned text.</param>
    /// <param name="key">The first mnemonic UTF-16 code unit.</param>
    /// <param name="inlineText">The text retained by the inline collection.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", 0, "")]
    [Arguments("_A", 65, "_A")]
    [Arguments("__A", 0, "_A")]
    [Arguments("___A", 65, "__A")]
    [Arguments("A_B_C", 66, "A_B_C")]
    [Arguments("A_", 0, "A_")]
    [Arguments("A__B", 0, "A_B")]
    [Arguments("____", 0, "__")]
    [Arguments("_😀", 55_357, "_😀")]
    [Arguments("_A__B_C", 65, "_A_B_C")]
    public async Task TextParsesMnemonicAndEscapes(string text, int key, string inlineText)
    {
        var control = new AccessText { Text = text };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(control)).IsEqualTo(1);
        await Assert.That(control.Text).IsEqualTo(text);
        await Assert.That((int)control.AccessKey).IsEqualTo(key);
        await Assert.That(child.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(inlineText);
        var logical = GetLogicalChildren(control);
        await Assert.That(logical.Length).IsEqualTo(text.Length == 0 ? 0 : 1);
        if (logical.Length != 0)
        {
            await Assert.That(logical[0]).IsSameReferenceAs(child.Inlines.FirstInline);
            await Assert.That(LogicalTreeHelper.GetParent((DependencyObject)logical[0])).IsSameReferenceAs(control);
        }

        control.Measure(new(LayoutExtent, LayoutExtent));
        control.Arrange(new(control.DesiredSize));
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(inlineText);
    }

    /// <summary>Checks null retention and synchronous replacement of existing inline content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextNullAndReplacementUpdateImmediately()
    {
        var control = new AccessText { Text = "_One" };
        control.Text = "_Two";
        await Assert.That(control.AccessKey).IsEqualTo('T');
        control.Text = null;
        await Assert.That(control.Text).IsNull();
        await Assert.That(control.AccessKey).IsEqualTo('\0');
        await Assert.That(GetLogicalChildren(control).Length).IsEqualTo(1);
        await Assert.That(((Run)GetLogicalChildren(control)[0]).Text).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that markup appends inline content independently of the Text property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarkupAddTextAndRunPreserveLogicalOwnership()
    {
        var control = new AccessText();
        var markup = (IAddChild)control;
        markup.AddText("_One");
        markup.AddText("Two");
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(control.Text).IsEqualTo(string.Empty);
        await Assert.That(control.AccessKey).IsEqualTo('O');
        await Assert.That(child.Inlines.Count).IsEqualTo(AppendedRunCount);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo("_OneTwo");
        var other = new AccessText();
        var run = new Run("_R");
        ((IAddChild)other).AddChild(run);
        await Assert.That(run.Parent).IsSameReferenceAs(other);
        await Assert.That(other.AccessKey).IsEqualTo('R');
        await Assert.That(other.Text).IsEqualTo(string.Empty);
        await Assert.That(() => markup.AddChild(InvalidChild)).Throws<ArgumentException>();
        await Assert.That(() => markup.AddChild(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => markup.AddText(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks per-property metadata defaults, inheritance and invalidation flags.</summary>
    /// <param name="name">The declared dependency property field.</param>
    /// <param name="measure">Whether changes affect measurement.</param>
    /// <param name="render">Whether changes affect rendering.</param>
    /// <param name="inherits">Whether the property inherits.</param>
    /// <param name="callback">Whether property changes invoke a callback.</param>
    /// <param name="coerce">Whether a coercion callback is present.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Text", true, true, false, true, false)]
    [Arguments("FontFamily", true, true, true, false, true)]
    [Arguments("FontStyle", true, true, true, false, true)]
    [Arguments("FontWeight", true, true, true, false, true)]
    [Arguments("FontStretch", true, true, true, false, false)]
    [Arguments("FontSize", true, true, true, false, true)]
    [Arguments("Foreground", false, true, true, false, false)]
    [Arguments("Background", false, true, false, true, false)]
    [Arguments("TextDecorations", false, true, false, true, false)]
    [Arguments("TextEffects", false, true, false, true, false)]
    [Arguments("LineHeight", true, true, true, false, false)]
    [Arguments("LineStackingStrategy", true, true, true, false, false)]
    [Arguments("TextAlignment", true, true, true, false, false)]
    [Arguments("TextTrimming", true, true, false, true, false)]
    [Arguments("TextWrapping", true, true, false, true, false)]
    [Arguments("BaselineOffset", false, false, false, true, false)]
    public async Task DependencyPropertiesMetadata(string name, bool measure, bool render, bool inherits, bool callback, bool coerce)
    {
        var property = (DependencyProperty)typeof(AccessText).GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(AccessText));
        await Assert.That(metadata.AffectsMeasure).IsEqualTo(measure);
        await Assert.That(metadata.AffectsRender).IsEqualTo(render);
        await Assert.That(metadata.Inherits).IsEqualTo(inherits);
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.PropertyChangedCallback is not null).IsEqualTo(callback);
        await Assert.That(metadata.CoerceValueCallback is not null).IsEqualTo(coerce);
        var control = new AccessText();
        if (name is "TextDecorations" or "TextEffects")
        {
            await Assert.That(control.GetValue(property)).IsNotSameReferenceAs(metadata.DefaultValue);
            await Assert.That(((Freezable)metadata.DefaultValue).IsFrozen).IsTrue();
        }
        else
        {
            await Assert.That(control.GetValue(property)).IsEqualTo(metadata.DefaultValue);
        }
    }

    /// <summary>Checks the public defaults and forwarding of explicit formatting values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormattingDefaultsAndForwarding()
    {
        var control = new AccessText();
        await Assert.That(control.FontFamily.Source).IsEqualTo("Segoe UI");
        await Assert.That(control.FontSize).IsEqualTo(DefaultFontSize);
        await Assert.That(control.FontStyle).IsEqualTo(FontStyles.Normal);
        await Assert.That(control.FontWeight).IsEqualTo(FontWeights.Normal);
        await Assert.That(control.FontStretch).IsEqualTo(FontStretches.Normal);
        await Assert.That(control.Foreground).IsSameReferenceAs(Brushes.Black);
        await Assert.That(control.Background).IsNull();
        await Assert.That(control.TextDecorations.Count).IsEqualTo(0);
        await Assert.That(control.TextEffects.Count).IsEqualTo(0);
        await Assert.That(double.IsNaN(control.LineHeight)).IsTrue();
        await Assert.That(control.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
        await Assert.That(control.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(control.TextTrimming).IsEqualTo(TextTrimming.None);
        await Assert.That(control.TextWrapping).IsEqualTo(TextWrapping.NoWrap);
        control.Background = Brushes.Red;
        control.TextWrapping = TextWrapping.Wrap;
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(child.TextWrapping).IsEqualTo(TextWrapping.Wrap);
        await Assert.That(() => control.FontSize = 0).Throws<ArgumentException>();
        await Assert.That(() => control.LineHeight = 0).Throws<ArgumentException>();
        await Assert.That(() => control.TextWrapping = InvalidWrapping).Throws<ArgumentException>();
    }

    /// <summary>Checks the access-key routing query when the control has no presentation source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AccessKeyUnhostedRegistrationRaisesQuery()
    {
        var control = new AccessText { Text = "_R" };
        AccessKeyPressedEventArgs? observed = null;
        AccessKeyManager.AddAccessKeyPressedHandler(control, (_, args) => observed = args);
        var registered = AccessKeyManager.IsKeyRegistered(control, "R");
        await Assert.That(registered).IsFalse();
        await Assert.That(observed).IsNotNull();
        await Assert.That(observed!.Key).IsEqualTo("R");
        await Assert.That(observed.Target).IsNull();
        await Assert.That(observed.Scope).IsNull();
        await Assert.That(observed.Handled).IsFalse();
    }

    /// <summary>Checks that moved inline objects have the observed asymmetric mnemonic updates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarkupMovedRunUpdatesOnlyReceivingOwnerOnSubsequentEdit()
    {
        var first = new AccessText();
        var second = new AccessText();
        var run = new Run("_R");
        ((IAddChild)first).AddChild(run);
        ((IAddChild)second).AddChild(run);
        await Assert.That(run.Parent).IsSameReferenceAs(second);
        await Assert.That(first.AccessKey).IsEqualTo('R');
        await Assert.That(second.AccessKey).IsEqualTo('\0');
        run.Text = "_Z";
        await Assert.That(second.AccessKey).IsEqualTo('Z');
        await Assert.That(first.AccessKey).IsEqualTo('R');
    }

    /// <summary>Checks dispatcher ownership from another worker thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DispatcherRejectsCrossThreadValueAccess()
    {
        var control = new AccessText();
        var accessible = await Task.Run(control.CheckAccess);
        await Assert.That(accessible).IsFalse();
        await Assert.That(async () => await Task.Run(() => control.Text)).Throws<InvalidOperationException>();
    }

    /// <summary>Copies the logical children without imposing a generic enumerable contract.</summary>
    /// <param name="control">The logical parent.</param>
    /// <returns>The logical children.</returns>
    private static object[] GetLogicalChildren(AccessText control)
    {
        List<object> result = [];
        foreach (var child in LogicalTreeHelper.GetChildren(control))
        {
            result.Add(child);
        }

        return [.. result];
    }
}
