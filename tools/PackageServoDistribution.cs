#!/usr/bin/env dotnet run
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:include ServoDistribution.cs
#:include PluginReleaseWorkspace.cs

using RPF.Tools;

const int InvalidUsage = 2;

const int RequiredArguments = 3;

const int WithOutput = RequiredArguments + 1;

if (args.Length < RequiredArguments || args.Length > WithOutput)
{
    Console.OpenStandardError().Write("Usage: dotnet run --file tools/PackageServoDistribution.cs -- <rid> <input-directory> <manifest> [artifacts/servo-<rid>]\n"u8);
    return InvalidUsage;
}

try
{
    var destination = args[0] switch
    {
        "win-x64" => "artifacts/servo-win-x64",
        "linux-x64" => "artifacts/servo-linux-x64",
        "linux-arm64" => "artifacts/servo-linux-arm64",
        _ => throw new ArgumentException("Unsupported Servo distribution RID."),
    };
    var output = PluginReleaseWorkspace.Resolve(Environment.CurrentDirectory, destination);
    if (args.Length == WithOutput && !string.Equals(Path.GetFullPath(args[3]), output, StringComparison.Ordinal))
    {
        throw new ArgumentException($"Use the distribution directory {destination}.");
    }

    _ = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, "artifacts"));
    ServoDistribution.Stage(args[0], args[1], args[2], output);
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
{
    using var diagnostic = new StreamWriter(Console.OpenStandardError());
    diagnostic.WriteLine(error.Message);
    return 1;
}
