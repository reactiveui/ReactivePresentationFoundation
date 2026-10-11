// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary notification source reads and final publication against native WPF.</summary>
/// <remarks>
/// The complete traces and independent source-write observations originate from the isolated
/// getter-notify native oracle. The positive cases retain all of that oracle's assertions.
/// Its 80 residual strict differences remain outside this fixture: 36 getter exception-policy
/// cases, 36 source-write read-count cases, six target-driven nested notifications and two
/// PropertyChanged nested notifications. Source-write publication checks do not claim matching
/// source read counts. This fixture does not establish complete binding or WPF parity.
/// </remarks>
[NotInParallel]
public sealed partial class BindingSourceTransferDirtyParityNotificationTests
{
    /// <summary>The initial source value.</summary>
    private const string FirstSourceValue = "first";

    /// <summary>The value published by a genuine source notification.</summary>
    private const string ChangedSourceValue = "changed";

    /// <summary>The proposed target edit.</summary>
    private const string EditedValue = "edited";

    /// <summary>Runs native WPF on an STA while RPF runs on the caller thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The captured result.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action()); }
            catch (Exception exception) { completion.SetException(exception); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Invokes application code during source-to-target conversion.</summary>
    /// <param name="callback">The application callback.</param>
    private sealed class Converter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callback();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }
}
