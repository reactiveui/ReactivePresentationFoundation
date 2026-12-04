// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.RightsManagement;
using MS.Internal.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the parts of the msdrm layer that do not need the Windows service: error mapping, structures, status callbacks and right names.</summary>
public sealed class RightsManagementNativeTests
{
    /// <summary>The offset of the day field in the system time structure.</summary>
    private const int DayOffset = 6;

    /// <summary>The offset of the milliseconds field in the system time structure.</summary>
    private const int MillisecondsOffset = 14;

    /// <summary>The year of the test moment.</summary>
    private const int TestYear = 2026;

    /// <summary>The month of the test moment.</summary>
    private const int TestMonth = 12;

    /// <summary>The day of the test moment.</summary>
    private const int TestDay = 3;

    /// <summary>The milliseconds of the test moment.</summary>
    private const int TestMilliseconds = 7;

    /// <summary>A right value that the enumeration does not define.</summary>
    private const ContentRight UndefinedRight = (ContentRight)999;

    /// <summary>The length of the allocated test buffer.</summary>
    private const int BufferLength = 3;

    /// <summary>A success code does not throw.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorCodeZeroAndPositiveDoNotThrow()
    {
        DrmErrors.ThrowOnErrorCode(0);
        DrmErrors.ThrowOnErrorCode(DrmConstants.CompletedStatus);
        await Assert.That(DrmErrors.IsEndOfData(0)).IsFalse();
    }

    /// <summary>A defined failure code becomes a rights management exception with that code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinedFailureCodeMapsToException()
    {
        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(
            static () => DrmErrors.ThrowOnErrorCode((int)RightsManagementFailureCode.InvalidLicense));

        await Assert.That(failure.FailureCode).IsEqualTo(RightsManagementFailureCode.InvalidLicense);
        await Assert.That(failure.Message).IsNotEmpty();
    }

    /// <summary>A failure that the enumeration does not define becomes a generic exception that carries the system error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedFailureCodeMapsToGenericException()
    {
        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(static () => DrmErrors.ThrowOnErrorCode(unchecked((int)0x80070057)));

        await Assert.That(failure.InnerException).IsNotNull();
        await Assert.That(failure.InnerException!.HResult).IsEqualTo(unchecked((int)0x80070057));
    }

    /// <summary>The end of an enumeration is reported by two codes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndOfDataCodesAreRecognised()
    {
        await Assert.That(DrmErrors.IsEndOfData((int)RightsManagementFailureCode.NoMoreData)).IsTrue();
        await Assert.That(DrmErrors.IsEndOfData((int)RightsManagementFailureCode.QueryReportsNoResults)).IsTrue();
        await Assert.That(DrmErrors.IsEndOfData((int)RightsManagementFailureCode.InvalidLicense)).IsFalse();
    }

    /// <summary>Right names map to rights and back, in any case, and unknown names map to nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightNamesRoundTrip()
    {
        foreach (var right in Enum.GetValues<ContentRight>())
        {
            var name = DrmRightNames.GetStringFromRight(right);
            await Assert.That(DrmRightNames.GetRightFromString(name)).IsEqualTo(right);
            await Assert.That(DrmRightNames.GetRightFromString(name.ToLowerInvariant())).IsEqualTo(right);
        }

        await Assert.That(DrmRightNames.GetStringFromRight(ContentRight.ObjectModel)).IsEqualTo("OBJMODEL");
        await Assert.That(DrmRightNames.GetRightFromString("NOSUCHRIGHT")).IsNull();
        await Assert.That(static () => DrmRightNames.GetStringFromRight(UndefinedRight)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>The system time structure has the Windows layout and converts both ways.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemTimeHasWindowsLayoutAndConverts()
    {
        await Assert.That(Marshal.SizeOf<DrmSystemTime>()).IsEqualTo(DrmSystemTime.Size);
        var moment = new DateTime(TestYear, TestMonth, TestDay, 4, 5, 6, TestMilliseconds, DateTimeKind.Utc);
        var time = DrmSystemTime.FromDateTime(moment);
        await Assert.That(time.Year).IsEqualTo((ushort)TestYear);
        await Assert.That(time.GetDateTime(DateTime.MinValue)).IsEqualTo(moment);

        var bytes = new byte[DrmSystemTime.Size];
        MemoryMarshal.Write(bytes, in time);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(DayOffset))).IsEqualTo((ushort)TestDay);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(MillisecondsOffset))).IsEqualTo((ushort)TestMilliseconds);
        await Assert.That(DrmSystemTime.FromBytes(bytes).Month).IsEqualTo((ushort)TestMonth);
        await Assert.That(default(DrmSystemTime).GetDateTime(DateTime.MaxValue)).IsEqualTo(DateTime.MaxValue);
    }

    /// <summary>The completion status releases the waiting thread with the data of the operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionStatusReleasesTheWaiter()
    {
        using var handler = new DrmCallbackHandler();
        var text = Marshal.StringToHGlobalUni("certificate");
        try
        {
            await Assert.That(handler.OnStatus(1, 0, IntPtr.Zero, IntPtr.Zero)).IsEqualTo(0);
            await Assert.That(handler.OnStatus(1, DrmConstants.CompletedStatus, text, IntPtr.Zero)).IsEqualTo(0);
            handler.WaitForCompletion();
            await Assert.That(handler.CallbackData).IsEqualTo("certificate");
        }
        finally
        {
            Marshal.FreeHGlobal(text);
        }
    }

    /// <summary>A failure status is raised on the waiting thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureStatusIsRaisedOnTheWaiter()
    {
        using var handler = new DrmCallbackHandler();
        _ = handler.OnStatus(1, (int)RightsManagementFailureCode.ServerError, IntPtr.Zero, IntPtr.Zero);

        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(handler.WaitForCompletion);
        await Assert.That(failure.FailureCode).IsEqualTo(RightsManagementFailureCode.ServerError);
    }

    /// <summary>A context value refers to its handler until it is freed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextRoundTripsAHandler()
    {
        using var handler = new DrmCallbackHandler();
        var context = DrmCallbackHandler.CreateContext(handler);
        try
        {
            await Assert.That(ReferenceEquals(GCHandle.FromIntPtr(context).Target, handler)).IsTrue();
        }
        finally
        {
            DrmCallbackHandler.FreeContext(context);
            DrmCallbackHandler.FreeContext(IntPtr.Zero);
        }
    }

    /// <summary>Text buffers end at the first null character, and empty buffers are absent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBuffersEndAtTheNullCharacter()
    {
        await Assert.That(DrmText.FromBuffer(['a', 'b', '\0', 'c'])).IsEqualTo("ab");
        await Assert.That(DrmText.FromBufferOrNull(null)).IsNull();
        await Assert.That(DrmText.Allocate(0)).IsNull();
        await Assert.That(DrmText.Allocate(BufferLength)!.Length).IsEqualTo(BufferLength);
    }
}
