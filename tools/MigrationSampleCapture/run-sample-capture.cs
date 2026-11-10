// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

if (args.Length != 6)
{
    throw new ArgumentException("Usage: -Exe <exe> -Label <name> -OutDir <dir>");
}

var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

for (var i = 0; i < args.Length; i += 1 + 1)
{
    options.Add(args[i].TrimStart('-'), args[i + 1]);
}

var exe = options["Exe"];

var label = options["Label"];

var outDir = options["OutDir"];

var toolDir = Path.GetDirectoryName(SourcePath())!;

_ = Directory.CreateDirectory(outDir);

using var sample = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })
    ?? throw new InvalidOperationException($"Could not start {exe}.");

try
{
    const int maxAttempts = 40;
    const int delayMilliseconds = 500;
    var ready = false;
    var attempts = 0;

    while (attempts < maxAttempts && !ready)
    {
        await Task.Delay(delayMilliseconds);
        attempts++;
        sample.Refresh();
        ready = !sample.HasExited && sample.MainWindowHandle != IntPtr.Zero;
    }

    await Console.Out.WriteLineAsync($"WINDOW_READY={ready} after_ms={attempts * delayMilliseconds}");
    var before = Path.Combine(outDir, $"{label}-before-click.png");
    await RunTool("capture-window.cs", "-TitleLike", "RPF migration sample", "-ProcessId", sample.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), "-Out", before);
    var info = await RunTool("png-locate-button.cs", "-Png", before, "-CropOut", Path.Combine(outDir, $"{label}-before-click.cropped.png"));
    const string marker = "BUTTON_CENTER=";
    var markerIndex = info.IndexOf(marker, StringComparison.Ordinal);
    var commaIndex = markerIndex < 0 ? -1 : info.IndexOf(',', markerIndex + marker.Length);
    var endIndex = commaIndex < 0 ? -1 : info.IndexOf(' ', commaIndex + 1);
    if (endIndex < 0 || !int.TryParse(info.AsSpan(markerIndex + marker.Length, commaIndex - markerIndex - marker.Length), out _) ||
        !int.TryParse(info.AsSpan(commaIndex + 1, endIndex - commaIndex - 1), out _))
    {
        throw new InvalidOperationException($"Button not found in {before}");
    }

    var x = info[(markerIndex + marker.Length)..commaIndex];
    var y = info[(commaIndex + 1)..endIndex];
    var after = Path.Combine(outDir, $"{label}-after-click.png");
    await RunTool(
        "capture-window.cs",
        "-TitleLike",
        "RPF migration sample",
        "-ProcessId",
        sample.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
        "-ClickX",
        x,
        "-ClickY",
        y,
        "-ShowMs",
        "1500",
        "-Out",
        after);
    await RunTool("png-locate-button.cs", "-Png", after, "-CropOut", Path.Combine(outDir, $"{label}-after-click.cropped.png"));
    await Console.Out.WriteLineAsync($"ALIVE_AFTER_CLICK={!sample.HasExited}");
}
finally
{
    if (!sample.HasExited)
    {
        sample.Kill();
    }

    await Console.Out.WriteLineAsync($"STOPPED pid={sample.Id}");
}

async Task<string> RunTool(string file, params string[] toolArgs)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add("run");
    start.ArgumentList.Add("--file");
    start.ArgumentList.Add(Path.Combine(toolDir, file));
    start.ArgumentList.Add("--");
    foreach (var arg in toolArgs)
    {
        start.ArgumentList.Add(arg);
    }

    using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {file}.");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    var output = await stdout;
    var error = await stderr;
    await Console.Out.WriteAsync(output);
    await Console.Error.WriteAsync(error);
    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"{file} exited with code {process.ExitCode}.");
    }

    return output;
}

static string SourcePath([CallerFilePath] string path = "") => path;
