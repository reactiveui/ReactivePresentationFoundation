// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CustomPlaceConfigurationOracle;

/// <summary>Observes Shell namespace paths during WPF custom-place configuration.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks whether WPF reaches the fake dialog with a namespace Shell item.</summary>
    /// <param name="input">The namespace parsing name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}")]
    [Arguments("::{645FF040-5081-101B-9F08-00AA002F954E}")]
    public async Task ShellNamespaceReachesAddPlace(string input)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/ShellNamespaceReachesAddPlace";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var observed = await ObserveBoundary(input);
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"input={input}; calls={observed.Calls}; error={observed.Error?.GetType().FullName}; hresult={observed.Error?.HResult:X8}");
        await Assert.That(observed.Calls.Contains("|place:", StringComparison.Ordinal)).IsTrue();
    }
}
