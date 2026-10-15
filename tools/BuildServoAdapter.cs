#:project RPF.BuildTools/RPF.BuildTools.csproj
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

var root = Path.GetFullPath(Environment.CurrentDirectory);

if (!File.Exists(Path.Combine(root, "RPF.slnx")))
{
    throw new InvalidOperationException("Run from the RPF repository root.");
}

var rid = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier;

var sourceFingerprint = RPF.BuildTools.ServoAdapterProvenance.ComputeSourceFingerprint(root);

var rustTarget = rid switch
{
    "win-x64" => "x86_64-pc-windows-msvc",
    "win-arm64" => "aarch64-pc-windows-msvc",
    "linux-x64" => "x86_64-unknown-linux-gnu",
    "linux-arm64" => "aarch64-unknown-linux-gnu",
    "osx-x64" => "x86_64-apple-darwin",
    "osx-arm64" => "aarch64-apple-darwin",
    _ => throw new PlatformNotSupportedException($"Unsupported adapter host: {rid}")
};

var filename = rid switch
{
    "win-x64" or "win-arm64" => "rpf_servo.dll",
    "linux-x64" or "linux-arm64" => "librpf_servo.so",
    "osx-x64" or "osx-arm64" => "librpf_servo.dylib",
    _ => throw new PlatformNotSupportedException($"Unsupported adapter host: {rid}")
};

var start = new System.Diagnostics.ProcessStartInfo("cargo")
{
    WorkingDirectory = root,
    UseShellExecute = false
};

if (OperatingSystem.IsWindows())
{
    var configuration = new System.Diagnostics.ProcessStartInfo("dotnet")
    {
        WorkingDirectory = root,
        UseShellExecute = false,
        RedirectStandardOutput = true
    };
    foreach (var argument in new[] { "run", "tools/ConfigureMsvc.cs", "--", "--rid", rid })
    {
        configuration.ArgumentList.Add(argument);
    }

    using var setup = System.Diagnostics.Process.Start(configuration) ?? throw new InvalidOperationException("MSVC configuration did not start.");
    var output = await setup.StandardOutput.ReadToEndAsync();
    await setup.WaitForExitAsync();
    if (setup.ExitCode != 0)
    {
        await Console.Error.WriteAsync(output);
        return setup.ExitCode;
    }

    foreach (var property in System.Text.Json.Nodes.JsonNode.Parse(output)?.AsObject() ?? throw new InvalidDataException("MSVC environment is missing."))
    {
        if (property.Key is not ("PATH" or "LIB" or "INCLUDE" or "LIBPATH"))
        {
            throw new InvalidDataException("Unexpected compiler environment key.");
        }

        start.Environment[property.Key] = property.Value?.GetValue<string>() ?? throw new InvalidDataException("Missing compiler environment value.");
    }
}

foreach (var argument in new[] { "build", "--locked", "--manifest-path", "native/rpf-servo/Cargo.toml", "--release", "--target", rustTarget })
{
    start.ArgumentList.Add(argument);
}

using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("Cargo did not start.");

const int BuildTimeoutMinutes = 20;

using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(BuildTimeoutMinutes));

try
{
    await process.WaitForExitAsync(timeout.Token);
}
catch (OperationCanceledException)
{
    process.Kill(true);
    await process.WaitForExitAsync();
    throw new TimeoutException("Owned adapter build timed out.");
}

if (process.ExitCode != 0)
{
    return process.ExitCode;
}

var targetRoot = Environment.GetEnvironmentVariable("CARGO_TARGET_DIR");

var target = targetRoot is null ? Path.Combine(root, "native", "rpf-servo", "target") : Path.GetFullPath(targetRoot, root);

var destination = Path.Combine(root, "artifacts", "servo-native", rid);

_ = Directory.CreateDirectory(destination);

File.Copy(Path.Combine(target, rustTarget, "release", filename), Path.Combine(destination, filename), true);

RPF.BuildTools.ServoAdapterProvenance.WriteManifest(root, destination, rid, sourceFingerprint);

await Console.Out.WriteLineAsync($"Built experimental RPF adapter for {rid}. Servo engine is not bundled or verified by this command.");

return 0;
