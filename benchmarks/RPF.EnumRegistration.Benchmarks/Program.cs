// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.EnumRegistration.Benchmarks;

if (args.Length > 0 && string.Equals(args[0], "cold", StringComparison.Ordinal))
{
    return ColdRegistrationRunner.Run(args);
}

_ = BenchmarkSwitcher.FromAssembly(typeof(EnumRegistrationBenchmarks).Assembly).Run(args);

return 0;
