// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Running;
using RPF.IBus.Benchmarks;

if (args is ["--trace", var mode, var countText])
{
    // Runs one fixture for an EventPipe capture: the setup, then the given number of keys.
    using var fixture = new IBusKeyBenchmarks
    {
        Composing = mode switch
        {
            "typed" => false,
            "composing" => true,
            _ => throw new ArgumentException("The mode must be typed or composing."),
        },
    };
    var count = int.Parse(countText, System.Globalization.CultureInfo.InvariantCulture);
    await fixture.SetupAsync();
    var total = 0;
    for (var index = 0; index < count; index++)
    {
        total += fixture.Key();
    }

    GC.KeepAlive(total);

    return 0;
}

_ = BenchmarkSwitcher.FromAssembly(typeof(IBusKeyBenchmarks).Assembly).Run(args);

return 0;
