// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks COM apartment handling before a Windows folder picker is shown.</summary>
public sealed partial class WindowsFolderDialogApartmentTests
{
    /// <summary>The COM apartment-threaded initialization flag.</summary>
    private const uint ApartmentThreaded = 2;

    /// <summary>The native type of the main single-threaded apartment.</summary>
    private const int MainSingleThreadedApartment = 3;

    /// <summary>An existing apartment is retained and only successful initialization is balanced.</summary>
    /// <param name="apartmentState">The calling thread's apartment.</param>
    /// <param name="expectedBalance">Whether RPF must balance its initialization.</param>
    /// <param name="expectedApartment">The native apartment type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ApartmentState.MTA, false, 1)]
    [Arguments(ApartmentState.STA, true, 0)]
    public async Task ExistingApartmentIsPreserved(ApartmentState apartmentState, bool expectedBalance, int expectedApartment)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Windows Shell dialogs require Windows.");
            return;
        }

        var completion = new TaskCompletionSource<
            (int Initialize, int BeforeResult, int BeforeApartment, bool? Balance, Exception? Failure, int ApartmentResult, int Apartment)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var initialized = NativeMethods.CoInitializeEx(0, apartmentState == ApartmentState.STA ? ApartmentThreaded : 0U);
            var beforeResult = NativeMethods.CoGetApartmentType(out var beforeApartment, out _);
            bool? balance = null;
            Exception? failure = null;
            try
            {
                var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
                balance = (bool)type.GetMethod("InitializeApartment", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null)!;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                if (balance == true)
                {
                    NativeMethods.CoUninitialize();
                }

                var apartmentResult = NativeMethods.CoGetApartmentType(out var apartment, out _);
                if (initialized >= 0)
                {
                    NativeMethods.CoUninitialize();
                }

                completion.SetResult((initialized, beforeResult, beforeApartment, balance, failure, apartmentResult, apartment));
            }
        });
        thread.SetApartmentState(apartmentState);
        thread.Start();

        var result = await completion.Task;
        await Assert.That(result.Initialize).IsGreaterThanOrEqualTo(0);
        await Assert.That(result.BeforeResult).IsEqualTo(0);
        await Assert.That(result.BeforeApartment == expectedApartment ||
            (apartmentState == ApartmentState.STA && result.BeforeApartment == MainSingleThreadedApartment)).IsTrue();
        await Assert.That(result.Failure).IsNull();
        await Assert.That(result.Balance).IsEqualTo(expectedBalance);
        await Assert.That(result.ApartmentResult).IsEqualTo(0);
        await Assert.That(result.Apartment).IsEqualTo(result.BeforeApartment);
    }

    /// <summary>Native COM apartment operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes COM for the calling thread.</summary>
        /// <param name="reserved">Reserved and zero.</param>
        /// <param name="flags">The apartment flags.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial int CoInitializeEx(nint reserved, uint flags);

        /// <summary>Gets the calling thread's COM apartment.</summary>
        /// <param name="apartment">The apartment type.</param>
        /// <param name="qualifier">The apartment qualifier.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial int CoGetApartmentType(out int apartment, out int qualifier);

        /// <summary>Balances a successful initialization.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial void CoUninitialize();
    }
}
