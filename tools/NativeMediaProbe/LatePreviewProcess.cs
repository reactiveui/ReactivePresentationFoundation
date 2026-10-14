// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace NativeMediaProbe;

/// <summary>Delivers the real native test hook through a fresh process startup environment.</summary>
internal static class LatePreviewProcess
{
    /// <summary>The owned native decoder's explicit instrumentation variable.</summary>
    private const string Variable = "RPF_MEDIA_TEST_VIDEO_DELAY_MS";

    /// <summary>The original real-video delay in milliseconds.</summary>
    private const string Delay = "80";

    /// <summary>Runs only the genuine late-preview phase after normal correctness, without re-running its earlier cases.</summary>
    /// <param name="library">The unchanged actual native library path.</param>
    /// <param name="fixture">The unchanged actual video fixture path.</param>
    internal static void Run(string library, string fixture)
    {
        const int ChildDeadlineMilliseconds = 20_000;
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Current executable path is unavailable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        }

        start.ArgumentList.Add("late-preview");
        start.ArgumentList.Add(library);
        start.ArgumentList.Add(fixture);
        start.Environment[Variable] = Delay;
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Could not launch the real late-preview process.");
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(ChildDeadlineMilliseconds))
        {
            child.Kill(entireProcessTree: true);
            child.WaitForExit();
            Forward(stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
            throw new TimeoutException("Real late-preview child exceeded its 20-second process deadline.");
        }

        Forward(stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
        ProbeSupport.Require(child.ExitCode == 0, $"Genuine late-preview child failed with exit code {child.ExitCode}; its original stderr is preserved above.");
    }

    /// <summary>Checks actual startup delivery on both the managed and Linux native sides before opening the real decoder.</summary>
    internal static void VerifyNativeHook()
    {
        var managed = Environment.GetEnvironmentVariable(Variable);
        var native = OperatingSystem.IsLinux() ? NativeVariable(Variable) : null;
        Diagnostic(managed, native);
        ProbeSupport.Require(managed == Delay, "Late-preview hook must be supplied as 80 in the fresh process startup environment.");
        ProbeSupport.Require(!OperatingSystem.IsLinux() || native == Delay, "The real Linux C runtime does not observe the required 80 ms startup hook.");
    }

    /// <summary>Observes whether the previous managed runtime-mutation approach reaches the actual Linux C environment.</summary>
    /// <returns>Genuine before/after values, without opening or delaying a decoder.</returns>
    internal static object DiagnoseRuntimeMutation()
    {
        var previous = Environment.GetEnvironmentVariable(Variable);
        var before = OperatingSystem.IsLinux() ? NativeVariable(Variable) : null;
        try
        {
            Environment.SetEnvironmentVariable(Variable, Delay);
            return new
            {
                variable = Variable, requested = Delay, managed_before = previous, native_before = before,
                managed_after = Environment.GetEnvironmentVariable(Variable),
                native_after = OperatingSystem.IsLinux() ? NativeVariable(Variable) : null,
                scope = "Actual managed/Linux libc environment observation; no decoder was opened and no preview result is inferred.",
            };
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, previous);
        }
    }

    /// <summary>Reads only the actual native process environment; it never changes environment or decoder state.</summary>
    /// <param name="name">The owned hook variable.</param>
    /// <returns>The native-visible UTF-8 value or null for actual absence.</returns>
    private static unsafe string? NativeVariable(string name)
    {
        var library = NativeLibrary.Load("libc.so.6");
        try
        {
            var getenv = (delegate* unmanaged[Cdecl]<byte*, byte*>)NativeLibrary.GetExport(library, "getenv");
            var bytes = Encoding.UTF8.GetBytes($"{name}\0");
            fixed (byte* key = bytes)
            {
                var value = getenv(key);
                return value == null ? null : Marshal.PtrToStringUTF8((nint)value);
            }
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    /// <summary>Preserves the child's exact observation output and error diagnostics for the caller.</summary>
    /// <param name="stdout">The child's unmodified stdout.</param>
    /// <param name="stderr">The child's unmodified stderr.</param>
    private static void Forward(string stdout, string stderr)
    {
        Console.Out.Write(stdout);
        Console.Error.Write(stderr);
    }

    /// <summary>Records actual hook delivery values without interpreting a preview failure as a proved baseline environment bug.</summary>
    /// <param name="managed">The observed managed startup value.</param>
    /// <param name="native">The observed Linux C runtime value.</param>
    private static void Diagnostic(string? managed, string? native) => Console.Error.WriteLine($"Late-preview startup hook: managed={managed ?? "<unset>"}, native-libc={native ?? "<unset-or-not-Linux>"}.");
}
