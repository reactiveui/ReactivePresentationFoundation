// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Running;
using RPF.UiaInterop.Benchmarks;

if (args is ["--trace-child", var iterations] && OperatingSystem.IsWindows())
{
    ChildWindowBenchmarks children = new() { Clipped = true };
    children.Setup();
    try
    {
        var limit = int.Parse(iterations, System.Globalization.CultureInfo.InvariantCulture);
        for (var i = 0; i < limit; i++)
        {
            children.Reparent();
        }
    }
    finally
    {
        children.Cleanup();
    }
}
else if (args is ["--trace", var operation, var countText])
{
    var count = int.Parse(countText, System.Globalization.CultureInfo.InvariantCulture);
    UiaNativeTextBenchmarks fixture = new();
    fixture.Setup();
    Func<object> work = operation switch
    {
        "attribute" => fixture.GetAttributeValue,
        "mixed" => fixture.GetMixedAttributeValue,
        "find-attribute" => fixture.FindAttribute,
        "find-item" => fixture.FindItemByProperty,
        "selection" => fixture.GetSelection,
        "rectangles" => fixture.GetBoundingRectangles,
        _ => throw new ArgumentException("Unknown operation.", nameof(args)),
    };
    object? last = null;
    for (var index = 0; index < count; index++)
    {
        last = work();
    }

    GC.KeepAlive(last);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(UiaNativeTextBenchmarks).Assembly).Run(args);
}
