# IKeyFrame declaration contract

`System.Windows.Media.Animation.IKeyFrame` provides untyped access to a consumer's key-frame time and value:

```csharp
public interface IKeyFrame
{
    KeyTime KeyTime { get; set; }
    object Value { get; set; }
}
```

The interface is declared directly in the canonical `PresentationCore` assembly (`10.0.0.0`, public key token `31bf3856ad364e35`). It has two read/write properties and four abstract accessors. The `KeyTime` property uses the existing `System.Windows.Media.Animation.KeyTime` value type defined by that same assembly.

`Value` is nullable-oblivious: its metadata nullability is `Unknown`. This preserves the reference declaration's signature compatibility; it does not specify whether an implementation accepts null or how it validates values. Consumers supply storage and any validation. For example, an explicit implementation can store both properties:

```csharp
#nullable enable
using System.Windows.Media.Animation;

public sealed class StoredKeyFrame : IKeyFrame
{
    private KeyTime keyTime = KeyTime.Uniform;
    private object? value;

    KeyTime IKeyFrame.KeyTime
    {
        get => keyTime;
        set => keyTime = value;
    }

    object? IKeyFrame.Value
    {
        get => value;
        set => this.value = value;
    }
}
```

This example permits null because its own storage does. The interface supplies no storage, interpolation, animation scheduling or key-frame pipeline integration. Implementing it alone does not connect the object to an animation engine.

The [contract fixture](../validation/KeyFrameContractParityV1944/README.md) retains reference source and licensing, exact metadata and PE inspection tools, and bounded consumer-dispatch checks. Exact raw metadata equality and official/candidate PE checks passed: four abstract RVA-zero accessors and two read/write properties. The bounded SDK-compiled caller passed 35 value/time combinations through all four accessors. It exercises all four accessors with consumer-owned storage, including null, object and boxed values and Uniform, Paced, percent and time-span key times. These are checks of the declaration and consumer dispatch, not evidence of animation behavior or genuine Windows WPF runtime execution.

The production declaration contains no executable method bodies. Line and branch coverage are not applicable to this interface-only scope, as confirmed by PE verification of all four abstract accessors and their zero RVAs.
