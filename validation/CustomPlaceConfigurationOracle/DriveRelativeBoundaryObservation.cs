// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CustomPlaceConfigurationOracle;

/// <summary>Records drive-relative parsing boundaries on the current Windows host.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Observes previously untested colon path forms in an isolated process.</summary>
    /// <param name="input">The supplied custom place.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments("C:first/child")]
    [Arguments("C:first\\child")]
    [Arguments("C:first\0ignored")]
    [Arguments("1:first")]
    [Arguments("é:first")]
    [Arguments("C:first:child")]
    [Arguments("+:first")]
    [Arguments("@:first")]
    [Arguments("_:first")]
    [Arguments(":first")]
    [Arguments("11:first")]
    [Arguments("éé:first")]
    [Arguments("😀:first")]
    [Arguments(":")]
    [Arguments(":/first")]
    [Arguments(":\\first")]
    [Arguments("1:")]
    [Arguments("1:/first")]
    [Arguments("1:\\first")]
    [Arguments("é:")]
    [Arguments("é:/first")]
    [Arguments("aé:first")]
    [Arguments("éa:first")]
    [Arguments("a_:first")]
    [Arguments("a$:first")]
    [Arguments("_a:first")]
    [Arguments("ab:first")]
    [Arguments("1a:first")]
    [Arguments("+a:first")]
    [Arguments("a-:first")]
    [Arguments(".a:first")]
    public async Task DriveRelativeBoundaryObservation(string input)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/DriveRelativeBoundaryObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var observed = await ObserveBoundary(input);
        var displayInput = input.Replace("\0", "\\0", StringComparison.Ordinal);
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"input={displayInput}; firstPath={_firstPlacePath}; calls={observed.Calls}");
        await TestContext.Current.OutputWriter.WriteLineAsync($"error={observed.Error?.GetType().FullName}; hresult={observed.Error?.HResult:X8}");
        await AssertBoundaryObservation(input, observed);
    }

    /// <summary>Runs the fake dialog on a Windows apartment thread.</summary>
    /// <param name="input">The supplied place.</param>
    /// <returns>The calls and exception.</returns>
    private static async Task<(string Calls, Exception? Error)> ObserveBoundary(string input)
    {
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Exception? error = null;
                var calls = Observe(LiteralInputMode, observeFailure: exception => error = exception, desktopName: input);
                completion.SetResult((calls, error));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Checks the observed host result and ordering.</summary>
    /// <param name="input">The supplied place.</param>
    /// <param name="observed">The captured calls and exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBoundaryObservation(string input, (string Calls, Exception? Error) observed)
    {
        if (input is "11:first" or "ab:first" or "1a:first" or "+a:first" or "a-:first" or ".a:first")
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(_firstPlacePath).IsEqualTo(input);
            await Assert.That(observed.Calls).IsEqualTo($"title|name|options|place:{input}:0|place:second:0");
        }
        else
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
    }
}
