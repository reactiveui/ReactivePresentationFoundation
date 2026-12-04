// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the framework compatibility switches are read where the framework acts on them and seal after the first read.</summary>
[NotInParallel]
public sealed class FrameworkCompatibilityReaderTests
{
    /// <summary>The message of the failure that a sealed switch raises.</summary>
    private const string SealedMessage = "The property 'AreInactiveSelectionHighlightBrushKeysSupported' cannot be changed. The 'FrameworkCompatibilityPreferences' class has been sealed.";

    /// <summary>The text that the editor holds.</summary>
    private const string EditorText = "clipboard";

    /// <summary>The field that records the sealed state.</summary>
    private static readonly FieldInfo SealedField = typeof(FrameworkCompatibilityPreferences).GetField("_isSealed", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>While the inactive selection keys are supported they are their own keys; when they are not, they are the control keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InactiveSelectionKeysFollowTheSwitch()
    {
        ResetSeal();
        try
        {
            var supportedBrush = SystemColors.InactiveSelectionHighlightBrushKey;
            var supportedText = SystemColors.InactiveSelectionHighlightTextBrushKey;
            await Assert.That(supportedBrush).IsNotSameReferenceAs(SystemColors.ControlBrushKey);
            await Assert.That(supportedText).IsNotSameReferenceAs(SystemColors.ControlTextBrushKey);
            await Assert.That(SystemColors.InactiveSelectionHighlightBrushKey).IsSameReferenceAs(supportedBrush);

            ResetSeal();
            FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported = false;
            await Assert.That(SystemColors.InactiveSelectionHighlightBrushKey).IsSameReferenceAs(SystemColors.ControlBrushKey);
            await Assert.That(SystemColors.InactiveSelectionHighlightTextBrushKey).IsSameReferenceAs(SystemColors.ControlTextBrushKey);
        }
        finally
        {
            ResetSeal();
            FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported = true;
            ResetSeal();
        }
    }

    /// <summary>Reading a switch seals the switches, and a later change is rejected with the framework message while the value is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstReadSealsTheSwitches()
    {
        ResetSeal();
        try
        {
            _ = SystemColors.InactiveSelectionHighlightBrushKey;
            var inactive = Capture(static () => FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported = false);
            var copy = Capture(static () => FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = true);
            await Assert.That(inactive).IsTypeOf<InvalidOperationException>();
            await Assert.That(inactive!.Message).IsEqualTo(SealedMessage);
            await Assert.That(copy).IsTypeOf<InvalidOperationException>();
            await Assert.That(FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported).IsTrue();
            await Assert.That(FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure).IsFalse();
        }
        finally
        {
            ResetSeal();
        }
    }

    /// <summary>A clipboard that refuses a cut leaves the text in place, and the failure is not thrown by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardFailureIsIgnoredByDefault()
    {
        ResetSeal();
        try
        {
            Clipboard.Backend = new BusyClipboard();
            var box = new RichTextBox();
            box.AppendText(EditorText);
            box.SelectAll();
            box.Copy();
            box.Cut();
            await Assert.That(ReadText(box)).Contains(EditorText);
        }
        finally
        {
            ResetSeal();
        }
    }

    /// <summary>With the switch on, a clipboard failure of a copy or a cut reaches the caller and the cut keeps the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardFailureIsThrownWhenTheSwitchAsksForIt()
    {
        ResetSeal();
        FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = true;
        try
        {
            Clipboard.Backend = new BusyClipboard();
            var box = new RichTextBox();
            box.AppendText(EditorText);
            box.SelectAll();
            var copy = Capture(box.Copy);
            var cut = Capture(box.Cut);
            await Assert.That(copy).IsAssignableTo<ExternalException>();
            await Assert.That(cut).IsAssignableTo<ExternalException>();
            await Assert.That(ReadText(box)).Contains(EditorText);
        }
        finally
        {
            ResetSeal();
            FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = false;
            ResetSeal();
        }
    }

    /// <summary>A clipboard that refuses a text box copy or cut is ignored by default and the cut keeps the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxClipboardFailureIsIgnoredByDefault()
    {
        ResetSeal();
        try
        {
            Clipboard.Backend = new BusyClipboard();
            var box = new TextBox { Text = EditorText };
            box.SelectAll();
            box.Copy();
            box.Cut();
            await Assert.That(box.Text).IsEqualTo(EditorText);
        }
        finally
        {
            ResetSeal();
        }
    }

    /// <summary>With the switch on, a clipboard failure of a text box copy or cut reaches the caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxClipboardFailureIsThrownWhenTheSwitchAsksForIt()
    {
        ResetSeal();
        FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = true;
        try
        {
            Clipboard.Backend = new BusyClipboard();
            var box = new TextBox { Text = EditorText };
            box.SelectAll();
            var copy = Capture(box.Copy);
            var cut = Capture(box.Cut);
            await Assert.That(copy).IsAssignableTo<ExternalException>();
            await Assert.That(cut).IsAssignableTo<ExternalException>();
            await Assert.That(box.Text).IsEqualTo(EditorText);
        }
        finally
        {
            ResetSeal();
            FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = false;
            ResetSeal();
        }
    }

    /// <summary>Clears the sealed state so that a test can change the switches.</summary>
    private static void ResetSeal() => SealedField.SetValue(null, false);

    /// <summary>Runs an action and returns the exception it throws, or null.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception thrown by the action, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Reads the text of an editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text of the document.</returns>
    private static string ReadText(RichTextBox box) => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

    /// <summary>The failure of a clipboard that another process owns.</summary>
    private sealed class BusyClipboardException : ExternalException
    {
        /// <summary>Initializes a new instance of the <see cref="BusyClipboardException"/> class.</summary>
        public BusyClipboardException()
            : base("The clipboard is busy.")
        {
        }

        /// <summary>Initializes a new instance of the <see cref="BusyClipboardException"/> class.</summary>
        /// <param name="message">The message.</param>
        public BusyClipboardException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="BusyClipboardException"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The inner exception.</param>
        public BusyClipboardException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>A clipboard that another process owns, so every write fails.</summary>
    private sealed class BusyClipboard : IClipboardBackend
    {
        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject();

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => throw new BusyClipboardException();

        /// <inheritdoc/>
        public void Clear()
        {
        }
    }
}
