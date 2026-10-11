// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks clipboard argument validation and backend ordering against WPF source.</summary>
[NotInParallel]
public sealed class ClipboardFormatValidationParityTests
{
    /// <summary>The name of the validated format argument.</summary>
    private const string FormatParameter = "format";

    /// <summary>A valid custom clipboard format.</summary>
    private const string CustomFormat = "custom";

    /// <summary>The number of successful whitespace-format reads.</summary>
    private const int ValidReadCount = 2;

    /// <summary>Reads reject missing formats before calling the backend, but accept whitespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadFormatsAreValidatedBeforeBackendAccess()
    {
        var field = typeof(Clipboard).GetField("_backend", BindingFlags.NonPublic | BindingFlags.Static)!;
        var original = field.GetValue(null);
        var backend = new CountingClipboard();
        Clipboard.Backend = backend;
        Exception? containsNull;
        Exception? containsEmpty;
        Exception? getNull;
        Exception? getEmpty;
        bool containsWhitespace;
        object? whitespace;
        int beforeValid;
        int afterValid;
        try
        {
            containsNull = Capture(static () => _ = Clipboard.ContainsData(null!));
            containsEmpty = Capture(static () => _ = Clipboard.ContainsData(string.Empty));
            getNull = Capture(static () => _ = Clipboard.GetData(null!));
            getEmpty = Capture(static () => _ = Clipboard.GetData(string.Empty));
            beforeValid = backend.ReadCount;
            containsWhitespace = Clipboard.ContainsData(" ");
            whitespace = Clipboard.GetData(" ");
            afterValid = backend.ReadCount;
        }
        finally
        {
            field.SetValue(null, original);
        }

        await Assert.That(containsNull).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)containsNull!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(containsEmpty).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)containsEmpty!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(getNull).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)getNull!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(getEmpty).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)getEmpty!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(beforeValid).IsEqualTo(0);
        await Assert.That(containsWhitespace).IsFalse();
        await Assert.That(whitespace).IsNull();
        await Assert.That(afterValid).IsEqualTo(ValidReadCount);
    }

    /// <summary>SetData rejects whitespace and validates format before the data argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataValidatesFormatBeforeDataAndBackend()
    {
        var field = typeof(Clipboard).GetField("_backend", BindingFlags.NonPublic | BindingFlags.Static)!;
        var original = field.GetValue(null);
        var backend = new CountingClipboard();
        Clipboard.Backend = backend;
        Exception? nullFormat;
        Exception? emptyFormat;
        Exception? whitespaceFormat;
        Exception? nullData;
        int beforeValid;
        int afterValid;
        object? published;
        try
        {
            nullFormat = Capture(static () => Clipboard.SetData(null!, null!));
            emptyFormat = Capture(static () => Clipboard.SetData(string.Empty, null!));
            whitespaceFormat = Capture(static () => Clipboard.SetData(" \t", null!));
            nullData = Capture(static () => Clipboard.SetData(CustomFormat, null!));
            beforeValid = backend.WriteCount;
            Clipboard.SetData(CustomFormat, "payload");
            afterValid = backend.WriteCount;
            published = backend.Data.GetData(CustomFormat);
        }
        finally
        {
            field.SetValue(null, original);
        }

        await Assert.That(nullFormat).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullFormat!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(emptyFormat).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)emptyFormat!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(whitespaceFormat).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)whitespaceFormat!).ParamName).IsEqualTo(FormatParameter);
        await Assert.That(nullData).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentException)nullData!).ParamName).IsEqualTo("data");
        await Assert.That(beforeValid).IsEqualTo(0);
        await Assert.That(afterValid).IsEqualTo(1);
        await Assert.That(published).IsEqualTo("payload");
    }

    /// <summary>Captures an immediately thrown exception.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The exception, or null.</returns>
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

    /// <summary>Counts clipboard transport operations and retains their data.</summary>
    private sealed class CountingClipboard : IClipboardBackend
    {
        /// <summary>Gets the number of read operations.</summary>
        public int ReadCount { get; private set; }

        /// <summary>Gets the number of write operations.</summary>
        public int WriteCount { get; private set; }

        /// <summary>Gets the latest stored data.</summary>
        public IDataObject Data { get; private set; } = new DataObject();

        /// <inheritdoc />
        public IDataObject GetDataObject()
        {
            ReadCount++;
            return Data;
        }

        /// <inheritdoc />
        public void SetDataObject(IDataObject data, bool copy)
        {
            WriteCount++;
            Data = data;
        }

        /// <inheritdoc />
        public void Clear() => Data = new DataObject();
    }
}
