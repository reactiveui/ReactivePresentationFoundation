// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>Measures a property read through the managed view of a native provider, a path that existed before the text wrappers and shares the <c>VARIANT</c> conversion with them.</summary>
public class UiaNativeProviderBenchmarks
{
    /// <summary>The native provider.</summary>
    private UiaNativeProvider _native = null!;

    /// <summary>Creates the bridge, a managed element with a name and the native view of it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        QuietElement element = new();
        _native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
    }

    /// <summary>Reads a number property: a <c>VARIANT</c> filled by the bridge and read back.</summary>
    /// <returns>The value.</returns>
    [Benchmark]
    public object GetPropertyValue() => _native.GetPropertyValue(AutomationElementIdentifiers.ControlTypeProperty.Id);
}
