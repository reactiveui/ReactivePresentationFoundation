// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that text controls carry the state of <see cref="InputMethod"/> and their content hints to the input method of the window.</summary>
[NotInParallel]
public sealed class InputMethodModeTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowSize = 300;

    /// <summary>The width of the text box.</summary>
    private const double BoxWidth = 150;

    /// <summary>The height of the text box.</summary>
    private const double BoxHeight = 30;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A focused text box reports its preferred state, conversion mode and sentence mode, and the hints of its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusReportsThePreferredModeAndTheContentHints()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Width = BoxWidth, Height = BoxHeight, AcceptsReturn = true };
            SpellCheck.SetIsEnabled(box, true);
            InputMethod.SetInputScope(box, ScopeOf(InputScopeNameValue.Url));
            InputMethod.SetPreferredImeState(box, InputMethodState.On);
            InputMethod.SetPreferredImeConversionMode(box, ImeConversionModeValues.Native | ImeConversionModeValues.FullShape);
            InputMethod.SetPreferredImeSentenceMode(box, ImeSentenceModeValues.Automatic);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            var mode = host.TextInputModes[^1];
            var calls = host.TextInputCalls.FindLast(static call => call.StartsWith("enabled", StringComparison.Ordinal));
            _ = Keyboard.Focus(null);
            window.Close();
            return (mode, calls);
        });

        await Assert.That(result.mode.State).IsEqualTo(InputMethodState.On);
        await Assert.That(result.mode.ConversionMode).IsEqualTo(ImeConversionModeValues.Native | ImeConversionModeValues.FullShape);
        await Assert.That(result.mode.SentenceMode).IsEqualTo(ImeSentenceModeValues.Automatic);
        await Assert.That(result.mode.Hints).IsEqualTo(TextInputHints.Multiline | TextInputHints.Spellcheck | TextInputHints.Latin);
        await Assert.That(result.calls).IsEqualTo("enabled:True:Url");
    }

    /// <summary>Changing a preferred value of the focused control reports the new mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAPreferredValueReportsTheNewMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Width = BoxWidth, Height = BoxHeight };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            InputMethod.SetPreferredImeConversionMode(box, ImeConversionModeValues.Katakana);
            var conversion = host.TextInputModes[^1].ConversionMode;
            InputMethod.SetPreferredImeSentenceMode(box, ImeSentenceModeValues.Conversation);
            var sentence = host.TextInputModes[^1].SentenceMode;
            _ = Keyboard.Focus(null);
            window.Close();
            return (conversion, sentence);
        });

        await Assert.That(result.conversion).IsEqualTo(ImeConversionModeValues.Katakana);
        await Assert.That(result.sentence).IsEqualTo(ImeSentenceModeValues.Conversation);
    }

    /// <summary>The state that the application sets on the current input method is carried while a control has no preference of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateOfTheCurrentInputMethodIsCarried()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Width = BoxWidth, Height = BoxHeight };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            try
            {
                InputMethod.Current.ImeConversionMode = ImeConversionModeValues.Roman;
                return host.TextInputModes[^1].ConversionMode;
            }
            finally
            {
                InputMethod.Current.ImeConversionMode = ImeConversionModeValues.DoNotCare;
                _ = Keyboard.Focus(null);
                window.Close();
            }
        });

        await Assert.That(result).IsEqualTo(ImeConversionModeValues.Roman);
    }

    /// <summary>A password scope hides the text and marks it as sensitive for the input method.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordScopeHidesAndMarksTheText()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Width = BoxWidth, Height = BoxHeight };
            InputMethod.SetInputScope(box, ScopeOf(InputScopeNameValue.Password));
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            var hints = host.TextInputModes[^1].Hints;
            _ = Keyboard.Focus(null);
            window.Close();
            return hints;
        });

        await Assert.That(result).IsEqualTo(TextInputHints.HiddenText | TextInputHints.SensitiveData);
    }

    /// <summary>A focused rich text box reports its mode and its multiline hint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxReportsItsMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new RichTextBox { Width = BoxWidth, Height = BoxHeight };
            InputMethod.SetPreferredImeConversionMode(box, ImeConversionModeValues.Roman);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            var mode = host.TextInputModes[^1];
            _ = Keyboard.Focus(null);
            window.Close();
            return mode;
        });

        await Assert.That(result.ConversionMode).IsEqualTo(ImeConversionModeValues.Roman);
        await Assert.That((result.Hints & TextInputHints.Multiline) != 0).IsTrue();
    }

    /// <summary>Creates an input scope with one name.</summary>
    /// <param name="value">The name.</param>
    /// <returns>The input scope.</returns>
    private static InputScope ScopeOf(InputScopeNameValue value)
    {
        var scope = new InputScope();
        _ = scope.Names.Add(new InputScopeName(value));
        return scope;
    }
}
