// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the bridge from <see cref="InputMethod"/> to the native input method: the dialogs, the state read back, and the preference of a control.</summary>
[NotInParallel]
public sealed class InputMethodServicesTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowSize = 300;

    /// <summary>The width of the text box.</summary>
    private const double BoxWidth = 150;

    /// <summary>The height of the text box.</summary>
    private const double BoxHeight = 30;

    /// <summary>The text that the register word dialog starts with.</summary>
    private const string Word = "word";

    /// <summary>The number of values that the reported state changes.</summary>
    private const int ChangedValues = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service and removes the service of the calling thread.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Without a service the dialogs are not available and showing them does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutAServiceTheDialogsAreNotAvailable()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            InputMethodServices.Register(null);
            var method = InputMethod.Current;
            method.ShowConfigureUI();
            method.ShowRegisterWordUI(Word);
            return (method.CanShowConfigurationUI, method.CanShowRegisterWordUI);
        });

        await Assert.That(result.CanShowConfigurationUI).IsFalse();
        await Assert.That(result.CanShowRegisterWordUI).IsFalse();
    }

    /// <summary>A registered service answers the capabilities and receives the requests with their element and text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARegisteredServiceAnswersAndReceivesTheRequests()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var service = new FakeService { CanConfigure = true, CanRegister = false };
            InputMethodServices.Register(service);
            try
            {
                var method = InputMethod.Current;
                var element = new UIElement();
                method.ShowConfigureUI();
                method.ShowConfigureUI(element);
                method.ShowRegisterWordUI();
                method.ShowRegisterWordUI(Word);
                return (method.CanShowConfigurationUI, method.CanShowRegisterWordUI, string.Join('|', service.Calls));
            }
            finally
            {
                InputMethodServices.Register(null);
            }
        });

        await Assert.That(result.CanShowConfigurationUI).IsTrue();
        await Assert.That(result.CanShowRegisterWordUI).IsFalse();
        await Assert.That(result.Item3).IsEqualTo($"configure:|configure:element|register:|register:{Word}");
    }

    /// <summary>A state that the native input method reports sets the values of <see cref="InputMethod"/>, raises the event once per changed value, and leaves values that are not reported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportedStateSetsTheValuesAndRaisesTheEvent()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var method = InputMethod.Current;
            var raised = 0;
            InputMethodStateChangedEventHandler handler = (_, _) => raised++;
            var before = (method.ImeState, method.ImeConversionMode, method.ImeSentenceMode);
            method.ImeState = InputMethodState.Off;
            method.ImeConversionMode = ImeConversionModeValues.Alphanumeric;
            method.ImeSentenceMode = ImeSentenceModeValues.None;
            method.StateChanged += handler;
            try
            {
                InputMethodServices.ReportState(InputMethodState.On, ImeConversionModeValues.Native, ImeSentenceModeValues.DoNotCare);
                return (method.ImeState, method.ImeConversionMode, method.ImeSentenceMode, raised);
            }
            finally
            {
                method.StateChanged -= handler;
                method.ImeState = before.ImeState;
                method.ImeConversionMode = before.ImeConversionMode;
                method.ImeSentenceMode = before.ImeSentenceMode;
            }
        });

        await Assert.That(result.ImeState).IsEqualTo(InputMethodState.On);
        await Assert.That(result.ImeConversionMode).IsEqualTo(ImeConversionModeValues.Native);
        await Assert.That(result.ImeSentenceMode).IsEqualTo(ImeSentenceModeValues.None);
        await Assert.That(result.raised).IsEqualTo(ChangedValues);
    }

    /// <summary>A state that the native input method reports is not pushed back to the window as the preference of the focused control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportedStateIsNotSentBackToTheHost()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var box = new TextBox { Width = BoxWidth, Height = BoxHeight };
            InputMethod.SetPreferredImeState(box, InputMethodState.Off);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(box);
            var method = InputMethod.Current;
            var before = host.TextInputModes.Count;
            var previous = method.ImeState;
            try
            {
                InputMethodServices.ReportState(InputMethodState.On, ImeConversionModeValues.DoNotCare, ImeSentenceModeValues.DoNotCare);
                return (host.TextInputModes.Count - before, method.ImeState);
            }
            finally
            {
                method.ImeState = previous;
                _ = Keyboard.Focus(null);
                window.Close();
            }
        });

        await Assert.That(result.Item1).IsEqualTo(0);
        await Assert.That(result.ImeState).IsEqualTo(InputMethodState.On);
    }

    /// <summary>An input method that is disabled for the focused text box, or that the preference turns off, is disabled in the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledInputMethodIsDisabledInTheWindow()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var disabled = new TextBox { Width = BoxWidth, Height = BoxHeight };
            InputMethod.SetIsInputMethodEnabled(disabled, false);
            var off = new TextBox { Width = BoxWidth, Height = BoxHeight };
            InputMethod.SetPreferredImeState(off, InputMethodState.Off);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = new StackPanel { Children = { disabled, off } } };
            window.Show();
            var host = factory.Hosts[^1];
            _ = Keyboard.Focus(disabled);
            var first = host.TextInputCalls.FindLast(static call => call.StartsWith("enabled", StringComparison.Ordinal));
            _ = Keyboard.Focus(off);
            var second = host.TextInputCalls.FindLast(static call => call.StartsWith("enabled", StringComparison.Ordinal));
            _ = Keyboard.Focus(null);
            window.Close();
            return (first, second);
        });

        await Assert.That(result.first).StartsWith("enabled:False");
        await Assert.That(result.second).StartsWith("enabled:False");
    }

    /// <summary>Records the requests of the input method.</summary>
    private sealed class FakeService : IInputMethodService
    {
        /// <inheritdoc />
        public bool CanShowConfigurationUI => CanConfigure;

        /// <inheritdoc />
        public bool CanShowRegisterWordUI => CanRegister;

        /// <summary>Gets the requests in order.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets a value indicating whether the configuration dialog is available.</summary>
        internal bool CanConfigure { get; set; }

        /// <summary>Gets or sets a value indicating whether the register word dialog is available.</summary>
        internal bool CanRegister { get; set; }

        /// <inheritdoc />
        public void ShowConfigureUI(UIElement? element)
        {
            Calls.Add(element is null ? "configure:" : "configure:element");
        }

        /// <inheritdoc />
        public void ShowRegisterWordUI(UIElement? element, string registeredText)
        {
            Calls.Add($"register:{registeredText}");
        }
    }
}
