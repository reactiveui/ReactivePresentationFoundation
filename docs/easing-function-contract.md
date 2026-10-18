# IEasingFunction declaration contract

`System.Windows.Media.Animation.IEasingFunction` declares the operation a consumer implements to transform normalized animation progress:

```csharp
public interface IEasingFunction
{
    double Ease(double normalizedTime);
}
```

The interface is declared directly in the canonical `PresentationCore` assembly (`10.0.0.0`, public key token `31bf3856ad364e35`), not forwarded from another assembly. Its one declared method takes a `double` named `normalizedTime` and returns a `double`. The parameter name, order and types form part of the compatibility contract.

Consumers supply the transformation. For example, this consumer-owned implementation returns its input unchanged:

```csharp
using System.Windows.Media.Animation;

public sealed class LinearProgress : IEasingFunction
{
    public double Ease(double normalizedTime) => normalizedTime;
}
```

`normalizedTime` represents normalized progress, conventionally from zero at the start to one at the end. The declaration supplies no implementation, clamping, validation or special-value policy. Any behavior for values outside that interval, signed zero, NaN or infinity belongs to the consumer implementation. Implementing this interface alone does not connect a function to an animation engine, clock or timeline; this addition supplies no animation engine integration or built-in easing curves.

The [contract fixture](../validation/EasingFunctionContractParityV1912/README.md) retains public WPF source and its MIT license, the frozen declaration worklist row, and tools for exact reference-metadata, physical assembly and bounded consumer-dispatch checks. Root verification records a strict build with zero warnings/errors, exact raw reference/candidate metadata equality (32 leaf and 22 cardinality mutation rejections), official and candidate PE checks, fourteen named metadata negatives plus a whitespace positive, fifteen isolated closure negatives plus a positive, and a genuine SDK caller compiled once then dispatched against the candidate. Omitting `Ease` fails compilation with CS0535. The caller preserves the bits of finite values, signed zero, NaN and infinities through its own identity implementation. See the [source-bound evidence dossier](validation/easing-function-2026-10-18/README.md).

The declaration has no executable production method body. Line and branch coverage are not applicable to this interface-only scope, confirmed by exact PE verification of the abstract method and its zero RVA. This scope does not establish broader WPF animation parity or execution of genuine Windows WPF.
