// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ImmComposition.cs.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>
/// Turns the preedit and commit notifications of a native input method into one <see cref="TextComposition"/> on a text element and raises the
/// composition events of WPF in the order that its IMM32 code uses. RPF addition, WPF does this inside <c>ImmComposition</c> and <c>TextStore</c>.
/// </summary>
public sealed class ImeCompositionRouter
{
    /// <summary>Stores the action that tells the native input method to forget its composition.</summary>
    private readonly Action? _reset;

    /// <summary>Stores the composition in progress.</summary>
    private TextComposition? _composition;

    /// <summary>Stores the element that receives the composition in progress.</summary>
    private IInputElement? _target;

    /// <summary>Stores whether a notification is being handled, which makes nested notifications from event handlers ignored.</summary>
    private bool _handling;

    /// <summary>Stores a completion requested while the current notification is being delivered.</summary>
    private bool _completionPending;

    /// <summary>Initializes a new instance of the <see cref="ImeCompositionRouter"/> class that has no native input method to reset.</summary>
    public ImeCompositionRouter()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ImeCompositionRouter"/> class.</summary>
    /// <param name="reset">The action that tells the native input method to forget its composition.</param>
    public ImeCompositionRouter(Action reset) => _reset = reset;

    /// <summary>Gets whether a composition has started and has not completed.</summary>
    public bool IsComposing => _composition is not null;

    /// <summary>Gets the element that receives the composition in progress, or null.</summary>
    public IInputElement? Target => _target;

    /// <summary>Starts or updates the composition for a new preedit text. An empty text ends a composition in progress without a result.</summary>
    /// <param name="target">The element that has keyboard focus.</param>
    /// <param name="text">The preedit text.</param>
    /// <param name="caret">The caret index in the preedit text, or -1 when the caret goes to the end.</param>
    /// <param name="runs">The clause styles of the preedit text, or null.</param>
    public void SetPreedit(IInputElement target, string text, int caret, IReadOnlyList<ImePreeditRun>? runs)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(text);
        if (_handling)
        {
            return;
        }

        _handling = true;
        try
        {
            if (_composition is not null && !ReferenceEquals(_target, target))
            {
                Finish(string.Empty);
            }

            if (text.Length == 0)
            {
                Finish(string.Empty);
            }
            else if (_composition is null)
            {
                Start(target, text, caret, runs);
            }
            else
            {
                Update(text, caret, runs);
            }
        }
        catch (Exception failure)
        {
            _completionPending = false;

            if (_composition is not null)
            {
                try
                {
                    Abort();
                }
                catch (Exception cleanupFailure)
                {
                    throw new AggregateException(failure, cleanupFailure);
                }
            }

            throw;
        }
        finally
        {
            _handling = false;
        }

        if (_completionPending)
        {
            _completionPending = false;
            Complete();
        }
    }

    /// <summary>Completes the composition in progress with the committed text, or raises the committed text as plain text input.</summary>
    /// <param name="target">The element that has keyboard focus.</param>
    /// <param name="text">The committed text.</param>
    public void Commit(IInputElement target, string text)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(text);
        if (_handling)
        {
            return;
        }

        _handling = true;
        try
        {
            if (_composition is not null && !ReferenceEquals(_target, target))
            {
                Finish(string.Empty);
            }

            if (_composition is not null)
            {
                Finish(text);
                return;
            }

            RaiseText(target, text);
        }
        finally
        {
            _handling = false;
        }
    }

    /// <summary>Completes the composition in progress with its preedit text as the result and tells the native input method to forget it.</summary>
    public void Complete()
    {
        if (_composition is null)
        {
            return;
        }

        if (_handling)
        {
            _completionPending = true;
            return;
        }

        var editor = _target as IImeCompositionEditor;
        _handling = true;
        try
        {
            Finish(_composition.CompositionText);
        }
        catch (Exception failure)
        {
            _completionPending = false;
            _composition = null;
            _target = null;
            try
            {
                editor?.EndComposition();
            }
            catch (Exception cleanupFailure)
            {
                try
                {
                    _reset?.Invoke();
                }
                catch (Exception resetFailure)
                {
                    throw new AggregateException(failure, cleanupFailure, resetFailure);
                }

                throw new AggregateException(failure, cleanupFailure);
            }

            try
            {
                _reset?.Invoke();
            }
            catch (Exception resetFailure)
            {
                throw new AggregateException(failure, resetFailure);
            }

            throw;
        }
        finally
        {
            _handling = false;
        }

        _reset?.Invoke();
    }

    /// <summary>Ends the composition in progress with no result.</summary>
    public void Cancel()
    {
        if (_handling || _composition is null)
        {
            return;
        }

        _handling = true;
        try
        {
            Finish(string.Empty);
        }
        finally
        {
            _handling = false;
        }
    }

    /// <summary>Deletes text around the caret of the element at the request of the native input method.</summary>
    /// <param name="target">The element that has keyboard focus.</param>
    /// <param name="before">The number of UTF-16 code units to delete before the caret.</param>
    /// <param name="after">The number of UTF-16 code units to delete after the caret.</param>
    /// <returns>Whether the element deleted the text.</returns>
    public bool DeleteSurroundingText(IInputElement target, int before, int after)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentOutOfRangeException.ThrowIfNegative(before);
        ArgumentOutOfRangeException.ThrowIfNegative(after);
        return target is IImeSurroundingTextEditor editor && editor.DeleteSurroundingText(before, after);
    }

    /// <summary>Creates the composition that suits an element.</summary>
    /// <param name="target">The element that receives the composition.</param>
    /// <returns>A rich text composition for a rich text box, a framework composition for other framework elements, and a plain composition otherwise.</returns>
    private static TextComposition Create(IInputElement target) => target switch
    {
        RichTextBox => new FrameworkRichTextComposition(InputManager.Current, target, target),
        FrameworkElement or FrameworkContentElement => new FrameworkTextComposition(InputManager.Current, target, target),
        _ => new TextComposition(InputManager.Current, target, string.Empty, TextCompositionAutoComplete.Off),
    };

    /// <summary>Raises text that an input method committed outside of a composition.</summary>
    /// <param name="target">The element that receives the text.</param>
    /// <param name="text">The committed text.</param>
    private static void RaiseText(IInputElement target, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        var composition = new TextComposition(InputManager.Current, target, text, TextCompositionAutoComplete.Off);
        var args = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition) { RoutedEvent = TextCompositionManager.PreviewTextInputEvent, Source = target };
        _ = InputManager.Current.ProcessInput(args);
    }

    /// <summary>Returns whether the application asked a framework composition to complete.</summary>
    /// <param name="composition">The composition to check.</param>
    /// <returns>True when the composition has a pending completion request.</returns>
    private static bool IsCompletionRequested(TextComposition composition) => composition is FrameworkTextComposition { PendingComplete: true };

    /// <summary>Stores the preedit information that an editor reads from a framework composition.</summary>
    /// <param name="composition">The composition that receives the information.</param>
    /// <param name="caret">The caret index in the preedit text.</param>
    /// <param name="runs">The clause styles of the preedit text.</param>
    private static void StorePreedit(TextComposition composition, int caret, IReadOnlyList<ImePreeditRun>? runs)
    {
        if (composition is not FrameworkTextComposition framework)
        {
            return;
        }

        framework.PreeditCaret = caret;
        framework.PreeditRuns = runs;
    }

    /// <summary>Lets the editor record the range of the composition before the events of a step are raised.</summary>
    /// <param name="editor">The editor of the target, or null.</param>
    /// <param name="composition">The composition, which is null when it is not a framework composition.</param>
    /// <param name="step">The step that is about to be raised.</param>
    private static void Prepare(IImeCompositionEditor? editor, FrameworkTextComposition? composition, ImeCompositionStep step)
    {
        if (editor is null || composition is null)
        {
            return;
        }

        editor.PrepareComposition(composition, step);
    }

    /// <summary>Lets the editor show the composition text after its events were raised.</summary>
    /// <param name="editor">The editor of the target, or null.</param>
    /// <param name="composition">The composition, which is null when it is not a framework composition.</param>
    /// <param name="step">The step that was raised.</param>
    /// <returns>Whether the editor reports that a handler changed its text or selection.</returns>
    private static bool Applied(IImeCompositionEditor? editor, FrameworkTextComposition? composition, ImeCompositionStep step) =>
        editor is not null && composition is not null && editor.ApplyComposition(composition, step);

    /// <summary>Starts a composition and raises its start events.</summary>
    /// <param name="target">The element that receives the composition.</param>
    /// <param name="text">The preedit text.</param>
    /// <param name="caret">The caret index in the preedit text.</param>
    /// <param name="runs">The clause styles of the preedit text.</param>
    private void Start(IInputElement target, string text, int caret, IReadOnlyList<ImePreeditRun>? runs)
    {
        var editor = target as IImeCompositionEditor;
        if (editor is { CanCompose: false })
        {
            return;
        }

        var composition = Create(target);
        composition.SetCompositionText(text);
        StorePreedit(composition, caret, runs);
        _composition = composition;
        _target = target;
        var framework = composition as FrameworkTextComposition;
        Prepare(editor, framework, ImeCompositionStep.Start);

        if (!TextCompositionManager.StartComposition(composition) && !IsCompletionRequested(composition) && !Applied(editor, framework, ImeCompositionStep.Start))
        {
            return;
        }

        Abort();
    }

    /// <summary>Updates the composition in progress and raises its update events.</summary>
    /// <param name="text">The preedit text.</param>
    /// <param name="caret">The caret index in the preedit text.</param>
    /// <param name="runs">The clause styles of the preedit text.</param>
    private void Update(string text, int caret, IReadOnlyList<ImePreeditRun>? runs)
    {
        var composition = _composition!;
        var editor = _target as IImeCompositionEditor;
        composition.SetCompositionText(text);
        StorePreedit(composition, caret, runs);
        var framework = composition as FrameworkTextComposition;
        Prepare(editor, framework, ImeCompositionStep.Update);

        if (!TextCompositionManager.UpdateComposition(composition) && !IsCompletionRequested(composition) && !Applied(editor, framework, ImeCompositionStep.Update))
        {
            return;
        }

        Abort();
    }

    /// <summary>Completes the composition in progress and raises its text input events.</summary>
    /// <param name="result">The result text, which is empty when the composition is cancelled.</param>
    private void Finish(string result)
    {
        var composition = _composition;
        if (composition is null)
        {
            return;
        }

        composition.SetText(result);
        composition.SetCompositionText(string.Empty);
        Prepare(_target as IImeCompositionEditor, composition as FrameworkTextComposition, ImeCompositionStep.Complete);

        _composition = null;
        _target = null;
        _ = TextCompositionManager.CompleteComposition(composition);
    }

    /// <summary>Drops the composition when the application handled its start or update event, and tells the input method to forget it.</summary>
    private void Abort()
    {
        var editor = _target as IImeCompositionEditor;
        _composition = null;
        _target = null;

        try
        {
            editor?.EndComposition();
        }
        catch (Exception failure)
        {
            try
            {
                _reset?.Invoke();
            }
            catch (Exception cleanupFailure)
            {
                throw new AggregateException(failure, cleanupFailure);
            }

            throw;
        }

        _reset?.Invoke();
    }
}
