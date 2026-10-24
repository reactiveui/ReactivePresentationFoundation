// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Windows;
using RPF.Clipboard.Tests;
using RPF.Platform.Linux;
using RPF.Presentation;
using NativeClipboard = System.Windows.Clipboard;

namespace RPF.Validation.LinuxClipboardProbe;

/// <summary>Hosts the current native clipboard API for the independent two-process TUnit gate.</summary>
internal static class Program
{
    /// <summary>The longest compositor admission interval.</summary>
    private const int AdmissionSeconds = 10;

    /// <summary>The interval between native event pumps.</summary>
    private const int PumpMilliseconds = 10;

    /// <summary>The required protocol argument count.</summary>
    private const int ExpectedArgumentCount = 2;

    /// <summary>The usage failure exit code.</summary>
    private const int UsageFailure = 2;

    /// <summary>The exit code for an unexpected owner release.</summary>
    private const int ReleaseFailure = 3;

    /// <summary>The exit code for a missing standard image.</summary>
    private const int ImageFailure = 4;

    /// <summary>The native clipboard owner's logical width.</summary>
    private const int WindowWidth = 320;

    /// <summary>The native clipboard owner's logical height.</summary>
    private const int WindowHeight = 160;

    /// <summary>The machine-readable protocol destination.</summary>
    private static readonly TextWriter Protocol = Console.Out;

    /// <summary>The separate diagnostic destination.</summary>
    private static readonly TextWriter Diagnostics = Console.Error;

    /// <summary>Runs the clipboard owner or independent reader.</summary>
    /// <param name="args">The write/read operation and transfer nonce.</param>
    /// <returns>Zero after a successful protocol exchange.</returns>
    internal static int Main(string[] args)
    {
        if (args.Length != ExpectedArgumentCount || (args[0] != "write" && args[0] != "read"))
        {
            Diagnostics.WriteLine("Usage: LinuxClipboardProbe write|read nonce");
            return UsageFailure;
        }

        LinuxWpfBootstrap.Initialize();
        var window = new Window { Title = $"RPF clipboard {args[0]}", Width = WindowWidth, Height = WindowHeight };
        using var host = (PresentationRuntime.HostFactory ?? throw new InvalidOperationException("No native host was installed.")).Create(window);
        using ManualResetEventSlim pace = new(false);
        host.Show();
        return args[0] == "write" ? Write(host, pace, args[1]) : Read(host, pace);
    }

    /// <summary>Publishes all formats and services native transfer requests until released.</summary>
    /// <param name="host">The native event owner.</param>
    /// <param name="pace">The bounded pump pacing event.</param>
    /// <param name="nonce">The independent transfer identity.</param>
    /// <returns>Zero when the test releases ownership.</returns>
    private static int Write(IWindowHost host, ManualResetEventSlim pace, string nonce)
    {
        var data = new DataObject();
        foreach (var entry in ClipboardPayload.Create(nonce))
        {
            data.SetData(entry.Key, entry.Key is "Bitmap" or "XamlPackage" ? entry.Value : Encoding.UTF8.GetString(entry.Value), false);
        }

        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            host.Pump();
            try
            {
                NativeClipboard.SetDataObject(data, false);
                break;
            }
            catch (InvalidOperationException) when (Stopwatch.GetElapsedTime(started).TotalSeconds < AdmissionSeconds)
            {
                _ = pace.Wait(PumpMilliseconds);
            }
        }

        Protocol.WriteLine("READY");
        ConcurrentQueue<string?> releases = new();
        var reader = new Thread(() => releases.Enqueue(Console.In.ReadLine())) { IsBackground = true };
        reader.Start();
        string? release;
        while (!releases.TryDequeue(out release))
        {
            host.Pump();
            _ = pace.Wait(PumpMilliseconds);
        }

        return release == "RELEASE" ? 0 : ReleaseFailure;
    }

    /// <summary>Reads actual OS data and emits the existing test protocol.</summary>
    /// <param name="host">The independent native event owner.</param>
    /// <param name="pace">The bounded pump pacing event.</param>
    /// <returns>Zero after decoding the standard image and reading all native formats.</returns>
    private static int Read(IWindowHost host, ManualResetEventSlim pace)
    {
        var started = Stopwatch.GetTimestamp();
        IDataObject data;
        while (true)
        {
            host.Pump();
            try
            {
                data = NativeClipboard.GetDataObject();
                break;
            }
            catch (InvalidOperationException) when (Stopwatch.GetElapsedTime(started).TotalSeconds < AdmissionSeconds)
            {
                _ = pace.Wait(PumpMilliseconds);
            }
        }

        foreach (var format in data.GetFormats(false))
        {
            var bytes = data.GetData(format, false) switch
            {
                byte[] binary => binary,
                string text => Encoding.UTF8.GetBytes(text),
                _ => throw new InvalidOperationException($"Unsupported native representation: {format}"),
            };
            Protocol.WriteLine($"{format}\t{Convert.ToBase64String(bytes)}");
        }

        if (NativeClipboard.GetImage() is null)
        {
            Diagnostics.WriteLine("The standard clipboard image did not decode.");
            return ImageFailure;
        }

        Protocol.WriteLine("STANDARD_IMAGE_OK");
        return 0;
    }
}
