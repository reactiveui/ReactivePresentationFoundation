// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Checks dialog payloads and the native adapter boundary.</summary>
public sealed class ServoDialogInteropTests
{
    /// <summary>The status for an unregistered native handle.</summary>
    private const int InvalidHandleStatus = -4;

    /// <summary>Verifies JSON preserves Unicode, NUL, and the prompt default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseDialogPreservesPromptPayload()
    {
        var request = ServoBrowserSession.ParseDialog("""{"kind":3,"message":"héllo\u0000世界😀","defaultValue":""}"""u8.ToArray());
        await Assert.That(request.Kind).IsEqualTo(RPF.Presentation.BrowserDialogKind.Prompt);
        await Assert.That(request.Message).IsEqualTo("héllo\0世界😀");
        await Assert.That(request.DefaultValue).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies unknown dialog kinds are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseDialogRejectsUnknownKind()
    {
        var bytes = """{"kind":4,"message":"","defaultValue":""}"""u8.ToArray();
        await Assert.That(() => ServoBrowserSession.ParseDialog(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Verifies native dialog operations reject an unregistered handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogExportsRejectInvalidHandle()
    {
        int next;
        int respond;
        unsafe
        {
            next = NativeMethods.DialogNext(0, out _, null, 0, out _);
            respond = NativeMethods.DialogRespond(0, 1, 0, null, 0);
        }

        await Assert.That(NativeMethods.DialogEnable(0, 1)).IsEqualTo(InvalidHandleStatus);
        await Assert.That(next).IsEqualTo(InvalidHandleStatus);
        await Assert.That(respond).IsEqualTo(InvalidHandleStatus);
    }
}
