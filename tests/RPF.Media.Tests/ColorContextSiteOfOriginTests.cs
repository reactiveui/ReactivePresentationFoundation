// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Tests that a color profile loads from the site of origin, the folder of the application, through a pack URI.</summary>
public sealed class ColorContextSiteOfOriginTests
{
    /// <summary>The scheme part of the site of origin package URI.</summary>
    private const string SiteOfOrigin = "siteoforigin://";

    /// <summary>The size of a file of zeros that is not a profile.</summary>
    private const int NotAProfileBytes = 256;

    /// <summary>The HRESULT WPF raises for an invalid profile.</summary>
    private const int InvalidProfileHResult = unchecked((int)0x80070000);

    /// <summary>A profile file beside the application loads through <c>pack://siteoforigin:,,,/</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileBesideTheApplicationLoads()
    {
        byte[] profile = IccSyntheticProfile.StandardMatrix();
        string name = $"{Path.GetRandomFileName()}.icc";
        string path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllBytesAsync(path, profile);
        try
        {
            var uri = PackUriHelper.Create(new(SiteOfOrigin), new($"/{name}", UriKind.Relative));
            var context = new ColorContext(uri);
            await using var stream = context.OpenProfileStream();
            byte[] actual = new byte[profile.Length];
            stream.ReadExactly(actual);
            await Assert.That(actual.AsSpan().SequenceEqual(profile)).IsTrue();
            await Assert.That(context.ProfileUri).IsEqualTo(uri);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A profile in a folder beside the application loads through a nested part name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileInAFolderBesideTheApplicationLoads()
    {
        string folder = Path.GetRandomFileName();
        string directory = Path.Combine(AppContext.BaseDirectory, folder);
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "profile.icc"), IccSyntheticProfile.StandardGray());
            var uri = PackUriHelper.Create(new(SiteOfOrigin), new($"/{folder}/profile.icc", UriKind.Relative));
            var context = new ColorContext(uri);
            await Assert.That(context.ProfileUri).IsEqualTo(uri);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A missing profile beside the application raises <see cref="FileNotFoundException"/> with the part path, as WPF does for an unreadable URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingProfileRaisesFileNotFound()
    {
        string name = $"{Path.GetRandomFileName()}.icc";
        var uri = PackUriHelper.Create(new(SiteOfOrigin), new($"/{name}", UriKind.Relative));
        var failure = await Assert.That(() => new ColorContext(uri)).Throws<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo($"/{name}");
    }

    /// <summary>A file that is not a profile raises the invalid-profile COMException, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonProfileFileRaisesTheInvalidProfileError()
    {
        string name = $"{Path.GetRandomFileName()}.icc";
        string path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllBytesAsync(path, new byte[NotAProfileBytes]);
        try
        {
            var uri = PackUriHelper.Create(new(SiteOfOrigin), new($"/{name}", UriKind.Relative));
            var error = await Assert.That(() => new ColorContext(uri)).ThrowsExactly<COMException>();
            await Assert.That(error!.HResult).IsEqualTo(InvalidProfileHResult);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
