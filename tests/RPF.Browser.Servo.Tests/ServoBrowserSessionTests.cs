// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Checks managed validation and the real Servo adapter ABI boundary.</summary>
public sealed class ServoBrowserSessionTests
{
    /// <summary>The native status for an invalid argument.</summary>
    private const int InvalidArgumentStatus = -1;

    /// <summary>The native status for an invalid handle.</summary>
    private const int InvalidHandleStatus = -4;

    /// <summary>The published native ABI version.</summary>
    private const uint AbiVersion = 1;

    /// <summary>The published native event packet size.</summary>
    private const uint EventPacketSize = 32;

    /// <summary>The maximum supported viewport dimension.</summary>
    private const int ViewportMaximum = 4096;

    /// <summary>The external engine filename used by path validation tests.</summary>
    private const string EngineLibraryFileName = "servo-engine.dll";

    /// <summary>An absolute engine path used by validation tests.</summary>
    private static readonly string AbsoluteEnginePath = Path.GetFullPath(EngineLibraryFileName);

    /// <summary>An absolute engine path containing a NUL character.</summary>
    private static readonly string NulEnginePath = $"{Path.GetPathRoot(AbsoluteEnginePath)!}{EngineLibraryFileName}\0bad";

    /// <summary>A unique path that does not identify an installed engine.</summary>
    private static readonly string MissingEnginePath = Path.Combine(Path.GetTempPath(), $"missing-servo-engine-{Guid.NewGuid():N}.dll");

    /// <summary>Verifies the native adapter exports the published ABI version and event size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeAbiReportsVersionAndEventSize()
    {
        await Assert.That(NativeMethods.AbiVersion()).IsEqualTo(AbiVersion);
        await Assert.That(NativeMethods.EventSize()).IsEqualTo(EventPacketSize);
        int nativeEventSize;
        unsafe
        {
            nativeEventSize = sizeof(NativeEvent);
        }

        await Assert.That(nativeEventSize).IsEqualTo((int)EventPacketSize);
    }

    /// <summary>Verifies constructor path validation happens before native initialization.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorRejectsInvalidPaths()
    {
        await Assert.That(static () => new ServoBrowserSession(null!, 1, 1)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ServoBrowserSession(string.Empty, 1, 1)).Throws<ArgumentException>();
        await Assert.That(static () => new ServoBrowserSession(EngineLibraryFileName, 1, 1)).Throws<ArgumentException>();
        await Assert.That(static () => new ServoBrowserSession(NulEnginePath, 1, 1)).Throws<ArgumentException>();
    }

    /// <summary>Verifies dimensions outside the supported range are rejected before native initialization.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorRejectsOutOfRangeDimensions()
    {
        await Assert.That(static () => new ServoBrowserSession(AbsoluteEnginePath, 0, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new ServoBrowserSession(AbsoluteEnginePath, 1, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new ServoBrowserSession(AbsoluteEnginePath, ViewportMaximum + 1, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new ServoBrowserSession(AbsoluteEnginePath, 1, ViewportMaximum + 1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies an absent engine library is reported without creating an engine session.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorReportsMissingEngineLibrary()
    {
        await Assert.That(static () => new ServoBrowserSession(MissingEnginePath, 1, 1)).Throws<DllNotFoundException>();
    }

    /// <summary>Verifies native operations reject an invalid handle using the documented status.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeCallsRejectInvalidHandle()
    {
        var url = new byte[] { (byte)'h' };
        int loadStatus;
        unsafe
        {
            fixed (byte* urlPointer = url)
            {
                loadStatus = NativeMethods.Load(0, urlPointer, (nuint)url.Length);
            }
        }

        var pumpStatus = NativeMethods.Pump(0);
        var closeStatus = NativeMethods.Close(0);
        var eventStatus = NativeMethods.NextEvent(0, AbiVersion, EventPacketSize, out _);
        await Assert.That(pumpStatus).IsEqualTo(InvalidHandleStatus);
        await Assert.That(closeStatus).IsEqualTo(InvalidHandleStatus);
        await Assert.That(loadStatus).IsEqualTo(InvalidHandleStatus);
        await Assert.That(eventStatus).IsEqualTo(InvalidHandleStatus);
    }

    /// <summary>Verifies native open rejects malformed UTF-8 and clears the output handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeOpenRejectsMalformedUtf8AndClearsHandle()
    {
        var path = new byte[] { 0xC3, 0x28 };
        ulong handle = ulong.MaxValue;
        int status;
        unsafe
        {
            fixed (byte* pathPointer = path)
            {
                status = NativeMethods.Open(pathPointer, (nuint)path.Length, 1, 1, out handle);
            }
        }

        await Assert.That(status).IsEqualTo(InvalidArgumentStatus);
        await Assert.That(handle).IsEqualTo(0UL);
    }

    /// <summary>Verifies native open rejects embedded NUL bytes and zero-sized viewports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeOpenRejectsNulPathAndZeroDimension()
    {
        var nulPath = new byte[] { (byte)'a', 0, (byte)'b' };
        var validPath = System.Text.Encoding.UTF8.GetBytes(AbsoluteEnginePath);
        ulong handle = ulong.MaxValue;
        int nulStatus;
        int dimensionStatus;
        unsafe
        {
            fixed (byte* nulPathPointer = nulPath)
            {
                fixed (byte* validPathPointer = validPath)
                {
                    nulStatus = NativeMethods.Open(nulPathPointer, (nuint)nulPath.Length, 1, 1, out handle);

                    handle = ulong.MaxValue;
                    dimensionStatus = NativeMethods.Open(validPathPointer, (nuint)validPath.Length, 0, 1, out handle);
                }
            }
        }

        await Assert.That(nulStatus).IsEqualTo(InvalidArgumentStatus);
        await Assert.That(dimensionStatus).IsEqualTo(InvalidArgumentStatus);
        await Assert.That(handle).IsEqualTo(0UL);
    }

    /// <summary>Verifies native error text remains UTF-8 and is NUL-terminated within a short buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeLastErrorReturnsBoundedNulTerminatedUtf8()
    {
        var malformedPath = new byte[] { 0xC3, 0x28 };
        nuint required;
        nuint actual;
        var shortBuffer = new byte[2];
        byte[] fullBuffer;
        unsafe
        {
            fixed (byte* pathPointer = malformedPath)
            {
                _ = NativeMethods.Open(pathPointer, (nuint)malformedPath.Length, 1, 1, out _);
            }

            required = NativeMethods.LastError(null, 0);
            fixed (byte* errorPointer = shortBuffer)
            {
                actual = NativeMethods.LastError(errorPointer, (nuint)shortBuffer.Length);
            }

            fullBuffer = new byte[(int)required];
            fixed (byte* errorPointer = fullBuffer)
            {
                _ = NativeMethods.LastError(errorPointer, required);
            }
        }

        await Assert.That(actual).IsEqualTo(required);
        await Assert.That(shortBuffer[^1]).IsEqualTo((byte)0);
        await Assert.That(fullBuffer[^1]).IsEqualTo((byte)0);
        await Assert.That(System.Text.Encoding.UTF8.GetString(fullBuffer, 0, fullBuffer.Length - 1)).Contains("UTF-8");
    }
}
