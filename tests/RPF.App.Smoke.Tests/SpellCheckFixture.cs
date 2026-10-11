// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text;

namespace RPF.App.Smoke.Tests;

/// <summary>Provides an isolated Hunspell dictionary to the Fedora spelling smoke test.</summary>
internal sealed class SpellCheckFixture : IDisposable
{
    /// <summary>The first related-character fixture value.</summary>
    private const char FirstRelated = '\u00c0';

    /// <summary>The last related-character fixture value.</summary>
    private const char LastRelated = '\u013f';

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
        File.WriteAllText(Path.Combine(hunspell, "en_US.aff"), CreateAffix());
        File.WriteAllText(Path.Combine(hunspell, "en_US.dic"), "8\nthe\ndog\ncat\nfoto\nac\n𐐨c\nööö\nxxxxx/X\n");
        process.StartInfo.Environment["XDG_DATA_DIRS"] = directory;
        return new(directory);
    }

    /// <summary>Creates the dictionary rules, including an expensive related-character group.</summary>
    /// <returns>The affix file contents.</returns>
    private static string CreateAffix()
    {
        var text = new StringBuilder(
            "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzxjq\nICONV 7\nICONV _ph f\nICONV _doggy_ dog\n" +
            "ICONV a x\nICONV ab y\nICONV f z\nICONV q zz\nICONV z qq\n" +
            "OCONV 6\nOCONV _dog_ doggy\nOCONV m n\nOCONV n m\nOCONV 𐐨 q\nOCONV 𐐨b r\nOCONV ﬀ s\n" +
            "SFX X Y 1\nSFX X 0 z .\nMAP 2\nMAP oö\nMAP x");
        for (var value = (int)FirstRelated; value <= LastRelated; value++)
        {
            _ = text.Append((char)value);
        }

        return text.ToString();
    }
}
