// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RPF.Media;
using RPF.Media.Rust;
using RPF.Presentation;
using RPF.Viewport.Rust;

namespace RPF.Sdk.Provider.AtomicRegistration.Probe;

/// <summary>Checks actual concurrent public registry replacement without timing sleeps or private state.</summary>
internal static class Program
{
    /// <summary>The bounded synchronization and actual owner-thread Join deadline.</summary>
    private const int DeadlineSeconds = 10;

    /// <summary>Runs atomic mode, or an explicit probe-only legacy read/write negative control in a fresh process.</summary>
    /// <param name="args">No arguments, or the legacy-control selector.</param>
    /// <returns>Zero only if all actual registry requirements pass.</returns>
    private static int Main(string[] args)
    {
        try
        {
            var legacy = args.Length == 1 && args[0] == "legacy-control";
            if (args.Length != 0 && !legacy)
            {
                throw new ArgumentException("Usage: no arguments, or legacy-control.");
            }

            var media = Exercise<IMediaProvider>(
                static () => new RustMediaProvider(),
                static () => MediaServices.Provider,
                static value => MediaServices.Provider = value,
                MediaServices.CompareExchangeProvider,
                static value => ((RustMediaProvider)value).DisposeAsync(),
                static value => ((RustMediaProvider)value).ActiveNativeClientThreads,
                legacy);
            var viewport = Exercise<IViewportFrameProvider>(
                static () => new RustViewportProvider(),
                static () => ViewportServices.Provider,
                static value => ViewportServices.Provider = value,
                ViewportServices.CompareExchangeProvider,
                static value => ((RustViewportProvider)value).DisposeAsync(),
                static value => ((RustViewportProvider)value).ActiveNativeClientThreads,
                legacy);
            Emit(new JsonObject
            {
                ["mode"] = legacy ? "explicit-probe-legacy-control" : "actual-service-compare-exchange",
                [nameof(media)] = media,
                [nameof(viewport)] = viewport,
            });
            return Passed(media) && Passed(viewport) ? 0 : 1;
        }
        catch (Exception exception)
        {
            using var stream = Console.OpenStandardError();
            stream.Write(Encoding.UTF8.GetBytes(exception.ToString() + Environment.NewLine));
            stream.Flush();
            return 1;
        }
    }

    /// <summary>Checks uncontended ownership and deterministically interleaved replacement at both owner mutation boundaries.</summary>
    /// <typeparam name="TProvider">The actual public provider interface.</typeparam>
    /// <param name="create">Constructs a real lazy Rust provider.</param>
    /// <param name="read">Reads the actual service registry.</param>
    /// <param name="write">Uses its supported public concurrent setter.</param>
    /// <param name="exchange">Uses the actual service compare-exchange helper.</param>
    /// <param name="dispose">Retires an actual unused provider.</param>
    /// <param name="threads">Reads its actual native-client thread count.</param>
    /// <param name="legacy">Whether to execute the explicit probe-only old read/write control.</param>
    /// <returns>Only actual registration/ownership observations.</returns>
    private static JsonObject Exercise<TProvider>(
        Func<TProvider> create,
        Func<TProvider?> read,
        Action<TProvider?> write,
        Func<TProvider?, TProvider?, TProvider?> exchange,
        Func<TProvider, ValueTask> dispose,
        Func<TProvider, int> threads,
        bool legacy)
        where TProvider : class
    {
        var previous = read();
        var owned = create();
        var replacement = create();
        try
        {
            write(null);
            var admitted = exchange(owned, null) is null && ReferenceEquals(read(), owned);
            var removed = ReferenceEquals(exchange(null, owned), owned) && read() is null;
            var install = Race(read, write, exchange, expected: null, value: owned, replacement, legacy);
            var remove = Race(read, write, exchange, expected: owned, value: null, replacement, legacy);
            return new JsonObject
            {
                ["uncontendedDefaultAdmitted"] = admitted,
                ["uncontendedOwnedDefaultRemoved"] = removed,
                ["installCapturedExpectedReference"] = install.CapturedExpected,
                ["installReturnedConcurrentReplacement"] = install.ReturnedReplacement,
                ["installPreservedConcurrentReplacement"] = install.PreservedReplacement,
                ["removeCapturedExpectedReference"] = remove.CapturedExpected,
                ["removeReturnedConcurrentReplacement"] = remove.ReturnedReplacement,
                ["removePreservedConcurrentReplacement"] = remove.PreservedReplacement,
                ["realProvidersStayedLazy"] = threads(owned) == 0 && threads(replacement) == 0,
            };
        }
        finally
        {
            write(previous);
            try
            {
                dispose(owned).AsTask().GetAwaiter().GetResult();
            }
            finally
            {
                dispose(replacement).AsTask().GetAwaiter().GetResult();
            }
        }
    }

    /// <summary>Places a genuine other-thread setter after the owner's captured reference and before its actual registry operation.</summary>
    /// <typeparam name="TProvider">The actual public provider interface.</typeparam>
    /// <param name="read">Reads the actual service registry.</param>
    /// <param name="write">Writes through its supported public setter.</param>
    /// <param name="exchange">Performs its actual atomic operation.</param>
    /// <param name="expected">The owner's exact observed reference.</param>
    /// <param name="value">The owner's requested admission or removal.</param>
    /// <param name="replacement">The independently owned caller replacement.</param>
    /// <param name="legacy">Whether to use the explicit old split operation control.</param>
    /// <returns>Actual synchronized owner and service observations.</returns>
    private static RaceObservation Race<TProvider>(
        Func<TProvider?> read,
        Action<TProvider?> write,
        Func<TProvider?, TProvider?, TProvider?> exchange,
        TProvider? expected,
        TProvider? value,
        TProvider replacement,
        bool legacy)
        where TProvider : class
    {
        write(expected);
        using var observed = new ManualResetEventSlim();
        using var proceed = new ManualResetEventSlim();
        var owner = new RacingOwner<TProvider>(read, write, exchange, expected, value, observed, proceed, legacy);
        var thread = new Thread(owner.Run) { IsBackground = true };
        thread.Start();
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (!observed.Wait(TimeSpan.FromSeconds(DeadlineSeconds)))
            {
                throw new TimeoutException("Actual registry owner did not capture the initial registration.");
            }

            write(replacement);
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                proceed.Set();
                if (!thread.Join(TimeSpan.FromSeconds(DeadlineSeconds)))
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(
                        new TimeoutException("Actual registry owner did not complete its finite Join."));
                }
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();

        if (owner.Failure is { } ownerFailure)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ownerFailure).Throw();
        }

        return new(owner.CapturedExpected, ReferenceEquals(owner.Prior, replacement), ReferenceEquals(read(), replacement));
    }

    /// <summary>Evaluates each actual primitive requirement without reflection-based serialization or LINQ.</summary>
    /// <param name="requirements">The actual service observations.</param>
    /// <returns>Whether every observed requirement passed.</returns>
    private static bool Passed(JsonObject requirements)
    {
        foreach (var requirement in requirements)
        {
            if (requirement.Value?.GetValue<bool>() != true)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes actual observations through the real standard output byte stream.</summary>
    /// <param name="value">The complete fresh-process observations.</param>
    private static void Emit(JsonObject value)
    {
        using var stream = Console.OpenStandardOutput();
        using (var writer = new Utf8JsonWriter(stream))
        {
            value.WriteTo(writer);
        }

        stream.Write("\n"u8);
        stream.Flush();
    }

    /// <summary>Stores immutable actual race observations after the worker completed.</summary>
    /// <param name="CapturedExpected">Whether the real initial registry reference matched the owner.</param>
    /// <param name="ReturnedReplacement">Whether the operation observed the concurrent replacement.</param>
    /// <param name="PreservedReplacement">Whether the independent replacement stayed registered.</param>
    private readonly record struct RaceObservation(bool CapturedExpected, bool ReturnedReplacement, bool PreservedReplacement);

    /// <summary>Runs the actual service owner operation on another thread with explicitly ordered concurrent replacement.</summary>
    /// <typeparam name="TProvider">The public provider interface used by the actual registry.</typeparam>
    /// <param name="read">Reads the actual registry.</param>
    /// <param name="write">Performs the explicit legacy-control public setter.</param>
    /// <param name="exchange">Performs the actual registry helper.</param>
    /// <param name="expected">The owner's expected reference.</param>
    /// <param name="value">The owner's requested value.</param>
    /// <param name="observed">Signals the captured real registry reference.</param>
    /// <param name="proceed">Signals that the other-thread replacement was committed.</param>
    /// <param name="legacy">Whether to execute probe-only legacy split semantics.</param>
    private sealed class RacingOwner<TProvider>(
        Func<TProvider?> read,
        Action<TProvider?> write,
        Func<TProvider?, TProvider?, TProvider?> exchange,
        TProvider? expected,
        TProvider? value,
        ManualResetEventSlim observed,
        ManualResetEventSlim proceed,
        bool legacy)
        where TProvider : class
    {
        /// <summary>Gets whether the initial actual registry reference matched the owner.</summary>
        internal bool CapturedExpected { get; private set; }

        /// <summary>Gets the actual prior reference returned by the selected operation.</summary>
        internal TProvider? Prior { get; private set; }

        /// <summary>Gets an actual worker failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>Captures actual registration, waits for concurrent replacement, and performs the real selected mutation.</summary>
        internal void Run()
        {
            try
            {
                var captured = read();
                CapturedExpected = ReferenceEquals(captured, expected);
                observed.Set();
                if (!proceed.Wait(TimeSpan.FromSeconds(DeadlineSeconds)))
                {
                    throw new TimeoutException("Actual concurrent replacement was not admitted.");
                }

                if (legacy)
                {
                    Prior = captured;
                    write(value);
                }
                else
                {
                    Prior = exchange(value, expected);
                }
            }
            catch (Exception exception)
            {
                Failure = exception;
            }
        }
    }
}
