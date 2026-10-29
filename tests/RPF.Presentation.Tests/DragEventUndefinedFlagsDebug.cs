// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Observes genuine invalid-flag diagnostics without terminating the test runner.</summary>
public sealed class DragEventUndefinedFlagsDebug
{
    /// <summary>The selected child payload environment key.</summary>
    private const string PayloadVariable = "RPF_DRAG_UNDEFINED_FLAGS_PAYLOAD";

    /// <summary>The child flags environment key.</summary>
    private const string ValueVariable = "RPF_DRAG_UNDEFINED_FLAGS_VALUE";

    /// <summary>The child Boolean state environment key.</summary>
    private const string StateVariable = "RPF_DRAG_UNDEFINED_FLAGS_STATE";

    /// <summary>The maximum child execution time in seconds.</summary>
    private const int ChildTimeoutSeconds = 30;

    /// <summary>Runs only the selected constructor in a filtered child test process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerifyChild()
    {
        var payload = Environment.GetEnvironmentVariable(PayloadVariable);
        if (payload is null)
        {
            return;
        }

        var value = int.Parse(Environment.GetEnvironmentVariable(ValueVariable)!, CultureInfo.InvariantCulture);
        var state = bool.Parse(Environment.GetEnvironmentVariable(StateVariable)!);
        if (payload == "give-feedback")
        {
            var constructor = typeof(GiveFeedbackEventArgs).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [typeof(DragDropEffects), typeof(bool)],
                null)!;
            var args = (GiveFeedbackEventArgs)constructor.Invoke([(DragDropEffects)value, state]);
            await Assert.That(args.Effects).IsEqualTo((DragDropEffects)value);
            await Assert.That(args.UseDefaultCursors).IsEqualTo(state);
        }
        else
        {
            await Assert.That(payload).IsEqualTo("query-continue");
            var constructor = typeof(QueryContinueDragEventArgs).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [typeof(bool), typeof(DragDropKeyStates)],
                null)!;
            var args = (QueryContinueDragEventArgs)constructor.Invoke([state, (DragDropKeyStates)value]);
            await Assert.That(args.KeyStates).IsEqualTo((DragDropKeyStates)value);
            await Assert.That(args.EscapePressed).IsEqualTo(state);
            await Assert.That(args.Action).IsEqualTo(DragAction.Continue);
        }
    }

    /// <summary>Checks an invalid constructor input in an isolated instance of this test assembly.</summary>
    /// <param name="payload">The payload constructor to invoke.</param>
    /// <param name="value">The undefined flags.</param>
    /// <param name="state">The cursor or Escape state.</param>
    /// <returns>The asynchronous verification.</returns>
    internal static async Task VerifyAsync(string payload, int value, bool state)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(typeof(DragEventUndefinedFlagsDebug).Assembly.Location);
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add("/*/*/DragEventUndefinedFlagsDebug/VerifyChild");
        start.Environment[PayloadVariable] = payload;
        start.Environment[ValueVariable] = value.ToString(CultureInfo.InvariantCulture);
        start.Environment[StateVariable] = state.ToString();
        using var child = new Process { StartInfo = start };
        await Assert.That(child.Start()).IsTrue();
        var standardOutput = child.StandardOutput.ReadToEndAsync();
        var standardError = child.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
#if NET11_0_OR_GREATER
            var status = await child.WaitForExitStatusAsync(timeout.Token);
            await Assert.That(status.Canceled).IsFalse();
            var output = await standardOutput + await standardError;
#if DEBUG
            await Assert.That(status.Signal is not null || status.ExitCode != 0).IsTrue().Because(output);
#else
            await Assert.That(status.Signal).IsNull().Because(output);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#endif
#else
            await child.WaitForExitAsync(timeout.Token);
            var output = await standardOutput + await standardError;
#if DEBUG
            await Assert.That(child.ExitCode).IsNotEqualTo(0).Because(output);
#else
            await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
#endif
#if DEBUG
            await Assert.That(output).Contains(payload == "give-feedback" ? "Invalid effects" : "Invalid dragDropKeyStates");
#endif
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
#if NET11_0_OR_GREATER
                _ = await child.WaitForExitStatusAsync();
#else
                await child.WaitForExitAsync();
#endif
            }
        }
    }
}
