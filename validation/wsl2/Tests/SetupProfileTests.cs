// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using TUnit.Assertions;
using TUnit.Core;

/// <summary>Checks that a fresh testing machine receives the repository's selected SDK.</summary>
public sealed class SetupProfileTests
{
    /// <summary>Prevents an upstream SDK update from leaving the reproducible WSL profile behind.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ProfileSdkMatchesRepositorySelection()
    {
        var root = SetupScriptTests.FindRepository();
        using var repository = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "global.json")));
        using var profile = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "validation", "wsl2", "profile.json")));
        var selected = repository.RootElement.GetProperty("sdk").GetProperty("version").GetString();
        var installed = profile.RootElement.GetProperty("dotnet").GetProperty("sdk").GetProperty("version").GetString();

        await Assert.That(installed).IsEqualTo(selected);
    }
}
