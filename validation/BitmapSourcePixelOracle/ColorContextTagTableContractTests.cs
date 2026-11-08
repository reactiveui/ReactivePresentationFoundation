// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks WPF's construction-time ICC tag table bounds.</summary>
public sealed class ColorContextTagTableContractTests
{
    /// <summary>Compares the table bounds and unvalidated entry fields with WPF.</summary>
    /// <param name="declaredLength">The declared ICC profile length.</param>
    /// <param name="count">The number of tag table entries.</param>
    /// <param name="corruptEntry">Whether to use out-of-range tag data fields.</param>
    /// <param name="accepted">Whether WPF accepts the profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(131, 0U, false, false)]
    [Arguments(132, 0U, false, true)]
    [Arguments(143, 1U, false, false)]
    [Arguments(144, 1U, false, true)]
    [Arguments(155, 2U, false, false)]
    [Arguments(156, 2U, false, true)]
    [Arguments(410, 23U, false, true)]
    [Arguments(410, 24U, false, false)]
    [Arguments(410, uint.MaxValue, false, false)]
    [Arguments(410, 1U, true, true)]
    public async Task DeclaredLengthBoundsTheTagTable(int declaredLength, uint count, bool corruptEntry, bool accepted)
    {
        const int CountOffset = 128;
        const int EntryOffsetField = 136;
        const int EntrySizeField = 140;
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc"));
        BinaryPrimitives.WriteUInt32BigEndian(bytes, (uint)declaredLength);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(CountOffset), count);
        if (corruptEntry)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(EntryOffsetField), uint.MaxValue);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(EntrySizeField), uint.MaxValue);
        }

        await using var server = new HttpColorContextContractTests.ProfileServer(bytes);
        Uri uri = server.UriFor("profile");
        if (!accepted)
        {
            var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<COMException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070000));
            return;
        }

        var context = new ColorContext(uri);
        await using Stream stream = context.OpenProfileStream();
        await using var snapshot = new MemoryStream();
        await stream.CopyToAsync(snapshot);
        await Assert.That(snapshot.ToArray().SequenceEqual(bytes.AsSpan(0, declaredLength).ToArray())).IsTrue();
    }
}
