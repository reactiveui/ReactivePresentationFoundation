// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Verifies the RECONVERTSTRING structure that answers the requests of an input method for reconversion and document feed.</summary>
public sealed class WindowsImeReconversionTests
{
    /// <summary>The text around the caret.</summary>
    private const string Surrounding = "abc def";

    /// <summary>The offset of the selection start in the text.</summary>
    private const int SelectionStart = 4;

    /// <summary>The length of the selection.</summary>
    private const int SelectionLength = 3;

    /// <summary>The index of the length of the string in the structure.</summary>
    private const int StringLengthIndex = 2;

    /// <summary>The index of the offset of the string in the structure.</summary>
    private const int StringOffsetIndex = 3;

    /// <summary>The index of the length of the composition range in the structure.</summary>
    private const int CompositionLengthIndex = 4;

    /// <summary>The index of the offset of the composition range in the structure.</summary>
    private const int CompositionOffsetIndex = 5;

    /// <summary>The index of the length of the target range in the structure.</summary>
    private const int TargetLengthIndex = 6;

    /// <summary>The index of the offset of the target range in the structure.</summary>
    private const int TargetOffsetIndex = 7;

    /// <summary>The size of a UTF-16 code unit.</summary>
    private const int CharBytes = 2;

    /// <summary>A reconversion answers with the text and the selection as the composition and the target range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReconversionMarksTheSelection()
    {
        var buffer = new byte[ImeReconversion.RequiredSize(Surrounding)];

        var size = ImeReconversion.Write(Surrounding, SelectionStart + SelectionLength, SelectionStart, false, buffer);

        await Assert.That(size).IsEqualTo(buffer.Length);
        await Assert.That(Read(buffer, 0)).IsEqualTo((uint)buffer.Length);
        await Assert.That(Read(buffer, StringLengthIndex)).IsEqualTo((uint)Surrounding.Length);
        await Assert.That(Read(buffer, StringOffsetIndex)).IsEqualTo((uint)ImeReconversion.HeaderSize);
        await Assert.That(Read(buffer, CompositionLengthIndex)).IsEqualTo((uint)SelectionLength);
        await Assert.That(Read(buffer, CompositionOffsetIndex)).IsEqualTo((uint)(SelectionStart * CharBytes));
        await Assert.That(Read(buffer, TargetLengthIndex)).IsEqualTo((uint)SelectionLength);
        await Assert.That(Read(buffer, TargetOffsetIndex)).IsEqualTo((uint)(SelectionStart * CharBytes));
        await Assert.That(Encoding.Unicode.GetString(buffer, ImeReconversion.HeaderSize, Surrounding.Length * CharBytes)).IsEqualTo(Surrounding);
    }

    /// <summary>A reconversion without a selection is declined, and a request without a buffer gets the size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReconversionNeedsASelectionAndAnEmptyBufferGetsTheSize()
    {
        var declined = ImeReconversion.Write(Surrounding, SelectionStart, SelectionStart, false, default);
        var size = ImeReconversion.Write(Surrounding, SelectionStart, SelectionStart + SelectionLength, false, default);
        var tooSmall = ImeReconversion.Write(Surrounding, SelectionStart, SelectionStart + SelectionLength, false, new byte[ImeReconversion.HeaderSize]);

        await Assert.That(declined).IsEqualTo(0);
        await Assert.That(size).IsEqualTo(ImeReconversion.RequiredSize(Surrounding));
        await Assert.That(tooSmall).IsEqualTo(0);
    }

    /// <summary>A document feed answers without a selection and marks the caret with an empty range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DocumentFeedMarksTheCaret()
    {
        var buffer = new byte[ImeReconversion.RequiredSize(Surrounding)];

        var size = ImeReconversion.Write(Surrounding, SelectionStart, SelectionStart, true, buffer);

        await Assert.That(size).IsEqualTo(buffer.Length);
        await Assert.That(Read(buffer, CompositionLengthIndex)).IsEqualTo(0U);
        await Assert.That(Read(buffer, CompositionOffsetIndex)).IsEqualTo((uint)(SelectionStart * CharBytes));
    }

    /// <summary>Reads one value of the structure.</summary>
    /// <param name="buffer">The structure.</param>
    /// <param name="index">The index of the value.</param>
    /// <returns>The value.</returns>
    private static uint Read(byte[] buffer, int index) => BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(index * sizeof(uint)));
}
