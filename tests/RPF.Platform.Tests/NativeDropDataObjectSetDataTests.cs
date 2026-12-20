// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>
/// Checks that the <c>SetData</c> members of the data of a drag from the operating system do nothing, as the members of the native data
/// object adapter of WPF 11 do (System.Private.Windows.Core, <c>Composition.NativeToManagedAdapter</c>), after the argument check of <c>DataObject</c>.
/// </summary>
public sealed class NativeDropDataObjectSetDataTests
{
    /// <summary>The format in which a target reports the effect it performed.</summary>
    private const string PerformedEffect = "Performed DropEffect";

    /// <summary>The text that is dropped.</summary>
    private const string Text = "dropped text";

    /// <summary>The number that is set.</summary>
    private const int Number = 42;

    /// <summary>No overload hands anything to the source, and the data of the drag stays as it was.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SetDataLeavesTheSourceAndTheDragUnchanged()
    {
        RecordingData source = new();
        NativeDropDataObject data = new(source);
        data.SetData(PerformedEffect, DragDropEffects.Move);
        data.SetData(DataFormats.UnicodeText, "other", true);
        data.SetData(DataFormats.UnicodeText, "other");
        data.SetData(Text);
        data.SetData(typeof(int), Number);

        await Assert.That(source.Written.Count).IsEqualTo(0);
        await Assert.That(data.GetFormats(false)).IsEquivalentTo(new[] { DataFormats.UnicodeText });
        await Assert.That(data.GetData(DataFormats.UnicodeText)).IsEqualTo(Text);
    }

    /// <summary>A missing value is rejected by the overloads that take a format, as <c>DataObject</c> rejects it; a missing format or object is not.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OnlyMissingValuesAreRejected()
    {
        NativeDropDataObject data = new(new RecordingData());
        await Assert.That(() => data.SetData(PerformedEffect, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => data.SetData(PerformedEffect, null!, true)).Throws<ArgumentNullException>();
        await Assert.That(() => data.SetData(typeof(int), null!)).Throws<ArgumentNullException>();
        data.SetData(string.Empty, Text);
        data.SetData((object)null!);
        await Assert.That(data.GetData(DataFormats.UnicodeText)).IsEqualTo(Text);
    }

    /// <summary>A drag source that reads the text of the test and records any write that reaches it.</summary>
    private sealed class RecordingData : INativeDropData
    {
        /// <summary>The text that is dropped, as the drag data keeps it.</summary>
        private static readonly byte[] TextBytes = "dropped text"u8.ToArray();

        /// <summary>Gets what reached the source, by format.</summary>
        internal Dictionary<string, byte[]> Written { get; } = [];

        /// <inheritdoc/>
        IReadOnlyList<string> INativeDropData.Formats => [DataFormats.UnicodeText];

        /// <inheritdoc/>
        public byte[]? Read(string format) => format == DataFormats.UnicodeText ? TextBytes : null;

        /// <summary>Records a write, which the source would take if the data object handed one to it.</summary>
        /// <param name="format">The name of the data format.</param>
        /// <param name="data">The bytes.</param>
        /// <returns>Always <see langword="true"/>.</returns>
        public bool SetData(string format, byte[] data)
        {
            Written[format] = data;
            return true;
        }
    }
}
