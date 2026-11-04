// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks shell-item parsing without displaying a dialog.</summary>
public sealed partial class WindowsFolderDialogParseTests
{
    /// <summary>The COM apartment-threaded initialization flag.</summary>
    private const uint ApartmentThreaded = 2;

    /// <summary>The native insufficient-system-resources error code.</summary>
    private const int InsufficientResources = 1450;

    /// <summary>The reason native Shell tests are skipped elsewhere.</summary>
    private const string WindowsRequired = "Resolving Shell items requires Windows.";

    /// <summary>Successful HRESULTs preserve the shell item.</summary>
    /// <param name="result">The native HRESULT.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task SuccessfulResultReturnsItem(int result)
    {
        var item = (nint)123;
        await Assert.That(HandleParseResult(result, item)).IsEqualTo(item);
    }

    /// <summary>File-not-found and path-not-found results are ignored.</summary>
    /// <param name="result">The native HRESULT.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(unchecked((int)0x80070002))]
    [Arguments(unchecked((int)0x80070003))]
    public async Task MissingItemReturnsZero(int result)
    {
        await Assert.That(HandleParseResult(result, 0)).IsEqualTo((nint)0);
    }

    /// <summary>Other failures are propagated with their original HRESULT.</summary>
    /// <param name="result">The native HRESULT.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(unchecked((int)0x80004005))]
    [Arguments(unchecked((int)0x80070005))]
    [Arguments(unchecked((int)0x80070057))]
    public async Task OtherFailuresArePropagated(int result)
    {
        TargetInvocationException? failure = null;
        try
        {
            _ = HandleParseResult(result, 0);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(result);
    }

    /// <summary>An otherwise unmapped Win32 HRESULT becomes a Win32Exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmappedWin32FailureUsesNativeErrorCode()
    {
        var failure = CaptureFailure(unchecked((int)0x800705AA));
        await Assert.That(failure).IsTypeOf<Win32Exception>();
        await Assert.That((failure as Win32Exception)?.NativeErrorCode).IsEqualTo(InsufficientResources);
    }

    /// <summary>Known argument and unknown COM errors retain their managed exception types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherFailuresUseTheMappedExceptionType()
    {
        await Assert.That(CaptureFailure(unchecked((int)0x80070057))).IsTypeOf<ArgumentException>();
        await Assert.That(CaptureFailure(unchecked((int)0x8004FFFF))).IsTypeOf<COMException>();
    }

    /// <summary>Null and empty hints do not require shell resolution.</summary>
    /// <param name="path">The hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task EmptyHintReturnsZero(string? path)
    {
        await Assert.That(ParseItem(path)).IsEqualTo((nint)0);
    }

    /// <summary>Windows resolves an existing directory and ignores a missing directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsResolvesExistingAndMissingDirectories()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        nint existing = 0;
        nint missing = 0;
        try
        {
            existing = ParseItem(Path.GetTempPath());
            missing = ParseItem(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        }
        finally
        {
            if (existing != 0)
            {
                _ = Marshal.Release(existing);
            }

            if (missing != 0)
            {
                _ = Marshal.Release(missing);
            }

            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(existing).IsNotEqualTo((nint)0);
        await Assert.That(missing).IsEqualTo((nint)0);
    }

    /// <summary>Windows reports an invalid path instead of treating it as missing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsPropagatesInvalidPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        TargetInvocationException? failure = null;
        nint item = 0;
        try
        {
            try
            {
                item = ParseItem(Path.Combine(Path.GetTempPath(), "invalid|name"));
            }
            catch (TargetInvocationException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            if (item != 0)
            {
                _ = Marshal.Release(item);
            }

            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(failure?.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(unchecked((int)0x80070057));
    }

    /// <summary>An invalid Shell parsing name propagates the Shell COM failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsPropagatesInvalidShellName()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRequired);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        TargetInvocationException? failure = null;
        nint item = 0;
        try
        {
            try
            {
                item = ParseItem("::invalid");
            }
            catch (TargetInvocationException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            if (item != 0)
            {
                _ = Marshal.Release(item);
            }

            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(failure?.InnerException).IsTypeOf<COMException>();
        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(unchecked((int)0x800401F3));
    }

    /// <summary>Invokes the HRESULT handling logic.</summary>
    /// <param name="result">The native HRESULT.</param>
    /// <param name="item">The native shell item.</param>
    /// <returns>The handled shell item.</returns>
    private static nint HandleParseResult(int result, nint item) => Invoke(nameof(HandleParseResult), [result, item]);

    /// <summary>Captures the exception returned through reflection.</summary>
    /// <param name="result">The native HRESULT.</param>
    /// <returns>The underlying exception, if any.</returns>
    private static Exception? CaptureFailure(int result)
    {
        try
        {
            _ = HandleParseResult(result, 0);
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException;
        }
    }

    /// <summary>Invokes shell-item parsing.</summary>
    /// <param name="path">The hint.</param>
    /// <returns>The shell item.</returns>
    private static nint ParseItem(string? path) => Invoke(nameof(ParseItem), [path]);

    /// <summary>Invokes an internal dialog method.</summary>
    /// <param name="name">The method name.</param>
    /// <param name="arguments">The method arguments.</param>
    /// <returns>The shell item.</returns>
    private static nint Invoke(string name, object?[] arguments)
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
        return (nint)type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, arguments)!;
    }

    /// <summary>COM apartment functions used by the native test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes COM for the current thread.</summary>
        /// <param name="reserved">Reserved; must be zero.</param>
        /// <param name="apartment">The apartment model.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial int CoInitializeEx(nint reserved, uint apartment);

        /// <summary>Balances a successful COM initialization.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial void CoUninitialize();
    }
}
