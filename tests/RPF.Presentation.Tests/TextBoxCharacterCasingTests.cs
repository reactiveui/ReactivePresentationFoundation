// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the CharacterCasing property and committed text editing contract.</summary>
public sealed class TextBoxCharacterCasingTests
{
    /// <summary>The WPF upper-case enum value.</summary>
    private const int UpperValue = 2;

    /// <summary>A value outside the defined casing range.</summary>
    private const int UndefinedValue = 3;

    /// <summary>The mixed-case programmatic text used by rejection and binding checks.</summary>
    private const string MixedText = "Mixed";

    /// <summary>Checks WPF enum identity, metadata and direct property validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyHasTypedDefaultAndRejectsUndefinedValues()
    {
        var box = new TextBox();
        var modes = (
            Normal: Enum.Parse<CharacterCasing>("Normal"),
            Lower: Enum.Parse<CharacterCasing>("Lower"),
            Upper: Enum.Parse<CharacterCasing>("Upper"));
        var property = TextBox.CharacterCasingProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(TextBox));
        var initial = box.CharacterCasing;
        box.SetValue(property, CharacterCasing.Lower);
        var lower = box.CharacterCasing;
        box.SetCurrentValue(property, CharacterCasing.Upper);
        var upper = box.CharacterCasing;
        box.ClearValue(property);
        var cleared = box.CharacterCasing;
        await Assert.That((int)modes.Normal).IsEqualTo(0);
        await Assert.That((int)modes.Lower).IsEqualTo(1);
        await Assert.That((int)modes.Upper).IsEqualTo(UpperValue);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(CharacterCasing));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(TextBox));
        await Assert.That(typeof(CharacterCasing).Assembly).IsEqualTo(typeof(TextBox).Assembly);
        await Assert.That(typeof(CharacterCasing).Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(metadata.DefaultValue).IsEqualTo(CharacterCasing.Normal);
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(initial).IsEqualTo(CharacterCasing.Normal);
        await Assert.That(lower).IsEqualTo(CharacterCasing.Lower);
        await Assert.That(upper).IsEqualTo(CharacterCasing.Upper);
        await Assert.That(cleared).IsEqualTo(CharacterCasing.Normal);
        await Assert.That(() => box.CharacterCasing = (CharacterCasing)(-1)).Throws<ArgumentException>();
        await Assert.That(() => box.SetValue(property, (CharacterCasing)UndefinedValue)).Throws<ArgumentException>();
        await Assert.That(() => box.SetCurrentValue(property, null)).Throws<ArgumentException>();
        await Assert.That(() => box.SetValue(property, 1)).Throws<ArgumentException>();
    }

    /// <summary>Checks replacement, caret, event text and change notifications for each casing mode.</summary>
    /// <param name="casing">The selected casing.</param>
    /// <param name="expected">The replacement result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CharacterCasing.Normal, "PreaBé😀Tail")]
    [Arguments(CharacterCasing.Lower, "Preabé😀Tail")]
    [Arguments(CharacterCasing.Upper, "PreABÉ😀Tail")]
    public async Task CommittedInputCasesOnlyReplacement(CharacterCasing casing, string expected)
    {
        var box = new TextBox { Text = "PreOLDTail", CharacterCasing = casing };
        box.Select("Pre".Length, "OLD".Length);
        var changes = 0;
        box.TextChanged += (_, _) => changes++;
        var input = Insert(box, "aBé😀");
        var text = box.Text;
        var caret = box.CaretIndex;
        var selection = box.SelectionLength;
        await Assert.That(text).IsEqualTo(expected);
        await Assert.That(caret).IsEqualTo("PreaBé😀".Length);
        await Assert.That(selection).IsEqualTo(0);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(input.Handled).IsTrue();
        await Assert.That(input.Text).IsEqualTo("aBé😀");
    }

    /// <summary>Checks Turkish casing uses the current culture and never recases existing text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CasingUsesCurrentCultureForNewInput()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        string upper;
        string lower;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            var box = new TextBox { CharacterCasing = CharacterCasing.Upper };
            _ = Insert(box, "iı");
            upper = box.Text;
            box.CharacterCasing = CharacterCasing.Lower;
            _ = Insert(box, "Iİ");
            lower = box.Text;
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }

        await Assert.That(upper).IsEqualTo("İI");
        await Assert.That(lower).IsEqualTo("İIıi");
    }

    /// <summary>Checks programmatic setters, selection edits, appends and mode changes preserve casing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgrammaticEditsPreserveCaseAndIgnoreUserLengthLimit()
    {
        var box = new TextBox { CharacterCasing = CharacterCasing.Upper, MaxLength = 1, Text = "MiXeD" };
        var initial = box.Text;
        box.SelectAll();
        box.SelectedText = "aBc";
        box.AppendText("dEf");
        var edited = box.Text;
        box.SetCurrentValue(TextBox.TextProperty, "gHi");
        box.CharacterCasing = CharacterCasing.Lower;
        var changedMode = box.Text;
        await Assert.That(initial).IsEqualTo("MiXeD");
        await Assert.That(edited).IsEqualTo("aBcdEf");
        await Assert.That(changedMode).IsEqualTo("gHi");
    }

    /// <summary>Checks casing retains filtering, replacement capacity and whole text elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CasedInputHonorsFilteringAndTextElementLengthLimits()
    {
        var box = new TextBox { Text = "xy", MaxLength = "xy".Length, CharacterCasing = CharacterCasing.Upper };
        box.Select(1, 1);
        _ = Insert(box, "é\r\n\t😀");
        var limited = box.Text;
        box.SelectAll();
        _ = Insert(box, "e\u0301😀");
        var combining = box.Text;
        box.MaxLength = 0;
        box.AcceptsReturn = true;
        box.AcceptsTab = true;
        _ = Insert(box, "\r\n\tz");
        var accepted = box.Text;
        await Assert.That(limited).IsEqualTo("xÉ");
        await Assert.That(combining).IsEqualTo("E\u0301");
        await Assert.That(accepted).IsEqualTo("E\u0301\r\n\tZ");
    }

    /// <summary>Checks read-only input does not change text or claim the event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyRejectsCasedInput()
    {
        var box = new TextBox { Text = MixedText, CharacterCasing = CharacterCasing.Lower, IsReadOnly = true };
        box.SelectAll();
        var input = Insert(box, "ABC");
        var text = box.Text;
        await Assert.That(text).IsEqualTo(MixedText);
        await Assert.That(input.Handled).IsFalse();
    }

    /// <summary>Checks cased user edits retain the existing Text binding and dependency-property casing binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CasedInputRetainsTextAndCasingBindings()
    {
        var source = new TextBox { Text = MixedText, CharacterCasing = CharacterCasing.Upper };
        var box = new TextBox();
        using var textBinding = box.SetBinding(TextBox.TextProperty, new Binding(nameof(TextBox.Text)) { Source = source, Mode = BindingMode.OneWay });
        using var casingBinding = box.SetBinding(TextBox.CharacterCasingProperty, new Binding(nameof(TextBox.CharacterCasing)) { Source = source });
        box.SelectAll();
        _ = Insert(box, "aBc");
        var edited = box.Text;
        source.Text = "Next";
        source.CharacterCasing = CharacterCasing.Lower;
        var rebound = box.Text;
        var casing = box.CharacterCasing;
        box.SelectAll();
        _ = Insert(box, "dEf");
        var lower = box.Text;
        await Assert.That(edited).IsEqualTo("ABC");
        await Assert.That(rebound).IsEqualTo("Next");
        await Assert.That(casing).IsEqualTo(CharacterCasing.Lower);
        await Assert.That(lower).IsEqualTo("def");
    }

    /// <summary>Checks the property uses its owner's dispatcher for reads and writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyRequiresOwnerThreadAccess()
    {
        var box = new TextBox();
        var errors = new List<Exception>();
        Action[] actions = [() => _ = box.CharacterCasing, () => box.CharacterCasing = CharacterCasing.Upper, () => box.SetValue(TextBox.CharacterCasingProperty, CharacterCasing.Lower)];
        var thread = new Thread(() =>
        {
            foreach (var action in actions)
            {
                try
                {
                    action();
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }
        });
        thread.Start();
        thread.Join();
        var casing = box.CharacterCasing;
        await Assert.That(errors.Count).IsEqualTo(actions.Length);
        await Assert.That(errors.TrueForAll(static error => error is InvalidOperationException)).IsTrue();
        await Assert.That(casing).IsEqualTo(CharacterCasing.Normal);
    }

    /// <summary>Dispatches committed text without changing the event payload.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The committed text.</param>
    /// <returns>The dispatched event.</returns>
    private static System.Windows.Input.TextCompositionEventArgs Insert(TextBox box, string text)
    {
        var input = new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent };
        box.RaiseEvent(input);
        return input;
    }
}
