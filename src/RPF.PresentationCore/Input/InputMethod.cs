// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides input-method attached properties and state, which the native input method of the platform keeps up to date.</summary>
public class InputMethod : DispatcherObject
{
    /// <summary>Identifies the input scope attached property.</summary>
    public static readonly DependencyProperty InputScopeProperty = DependencyProperty.RegisterAttached(
        nameof(InputScope),
        typeof(InputScope),
        typeof(InputMethod),
        new(null));

    /// <summary>Identifies the attached property that enables the input method.</summary>
    public static readonly DependencyProperty IsInputMethodEnabledProperty = DependencyProperty.RegisterAttached(
        "IsInputMethodEnabled",
        typeof(bool),
        typeof(InputMethod),
        new(true));

    /// <summary>Identifies the attached property that suspends the input method.</summary>
    public static readonly DependencyProperty IsInputMethodSuspendedProperty = DependencyProperty.RegisterAttached(
        "IsInputMethodSuspended",
        typeof(bool),
        typeof(InputMethod),
        new(false));

    /// <summary>Identifies the attached property that holds the preferred IME state.</summary>
    public static readonly DependencyProperty PreferredImeStateProperty = DependencyProperty.RegisterAttached(
        "PreferredImeState",
        typeof(InputMethodState),
        typeof(InputMethod),
        new(InputMethodState.DoNotCare));

    /// <summary>Identifies the attached property that holds the preferred IME conversion mode.</summary>
    public static readonly DependencyProperty PreferredImeConversionModeProperty = DependencyProperty.RegisterAttached(
        "PreferredImeConversionMode",
        typeof(ImeConversionModeValues),
        typeof(InputMethod),
        new(ImeConversionModeValues.DoNotCare));

    /// <summary>Identifies the attached property that holds the preferred IME sentence mode.</summary>
    public static readonly DependencyProperty PreferredImeSentenceModeProperty = DependencyProperty.RegisterAttached(
        "PreferredImeSentenceMode",
        typeof(ImeSentenceModeValues),
        typeof(InputMethod),
        new(ImeSentenceModeValues.DoNotCare));

    /// <summary>Stores the input method of each UI thread.</summary>
    [ThreadStatic]
    private static InputMethod _current;

    /// <summary>Stores whether the state of the current thread is being set from what the user did in the native input method, which the focused control must not send back.</summary>
    [ThreadStatic]
    private static bool _isReportingNativeState;

    /// <summary>Initializes a new instance of the <see cref="InputMethod"/> class.</summary>
    internal InputMethod()
    {
    }

    /// <summary>Occurs when an input-method state changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "Matches the WPF public API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "Matches the WPF public API.")]
    public event InputMethodStateChangedEventHandler StateChanged;

    /// <summary>Gets the input method of the current thread.</summary>
    public static InputMethod Current => _current ??= new();

    /// <summary>Gets or sets the IME state.</summary>
    public InputMethodState ImeState
    {
        get;
        set => Update(ref field, value, InputMethodStateType.ImeState);
    } = InputMethodState.DoNotCare;

    /// <summary>Gets or sets the microphone state.</summary>
    public InputMethodState MicrophoneState
    {
        get;
        set => Update(ref field, value, InputMethodStateType.MicrophoneState);
    } = InputMethodState.DoNotCare;

    /// <summary>Gets or sets the handwriting state.</summary>
    public InputMethodState HandwritingState
    {
        get;
        set => Update(ref field, value, InputMethodStateType.HandwritingState);
    } = InputMethodState.DoNotCare;

    /// <summary>Gets or sets the speech mode.</summary>
    public SpeechMode SpeechMode
    {
        get;
        set => Update(ref field, value, InputMethodStateType.SpeechMode);
    } = SpeechMode.Indeterminate;

    /// <summary>Gets or sets the IME conversion mode.</summary>
    public ImeConversionModeValues ImeConversionMode
    {
        get;
        set => Update(ref field, value, InputMethodStateType.ImeConversionModeValues);
    } = ImeConversionModeValues.DoNotCare;

    /// <summary>Gets or sets the IME sentence mode.</summary>
    public ImeSentenceModeValues ImeSentenceMode
    {
        get;
        set => Update(ref field, value, InputMethodStateType.ImeSentenceModeValues);
    } = ImeSentenceModeValues.DoNotCare;

    /// <summary>Gets whether a configuration UI can be shown.</summary>
    public bool CanShowConfigurationUI => Service?.CanShowConfigurationUI ?? false;

    /// <summary>Gets whether a register-word UI can be shown.</summary>
    public bool CanShowRegisterWordUI => Service?.CanShowRegisterWordUI ?? false;

    /// <summary>Gets or sets a value indicating whether the state of the current thread is being set from what the user did in the native input method.</summary>
    internal static bool IsReportingNativeState
    {
        get => _isReportingNativeState;
        set => _isReportingNativeState = value;
    }

    /// <summary>Gets or sets the service of the native input method, or null when the platform has none.</summary>
    internal RPF.Presentation.IInputMethodService Service { get; set; }

    /// <summary>Gets the suggested input scope for a dependency object.</summary>
    /// <param name="target">The input scope owner.</param>
    /// <returns>The effective scope, or null.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static InputScope GetInputScope(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (InputScope)target.GetValue(InputScopeProperty);
    }

    /// <summary>Sets the suggested input scope for a dependency object.</summary>
    /// <param name="target">The input scope owner.</param>
    /// <param name="value">The scope, or null.</param>
    public static void SetInputScope(DependencyObject target, InputScope value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(InputScopeProperty, value);
    }

    /// <summary>Gets whether the input method is enabled for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>Whether the input method is enabled.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsInputMethodEnabled(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (bool)target.GetValue(IsInputMethodEnabledProperty);
    }

    /// <summary>Sets whether the input method is enabled for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">Whether the input method is enabled.</param>
    public static void SetIsInputMethodEnabled(DependencyObject target, bool value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(IsInputMethodEnabledProperty, value);
    }

    /// <summary>Gets whether the input method is suspended for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>Whether the input method is suspended.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsInputMethodSuspended(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (bool)target.GetValue(IsInputMethodSuspendedProperty);
    }

    /// <summary>Sets whether the input method is suspended for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">Whether the input method is suspended.</param>
    public static void SetIsInputMethodSuspended(DependencyObject target, bool value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(IsInputMethodSuspendedProperty, value);
    }

    /// <summary>Gets the preferred IME state for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>The preferred state.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static InputMethodState GetPreferredImeState(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (InputMethodState)target.GetValue(PreferredImeStateProperty);
    }

    /// <summary>Sets the preferred IME state for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">The preferred state.</param>
    public static void SetPreferredImeState(DependencyObject target, InputMethodState value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(PreferredImeStateProperty, value);
    }

    /// <summary>Gets the preferred IME conversion mode for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>The preferred conversion mode.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ImeConversionModeValues GetPreferredImeConversionMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (ImeConversionModeValues)target.GetValue(PreferredImeConversionModeProperty);
    }

    /// <summary>Sets the preferred IME conversion mode for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">The preferred conversion mode.</param>
    public static void SetPreferredImeConversionMode(DependencyObject target, ImeConversionModeValues value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(PreferredImeConversionModeProperty, value);
    }

    /// <summary>Gets the preferred IME sentence mode for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>The preferred sentence mode.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ImeSentenceModeValues GetPreferredImeSentenceMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (ImeSentenceModeValues)target.GetValue(PreferredImeSentenceModeProperty);
    }

    /// <summary>Sets the preferred IME sentence mode for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">The preferred sentence mode.</param>
    public static void SetPreferredImeSentenceMode(DependencyObject target, ImeSentenceModeValues value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(PreferredImeSentenceModeProperty, value);
    }

    /// <summary>Shows the configuration UI of the current input method.</summary>
    public void ShowConfigureUI() => ShowConfigureUI(null);

    /// <summary>Shows the configuration UI of the current input method.</summary>
    /// <param name="element">The owner element.</param>
    public void ShowConfigureUI(UIElement element) => Service?.ShowConfigureUI(element);

    /// <summary>Shows the register-word UI of the current input method.</summary>
    public void ShowRegisterWordUI() => ShowRegisterWordUI(string.Empty);

    /// <summary>Shows the register-word UI of the current input method with a registration string.</summary>
    /// <param name="registeredText">The text to register.</param>
    public void ShowRegisterWordUI(string registeredText) => ShowRegisterWordUI(null, registeredText);

    /// <summary>Shows the register-word UI of the current input method for an element.</summary>
    /// <param name="element">The owner element.</param>
    /// <param name="registeredText">The text to register.</param>
    public void ShowRegisterWordUI(UIElement element, string registeredText) => Service?.ShowRegisterWordUI(element, registeredText);

    /// <summary>Stores a new value and raises <see cref="StateChanged"/> when it differs.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="field">The backing field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="type">The state kind.</param>
    private void Update<T>(ref T field, T value, InputMethodStateType type)
        where T : struct, Enum
    {
        VerifyAccess();
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        StateChanged?.Invoke(this, new(type));
    }
}
