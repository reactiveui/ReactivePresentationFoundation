#!/usr/bin/env dotnet run
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:include ServoDistribution.cs

using RPF.Tools;

const int InvalidUsage = 2;

if (args.Length != 4)
{
    Console.OpenStandardError().Write("Usage: dotnet run --file tools/PackageServoDistribution.cs -- <rid> <input-directory> <manifest> <new-output-directory>\n"u8);
    return InvalidUsage;
}

try
{
    ServoDistribution.Stage(args[0], args[1], args[2], args[3]);
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
{
    using var diagnostic = new StreamWriter(Console.OpenStandardError());
    diagnostic.WriteLine(error.Message);
    return 1;
}
