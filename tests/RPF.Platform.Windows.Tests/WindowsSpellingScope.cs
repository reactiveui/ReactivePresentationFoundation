// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Spelling;

namespace RPF.Platform.Windows.Tests;

/// <summary>A fake Windows spell checking service, a backend over it, and the temporary folder of its dictionaries.</summary>
internal sealed class WindowsSpellingScope : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="WindowsSpellingScope"/> class.</summary>
    /// <param name="languages">The languages the fake service supports.</param>
    internal WindowsSpellingScope(params string[] languages)
    {
        Directory = Path.Combine(Path.GetTempPath(), $"spell-windows-{Guid.NewGuid():N}");
        Factory = new(languages);
        Backend = new(Factory, Directory);
    }

    /// <summary>Gets the folder of the dictionary files.</summary>
    internal string Directory { get; }

    /// <summary>Gets the fake service.</summary>
    internal FakeSpellCheckerFactory Factory { get; }

    /// <summary>Gets the backend.</summary>
    internal WindowsSpellCheckBackend Backend { get; }

    /// <summary>Gets the latest speller of the first language, which is created first when there is none.</summary>
    internal FakeSpellChecker Checker
    {
        get
        {
            _ = Backend.CanCheck(Factory.Languages[0]);
            return Factory.Checkers[Factory.Languages[0]];
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Backend.Dispose();
        if (System.IO.Directory.Exists(Directory))
        {
            System.IO.Directory.Delete(Directory, true);
        }
    }
}
