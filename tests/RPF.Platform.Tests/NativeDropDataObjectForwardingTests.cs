// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that the <c>SetData</c> members of the data of a drag from the operating system reach the source of the drag.</summary>
public sealed class NativeDropDataObjectForwardingTests
{
    /// <summary>The format in which a target reports the effect it performed.</summary>
    private const string PerformedEffect = "Performed DropEffect";

    /// <summary>The text that is dropped.</summary>
    private const string Text = "dropped text";

    /// <summary>The number that is forwarded.</summary>
    private const int Number = 42;

    /// <summary>The text that is dropped, as the drag data keeps it.</summary>
    private static readonly byte[] TextBytes = "dropped text"u8.ToArray();

    /// <summary>A target that reports the performed effect reaches the source as a 32-bit value.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PerformedEffectIsForwardedToTheSource()
    {
        RecordingData source = new(true);
        NativeDropDataObject data = new(source);
        data.SetData(PerformedEffect, DragDropEffects.Move);
        await Assert.That(source.Written.Count).IsEqualTo(1);
        await Assert.That(source.Written[PerformedEffect]).IsEquivalentTo(BitConverter.GetBytes((int)DragDropEffects.Move));
    }

    /// <summary>Text is forwarded in the encoding that the drag data uses for it, through every overload.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task TextIsForwardedAsUtf8ThroughEveryOverload()
    {
        RecordingData source = new(true);
        NativeDropDataObject data = new(source);
        data.SetData(DataFormats.UnicodeText, Text, true);
        await Assert.That(source.Written[DataFormats.UnicodeText]).IsEquivalentTo(TextBytes);
        source.Written.Clear();
        data.SetData(DataFormats.UnicodeText, Text);
        await Assert.That(source.Written[DataFormats.UnicodeText]).IsEquivalentTo(TextBytes);
        source.Written.Clear();
        data.SetData(Text);
        await Assert.That(source.Written[typeof(string).FullName!]).IsEquivalentTo(TextBytes);
        source.Written.Clear();
        data.SetData(typeof(int), Number);
        await Assert.That(source.Written[typeof(int).FullName!]).IsEquivalentTo(BitConverter.GetBytes(Number));
    }

    /// <summary>A source without a write path and a value that is not forwarded leave the data of the drag as it was.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ASourceThatTakesNothingAndOtherValuesLeaveTheDragUnchanged()
    {
        RecordingData refusing = new(false);
        RecordingData accepting = new(true);
        NativeDropDataObject refused = new(refusing);
        NativeDropDataObject other = new(accepting);
        refused.SetData(PerformedEffect, DragDropEffects.Move);
        other.SetData("application/x-unknown", new());
        await Assert.That(refusing.Written.Count).IsEqualTo(0);
        await Assert.That(accepting.Written.Count).IsEqualTo(0);
        await Assert.That(refused.GetData(DataFormats.UnicodeText)).IsEqualTo(Text);
    }

    /// <summary>Missing arguments are rejected.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MissingArgumentsAreRejected()
    {
        NativeDropDataObject data = new(new RecordingData(true));
        await Assert.That(() => data.SetData(string.Empty, Text)).Throws<ArgumentException>();
        await Assert.That(() => data.SetData(PerformedEffect, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => data.SetData((object)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A drag source that records what targets write and reads the text of the test.</summary>
    /// <param name="accepts">Whether the source takes data.</param>
    private sealed class RecordingData(bool accepts) : INativeDropData
    {
        /// <summary>Gets what targets wrote, by format.</summary>
        internal Dictionary<string, byte[]> Written { get; } = [];

        /// <inheritdoc/>
        IReadOnlyList<string> INativeDropData.Formats => [DataFormats.UnicodeText];

        /// <inheritdoc/>
        public byte[]? Read(string format) => format == DataFormats.UnicodeText ? TextBytes : null;

        /// <inheritdoc/>
        public bool SetData(string format, byte[] data)
        {
            if (!accepts)
            {
                return false;
            }

            Written[format] = data;
            return true;
        }
    }
}
