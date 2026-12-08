// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks cancellation during folder-name environment expansion.</summary>
public sealed class FolderNameExpansionCancellationTests
{
    /// <summary>A plain name is preserved on each supported operating system.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PlainNameIsPreserved()
    {
        const string Name = "ordinary folder";
        await Assert.That(Expander()(Name, static () => false)).IsEqualTo(Name);
    }

    /// <summary>Known tokens expand while unknown tokens remain literal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownAndUnknownTokensKeepTheirExistingBehavior()
    {
        var variable = $"RPF_FOLDER_EXPANSION_{Guid.NewGuid():N}";
        var unknown = $"{variable}_UNKNOWN";
        Environment.SetEnvironmentVariable(variable, "known-folder");
        try
        {
            var expand = Expander();
            await Assert.That(expand($"%{variable}%", static () => false)).IsEqualTo("known-folder");
            await Assert.That(expand($"%{unknown}%", static () => false)).IsEqualTo($"%{unknown}%");
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    /// <summary>A plain Unix name remains cancellable at each existing checkpoint.</summary>
    /// <param name="cancelAt">The cancellation callback invocation that ends the operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task PlainNameObservesCancellation(int cancelAt)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix expansion has an additional cancellation checkpoint.");
            return;
        }

        var checks = 0;
        var expand = Expander();
        await Assert.That(() => expand("ordinary folder", () =>
        {
            checks++;
            return checks == cancelAt;
        })).Throws<OperationCanceledException>();
        await Assert.That(checks).IsEqualTo(cancelAt);
    }

    /// <summary>Plain names and empty input retain their values after all cancellation checks.</summary>
    /// <param name="name">The name without a percent token.</param>
    /// <param name="expectedChecks">The Unix cancellation checkpoints for this input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ordinary folder", 3)]
    [Arguments("", 2)]
    public async Task PlainNameRetainsValueAndChecks(string name, int expectedChecks)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix expansion has an additional cancellation checkpoint.");
            return;
        }

        var checks = 0;
        var expanded = Expander()(name, () =>
        {
            checks++;
            return false;
        });
        await Assert.That(expanded).IsEqualTo(name);
        await Assert.That(checks).IsEqualTo(expectedChecks);
    }

    /// <summary>Finds the production expansion method without changing its visibility.</summary>
    /// <returns>The expansion delegate.</returns>
    private static Func<string, Func<bool>, string> Expander() =>
        typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.FolderDialogNameSyntax", throwOnError: true)!
            .GetMethod("ExpandEnvironmentVariablesCancellable", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<string, Func<bool>, string>>();
}
