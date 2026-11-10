// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#:property TargetFramework=net10.0

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (!OperatingSystem.IsWindows())
{
    throw new PlatformNotSupportedException("Windows native capture only; Linux evidence remains HOLD.");
}

if (args.Length != 1)
{
    throw new ArgumentException("Usage: dotnet run --file Capture.cs -- OUTPUT_DIRECTORY");
}

var runner = SourceDirectory();

var source = Path.GetFullPath(Path.Combine(runner, "..", "..", "validation", "BitmapWindowsCaptureV558"));

var output = Path.GetFullPath(args[0]);

if (Directory.Exists(output) || File.Exists(output))
{
    throw new IOException("Use a new capture output directory.");
}

_ = Directory.CreateDirectory(output);

try
{
    var inputs = Path.Combine(output, "build-inputs");
    _ = Directory.CreateDirectory(inputs);
    File.Copy(Path.Combine(runner, "Capture.cs"), Path.Combine(inputs, "Capture.cs"));
    foreach (var name in new[] { "Program.cs", "BitmapWindowsCapture.csproj", "Directory.Build.props", "Directory.Build.targets", "global.json" })
    {
        File.Copy(Path.Combine(source, name), Path.Combine(inputs, name));
    }

    File.Copy(Path.Combine(source, "..", "BitmapSizeOptionsParityV552", "GenuineCaller", "Calls.cs"), Path.Combine(inputs, "Calls.cs"));
    await Run("dotnet-info.txt", "SDK inventory failed.", "--info");
    await Run("dotnet-sdks.txt", "SDK inventory failed.", "--list-sdks");
    await Run("dotnet-runtimes.txt", "Runtime inventory failed.", "--list-runtimes");
    await Run(
        "build.log",
        "Proof compile failed; no Windows behavioral evidence.",
        "build",
        Path.Combine(source, "BitmapWindowsCapture.csproj"),
        "-c",
        "Release",
        "--no-incremental",
        $"-bl:{Path.Combine(output, "build.binlog")}");
    await Run("capture.log", "Capture failed; retain HOLD and original failure evidence.", Path.Combine(source, "bin", "Release", "net10.0-windows", "BitmapWindowsCapture.dll"), output);
}
catch (Exception error)
{
    var receipt = Path.Combine(output, "receipt.json");
    if (!File.Exists(receipt))
    {
        var hold = new JsonObject { ["status"] = "HOLD", ["diagnostic"] = error.ToString(), ["os"] = RuntimeInformation.OSDescription, ["utc"] = DateTimeOffset.UtcNow.ToString("O") };
        File.WriteAllText(receipt, hold.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    throw;
}
finally
{
    var manifest = new JsonArray();
    foreach (var path in Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
    {
        using var stream = File.OpenRead(path);
        manifest.Add((JsonNode)new JsonObject { ["path"] = Path.GetRelativePath(output, path), ["bytes"] = stream.Length, ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(stream)) });
    }

    File.WriteAllText(Path.Combine(output, "artifact-manifest.json"), manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
}

async Task Run(string log, string failure, params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = source, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    using var process = Process.Start(start) ?? throw new InvalidOperationException(failure);
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    await File.WriteAllTextAsync(Path.Combine(output, log), await stdout + await stderr);
    if (process.ExitCode == 0)
    {
        return;
    }

    throw new InvalidOperationException(failure);
}

static string SourceDirectory([CallerFilePath] string sourcePath = "") => Path.GetDirectoryName(sourcePath)!;
