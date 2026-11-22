// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.App.Smoke.Tests;

/// <summary>Provides an isolated Hunspell dictionary to the Fedora spelling smoke test.</summary>
internal sealed class SpellCheckFixture : IDisposable
{
    /// <summary>The temporary dictionary root, if one was created.</summary>
    private readonly string? _directory;

    /// <summary>Initializes a new instance of the <see cref="SpellCheckFixture"/> class.</summary>
    /// <param name="directory">The temporary directory.</param>
    private SpellCheckFixture(string? directory) => _directory = directory;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_directory is null)
        {
            return;
        }

        Directory.Delete(_directory, recursive: true);
    }

    /// <summary>Installs an isolated dictionary in the child process's data path when needed.</summary>
    /// <param name="process">The unstarted dashboard process.</param>
    /// <param name="phase">The requested smoke scenario.</param>
    /// <returns>The fixture that owns the temporary directory.</returns>
    internal static SpellCheckFixture Install(Process process, string? phase)
    {
        if (phase != "spell-check" || !OperatingSystem.IsLinux())
        {
            return new(null);
        }

        string directory = Directory.CreateTempSubdirectory("rpf-spelling-").FullName;
        string hunspell = Directory.CreateDirectory(Path.Combine(directory, "hunspell")).FullName;
        File.WriteAllText(
            Path.Combine(hunspell, "en_US.aff"),
            "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzxjq\nICONV 7\nICONV _ph f\nICONV _doggy_ dog\n" +
            "ICONV a x\nICONV ab y\nICONV f z\nICONV q zz\nICONV z qq\n" +
            "OCONV 6\nOCONV _dog_ doggy\nOCONV m n\nOCONV n m\nOCONV 𐐨 q\nOCONV 𐐨b r\nOCONV ﬀ s\nMAP 1\nMAP oö\n");
        File.WriteAllText(Path.Combine(hunspell, "en_US.dic"), "7\nthe\ndog\ncat\nfoto\nac\n𐐨c\nööö\n");
        process.StartInfo.Environment["XDG_DATA_DIRS"] = directory;
        return new(directory);
    }
}
