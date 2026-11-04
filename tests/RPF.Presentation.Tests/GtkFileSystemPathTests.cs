// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks that GTK filesystem bytes cannot silently identify a different .NET path.</summary>
public sealed class GtkFileSystemPathTests
{
    /// <summary>Valid UTF-8 bytes, including a real replacement character, retain their exact path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidUtf8PathRoundTrips()
    {
        const string path = "/tmp/é-\uFFFD-日本語";
        var bytes = Encoding.UTF8.GetBytes(path + '\0');
        var memory = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, memory, bytes.Length);
            await Assert.That(Decoder()(memory)).IsEqualTo(path);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    /// <summary>Invalid native filename bytes fail rather than becoming a replacement-character path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidUtf8PathIsRejected()
    {
        byte[] bytes = [(byte)'/', (byte)'t', (byte)'m', (byte)'p', (byte)'/', 0xE9, 0];
        var memory = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, memory, bytes.Length);
            var decode = Decoder();
            await Assert.That(() => decode(memory)).Throws<IOException>();
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    /// <summary>Unpaired UTF-16 surrogates cannot silently encode as a different filesystem path.</summary>
    /// <param name="path">A malformed managed path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("/tmp/\uD800")]
    [Arguments("/tmp/\uDC00")]
    public async Task InvalidManagedPathIsRejected(string path)
    {
        var validate = Validator();
        await Assert.That(() => validate(path)).Throws<IOException>();
    }

    /// <summary>Gets the production decoder without exposing an additional public API.</summary>
    /// <returns>The filesystem-path decoder.</returns>
    private static Func<nint, string> Decoder()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFileSystemPath", throwOnError: true)!;
        return type.GetMethod("Decode", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<nint, string>>();
    }

    /// <summary>Gets the production validator without exposing an additional public API.</summary>
    /// <returns>The filesystem-path validator.</returns>
    private static Action<string?> Validator()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFileSystemPath", throwOnError: true)!;
        return type.GetMethod("Validate", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Action<string?>>();
    }
}
