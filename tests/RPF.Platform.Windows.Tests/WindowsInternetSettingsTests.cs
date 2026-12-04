// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the parts of the Internet settings provider that need no Windows APIs.</summary>
[NotInParallel]
public sealed class WindowsInternetSettingsTests
{
    /// <summary>The user agent text.</summary>
    private const string Agent = "Agent";

    /// <summary>The value of INTERNET_COOKIE_EVALUATE_P3P.</summary>
    private const uint EvaluateP3p = 0x40;

    /// <summary>The value of COOKIE_STATE_REJECT.</summary>
    private const uint StateReject = 5;

    /// <summary>The value of ERROR_NO_MORE_ITEMS.</summary>
    private const int NoMoreItems = 259;

    /// <summary>The value of E_OUTOFMEMORY.</summary>
    private const int OutOfMemory = unchecked((int)0x8007000E);

    /// <summary>The length that includes the terminator of the user agent text.</summary>
    private const uint AgentWithTerminator = 6;

    /// <summary>The user agent text is read up to the terminator that urlmon wrote.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserAgentStopsAtTheTerminator() =>
        await Assert.That(WindowsInternetSettings.DecodeUserAgent("Agent\0garbage"u8, AgentWithTerminator)).IsEqualTo(Agent);

    /// <summary>A reported length that is longer than the buffer is clamped to the buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserAgentLengthIsClamped() =>
        await Assert.That(WindowsInternetSettings.DecodeUserAgent("Agent"u8, uint.MaxValue)).IsEqualTo(Agent);

    /// <summary>The unsigned constants match the values of the Windows headers.</summary>
    /// <param name="actual">The constant of the provider.</param>
    /// <param name="expected">The value in the Windows headers.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowsInternetSettings.EvaluateP3p, EvaluateP3p)]
    [Arguments(WindowsInternetSettings.CookieStateReject, StateReject)]
    public async Task UnsignedConstantsMatchTheWindowsHeaders(uint actual, uint expected) => await Assert.That(actual).IsEqualTo(expected);

    /// <summary>The signed constants match the values of the Windows headers.</summary>
    /// <param name="actual">The constant of the provider.</param>
    /// <param name="expected">The value in the Windows headers.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowsInternetSettings.ErrorNoMoreItems, NoMoreItems)]
    [Arguments(WindowsInternetSettings.OutOfMemory, OutOfMemory)]
    public async Task SignedConstantsMatchTheWindowsHeaders(int actual, int expected) => await Assert.That(actual).IsEqualTo(expected);

    /// <summary>Installing registers the provider for the framework.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InstallRegistersTheProvider()
    {
        var previous = InternetSettings.Provider;
        try
        {
            WindowsInternetSettings.Install();
            await Assert.That(InternetSettings.Provider).IsTypeOf<WindowsInternetSettings>();
        }
        finally
        {
            InternetSettings.Provider = previous;
        }
    }
}
