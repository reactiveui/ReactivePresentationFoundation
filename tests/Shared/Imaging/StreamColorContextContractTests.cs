// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks profile snapshots from files and registered package parts against WPF.</summary>
public sealed class StreamColorContextContractTests
{
    /// <summary>Checks empty, valid, trailing and malformed profiles for each source.</summary>
    /// <param name="pack">Whether to load a registered package part instead of a file.</param>
    /// <param name="kind">The profile payload to load.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(false, 3)]
    [Arguments(false, 4)]
    [Arguments(true, 0)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    [Arguments(true, 3)]
    [Arguments(true, 4)]
    public async Task ProfileStreamContract(bool pack, int kind)
    {
        const int Trailing = 2;
        const int Malformed = 3;
        byte[] profile = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc"));
        byte[] payload = kind switch
        {
            0 => [],
            1 => profile,
            Trailing => [.. profile, .. "trailing"u8],
            Malformed => "bad!"u8.ToArray(),
            _ => profile[..^1],
        };

        string path = Path.Combine(Path.GetTempPath(), $"rpf-profile-{Guid.NewGuid():N}.icc");
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        await using var storage = new MemoryStream();
        if (pack)
        {
            WritePackage(storage, payload);
        }
        else
        {
            await File.WriteAllBytesAsync(path, payload);
        }

        await using var input = new MemoryStream(storage.ToArray());
        using var package = pack ? Package.Open(input, FileMode.Open, FileAccess.Read) : null;
        if (pack)
        {
            PackageStore.AddPackage(packageUri, package!);
        }

        try
        {
            Uri uri = pack ? PackUriHelper.Create(packageUri, new("/profile.icc", UriKind.Relative)) : new(path);
            await AssertProfile(uri, profile, kind, Malformed);
        }
        finally
        {
            if (pack)
            {
                PackageStore.RemovePackage(packageUri);
            }
            else
            {
                DeleteFile(path);
            }
        }
    }

    /// <summary>Deletes a temporary file when the native context has released it.</summary>
    /// <param name="path">The temporary file path.</param>
    private static void DeleteFile(string path)
    {
#if WPF_ORACLE
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // WPF can retain the profile file until its native context is finalized.
        }
#else
        File.Delete(path);
#endif
    }

    /// <summary>Writes one profile part to a package snapshot.</summary>
    /// <param name="storage">The package output.</param>
    /// <param name="payload">The profile bytes.</param>
    private static void WritePackage(MemoryStream storage, byte[] payload)
    {
        using var writer = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = writer.CreatePart(new("/profile.icc", UriKind.Relative), "application/octet-stream");
        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        stream.Write(payload);
    }

    /// <summary>Checks the result of constructing and reading a color context.</summary>
    /// <param name="uri">The source URI.</param>
    /// <param name="profile">The expected valid profile.</param>
    /// <param name="kind">The selected payload.</param>
    /// <param name="malformed">The first malformed payload selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertProfile(Uri uri, byte[] profile, int kind, int malformed)
    {
        const int EmptySize = 132;
        const string EmptyHash = "ECAF29126444AF362B0095D143C63B3CAFA67BD37FE1A1619918395B4E515A95";
        if (kind >= malformed)
        {
            var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<COMException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070000));
            return;
        }

        var context = new ColorContext(uri);
        await Assert.That(context.ProfileUri).IsSameReferenceAs(uri);
        await using Stream actual = context.OpenProfileStream();
        await using var copy = new MemoryStream();
        await actual.CopyToAsync(copy);
        byte[] bytes = copy.ToArray();
        if (kind == 0)
        {
            await Assert.That(bytes.Length).IsEqualTo(EmptySize);
            await Assert.That(Convert.ToHexString(SHA256.HashData(bytes))).IsEqualTo(EmptyHash);
        }
        else
        {
            await Assert.That(bytes.SequenceEqual(profile)).IsTrue();
        }
    }
}
