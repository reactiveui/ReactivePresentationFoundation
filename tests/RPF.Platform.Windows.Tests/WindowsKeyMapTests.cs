// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks virtual-key translation and the HTML clipboard envelope, which need no Windows APIs.</summary>
public class WindowsKeyMapTests
{
    /// <summary>The scan code and flags for a key whose virtual code is already specific.</summary>
    private const int NoFlags = 0;

    /// <summary>The number of digits in each offset of the CF_HTML header.</summary>
    private const int OffsetDigits = 10;

    /// <summary>Virtual keys that map one-to-one resolve to the host key.</summary>
    /// <param name="virtualKey">The virtual-key code.</param>
    /// <param name="expected">The expected host key code.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(0x41U, (uint)HostKey.A)]
    [Arguments(0x5AU, (uint)HostKey.Z)]
    [Arguments(0x30U, (uint)HostKey.Digit0)]
    [Arguments(0x39U, (uint)HostKey.Digit9)]
    [Arguments(0x08U, (uint)HostKey.Backspace)]
    [Arguments(0x0DU, (uint)HostKey.Enter)]
    [Arguments(0x25U, (uint)HostKey.Left)]
    [Arguments(0xA0U, (uint)HostKey.LeftShift)]
    [Arguments(0xA3U, (uint)HostKey.RightControl)]
    [Arguments(0x5CU, (uint)HostKey.RightSuper)]
    [Arguments(0x60U, (uint)HostKey.NumPad0)]
    [Arguments(0x69U, (uint)HostKey.NumPad9)]
    [Arguments(0x6BU, (uint)HostKey.NumPadAdd)]
    [Arguments(0x6EU, (uint)HostKey.NumPadDecimal)]
    [Arguments(0x70U, (uint)HostKey.None)]
    public async Task VirtualKeyMapsToHostKey(uint virtualKey, uint expected)
    {
        await Assert.That((uint)WindowsKeyMap.Map(virtualKey, NoFlags)).IsEqualTo(expected);
    }

    /// <summary>The CF_HTML envelope records byte offsets that point at the fragment.</summary>
    /// <param name="fragment">The fragment text.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("<b>hi</b>")]
    [Arguments("héllo")]
    public async Task HtmlEnvelopeOffsetsPointAtTheFragment(string fragment)
    {
        var envelope = WindowsClipboard.HtmlEnvelope(fragment);
        var text = Encoding.UTF8.GetString(envelope);
        const string StartMarker = "StartFragment:";
        const string EndMarker = "EndFragment:";
        var start = int.Parse(text.AsSpan(text.IndexOf(StartMarker, StringComparison.Ordinal) + StartMarker.Length, OffsetDigits), System.Globalization.CultureInfo.InvariantCulture);
        var end = int.Parse(text.AsSpan(text.IndexOf(EndMarker, StringComparison.Ordinal) + EndMarker.Length, OffsetDigits), System.Globalization.CultureInfo.InvariantCulture);

        await Assert.That(Encoding.UTF8.GetString(envelope.AsSpan(start, end - start))).IsEqualTo(fragment);
        await Assert.That(WindowsClipboard.HtmlFragment(envelope)).IsEqualTo(fragment);
    }
}
