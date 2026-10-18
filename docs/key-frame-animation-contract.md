# IKeyFrameAnimation declaration contract

`System.Windows.Media.Animation.IKeyFrameAnimation` provides untyped access to a consumer's key-frame list:

```csharp
using System.Collections;

public interface IKeyFrameAnimation
{
    IList KeyFrames { get; set; }
}
```

The interface is declared directly in the canonical `PresentationCore` assembly (`10.0.0.0`, public key token `31bf3856ad364e35`). `KeyFrames` is a read/write property of type `System.Collections.IList`.

The property is nullable-oblivious. Its declaration supplies no null policy, storage, list creation or validation. Consumers decide whether to accept null and whether to preserve a supplied list reference. For example, this explicit implementation stores the reference unchanged and permits null:

```csharp
#nullable enable
using System.Collections;
using System.Windows.Media.Animation;

public sealed class StoredKeyFrameAnimation : IKeyFrameAnimation
{
    private IList? keyFrames;

    IList? IKeyFrameAnimation.KeyFrames
    {
        get => keyFrames;
        set => keyFrames = value;
    }
}
```

This example does not enumerate, copy or validate the list. Those choices belong to the implementation; reference identity and null acceptance are not additional interface guarantees. The declaration supplies no collection engine, interpolation, animation scheduling or key-frame pipeline integration. Implementing it alone does not connect an object to an animation engine.

The [contract fixture](../validation/KeyFrameAnimationContractParityV1966/README.md) retains the upstream declaration, provenance and license, exact metadata/PE checks and bounded consumer dispatch checks. The [dated evidence dossier](validation/key-frame-animation-2026-10-18/README.md) records strict product and SDK builds with zero warnings/errors, raw metadata equality, two abstract RVA-zero accessors and zero executable production bodies, genuine SDK caller replay, fifteen physical closure negatives and two expected missing-accessor compiler failures. It binds all 1,137 PDB source documents to the retained source closure; it does not establish exact-current-main provenance or genuine Windows WPF execution. Production line and branch coverage are not applicable to this declaration-only scope.
