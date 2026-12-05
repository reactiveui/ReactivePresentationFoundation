// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the OLE clipboard over a fake <c>OleSetClipboard</c> family: placing, reading, flushing, clearing, ownership and the retries.</summary>
public sealed class OleClipboardTests
{
    /// <summary>The number of attempts the clipboard makes before it gives up: the first one and the retries.</summary>
    private const int Attempts = OleClipboard.RetryCount + 1;

    /// <summary>A failure count that is below the number of retries.</summary>
    private const int FewFailures = 3;

    /// <summary>A failure count that no number of retries survives.</summary>
    private const int EndlessFailures = 1000;

    /// <summary>The name of a format that has no standard id.</summary>
    private const string CustomFormat = "Custom";

    /// <summary>Records that are placed come back through the reader of the clipboard, text once, and the file list in the host's encoding.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PlacedRecordsAreReadBack()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        List<(string Name, byte[] Data)> records =
        [
            (DataFormats.UnicodeText, "h\u00e9llo"u8.ToArray()),
            (DataFormats.FileDrop, "C:\\a.txt\0C:\\b.txt\0"u8.ToArray()),
            (CustomFormat, "abc"u8.ToArray()),
        ];

        var placed = clipboard.Set(records, persist: false);
        var read = clipboard.Get(out var result);

        await Assert.That(placed).IsEqualTo(OleConstants.Ok);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.SetCalls).IsEqualTo(1);
        await Assert.That(api.FlushCalls).IsEqualTo(0);
        await Assert.That(read).IsNotNull();
        await Assert.That(read!.ConvertAll(static record => record.Name)).IsEquivalentTo([DataFormats.UnicodeText, DataFormats.FileDrop, CustomFormat]);
        await Assert.That(read.Find(static record => record.Name == DataFormats.FileDrop).Data).IsEquivalentTo("C:\\a.txt\0C:\\b.txt\0"u8.ToArray());
        await Assert.That(read.Find(static record => record.Name == CustomFormat).Data).IsEquivalentTo("abc"u8.ToArray());
    }

    /// <summary>The data that was placed is current until it is flushed or replaced, as <c>OleIsCurrentClipboard</c> answers.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task OwnershipFollowsOleIsCurrentClipboard()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        var before = clipboard.IsCurrent();

        _ = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);
        var afterSet = clipboard.IsCurrent();
        _ = api.SetClipboard(0);
        var afterOtherProcess = clipboard.IsCurrent();

        await Assert.That(before).IsFalse();
        await Assert.That(afterSet).IsTrue();
        await Assert.That(afterOtherProcess).IsFalse();
    }

    /// <summary>Placing data that must persist renders the formats at once and leaves no data object of this process on the clipboard.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PersistedDataIsFlushed()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);

        var result = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: true);

        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.FlushCalls).IsEqualTo(1);
        await Assert.That(clipboard.IsCurrent()).IsFalse();
    }

    /// <summary>Flushing renders the data that is on the clipboard.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FlushRendersTheClipboard()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        _ = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        var result = clipboard.Flush();

        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.FlushCalls).IsEqualTo(1);
        await Assert.That(clipboard.IsCurrent()).IsFalse();
    }

    /// <summary>Clearing places no data object, as <c>OleSetClipboard(NULL)</c>, and reading an empty clipboard returns nothing.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClearEmptiesTheClipboard()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        _ = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        var cleared = clipboard.Clear();
        var read = clipboard.Get(out var result);

        await Assert.That(cleared).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.Content).IsEqualTo((nint)0);
        await Assert.That(clipboard.IsCurrent()).IsFalse();
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(read).IsNull();
    }

    /// <summary>A clipboard that another process holds is tried again after the delay WPF uses, and the call succeeds once it is free.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BusyClipboardIsRetried()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new() { CannotOpenFailures = FewFailures };
        using OleClipboard clipboard = new(api, services);

        var result = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.SetCalls).IsEqualTo(FewFailures + 1);
        await Assert.That(api.Delays).IsEquivalentTo([OleClipboard.RetryDelayMilliseconds, OleClipboard.RetryDelayMilliseconds, OleClipboard.RetryDelayMilliseconds]);
        await Assert.That(clipboard.IsCurrent()).IsTrue();
    }

    /// <summary>Any failed result is retried, not only the one for a clipboard another process holds open, as the shared clipboard code of WPF retries.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AnyFailedResultIsRetried()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new() { CannotOpenFailures = FewFailures, FailureResult = OleConstants.Unexpected };
        using OleClipboard clipboard = new(api, services);

        var result = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.SetCalls).IsEqualTo(FewFailures + 1);
        await Assert.That(api.Delays.Count).IsEqualTo(FewFailures);
    }

    /// <summary>A clipboard that stays busy fails with its error after the retries, and the data object that was not placed is released.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EndlessBusyClipboardFails()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new() { CannotOpenFailures = EndlessFailures };
        using OleClipboard clipboard = new(api, services);

        var result = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        await Assert.That(result).IsEqualTo(OleConstants.ClipboardCannotOpen);
        await Assert.That(api.SetCalls).IsEqualTo(Attempts);
        await Assert.That(api.Delays.Count).IsEqualTo(OleClipboard.RetryCount);
        await Assert.That(clipboard.IsCurrent()).IsFalse();
    }

    /// <summary>Reading and flushing are retried like placing.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReadAndFlushAreRetried()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        _ = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        api.CannotOpenFailures = FewFailures;
        var read = clipboard.Get(out var readResult);
        api.CannotOpenFailures = FewFailures;
        var flushed = clipboard.Flush();

        await Assert.That(read).IsNotNull();
        await Assert.That(readResult).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.GetCalls).IsEqualTo(FewFailures + 1);
        await Assert.That(flushed).IsEqualTo(OleConstants.Ok);
        await Assert.That(api.FlushCalls).IsEqualTo(FewFailures + 1);
    }

    /// <summary>The OLE clipboard only offers each format once and drops the ANSI and OEM text that Windows derives from Unicode text.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DerivedTextFormatsAreNotReadTwice()
    {
        FakeOleServices services = new();
        FakeOleClipboardApi api = new();
        using OleClipboard clipboard = new(api, services);
        _ = clipboard.Set([(DataFormats.UnicodeText, "a"u8.ToArray())], persist: false);

        var read = clipboard.Get(out _);

        await Assert.That(read!.ConvertAll(static record => record.Name)).IsEquivalentTo([DataFormats.UnicodeText]);
    }
}
