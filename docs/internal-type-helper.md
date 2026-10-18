# InternalTypeHelper

`System.Windows.Markup.InternalTypeHelper` is a public abstract contract defined directly in the canonical `WindowsBase` assembly (`WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`). Its product source belongs to `src/RPF.WindowsBase.Facade/InternalTypeHelper.cs`; the facade project supplies the defining assembly rather than a forwarding or substitute owner.

The declaration has an `Object` base, `[EditorBrowsable(EditorBrowsableState.Never)]`, one protected parameterless constructor and five protected internal abstract methods:

```csharp
using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

#nullable disable annotations

namespace System.Windows.Markup
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class InternalTypeHelper
    {
        protected InternalTypeHelper() { }

        protected internal abstract object CreateInstance(Type type, CultureInfo culture);
        protected internal abstract object GetPropertyValue(PropertyInfo propertyInfo, object target, CultureInfo culture);
        protected internal abstract void SetPropertyValue(PropertyInfo propertyInfo, object target, object value, CultureInfo culture);
        protected internal abstract Delegate CreateDelegate(Type delegateType, object target, string handler);
        protected internal abstract void AddEventHandler(EventInfo eventInfo, object target, Delegate handler);
    }
}

#nullable restore annotations
```

Reference parameters and returns have oblivious nullable annotations. The declared type has no additional fields, properties, events, nested types, interfaces or generic parameters. Each abstract method is an instance virtual new slot with `FamORAssem` visibility; the constructor is a nonvirtual `Family` member. `EditorBrowsable(Never)` controls editor discoverability and does not restrict CLR access.

This contract is intended for a generated helper in a markup consumer's assembly to supply access to that consumer's internal types and members. The consumer supplies instance construction, property reads and writes, delegate creation and event attachment through the five overrides. A C# subclass in a different assembly uses `protected override` for these `protected internal` base members: the base assembly's internal accessibility does not extend into the external consumer assembly. The declaration itself supplies no reflection policy, argument validation, culture conversion, exception handling or event implementation.

This addition does not implement an RPF markup compiler pipeline that generates or invokes this helper. It does not establish BAML integration or production support for consumer-internal access. A consumer-owned subclass used by a fixture demonstrates only the dispatch contract, argument/result identity and exception propagation exercised by that fixture.

The protected constructor is an executable production body, even though its C# body is empty: it invokes `Object` construction. The class as a whole is therefore not a zero-IL contract. Root verification must establish that precisely the five abstract methods have RVA 0 and no bodies, and that the candidate constructor contains only the expected base-construction behavior. Consumer override execution does not replace coverage of the product constructor.

Root's isolated verification now records these results for the composed candidate:

- Strict facade and framework product builds passed with zero warnings and errors (`v1880`). Genuine-reference caller and host builds (`v1884`), the SDK fixture build, eight-file pin check and unchanged caller-host execution (`v1886`) passed.
- Fresh official/candidate metadata comparison passed exact raw equality (`v1884`), rejecting 257 individual leaf mutations and 118 array-cardinality mutations. These structural mutations do not replace the separately required semantic controls.
- Official and candidate PE checks passed (`v1898`): direct canonical WindowsBase ownership, one constructor, precisely five bodyless abstract slots, and the checked constructor body. The candidate was `/tmp/recovery-v1881-actor/WindowsBase.dll`, SHA256 `2e4a70be07742a665952d424ea873087e495b39a379b1ebc31c376cc8918e346`, MVID `ec8b1037-368c-4c91-bbcd-582c2ea7bf5c`.
- The focused fixture passed one test in both plain (`v1890`) and covered (`v1895`) execution. Both process receipts report exit 0 without timeout.
- The existing changed-code coverage gate passed for the entire `src/RPF.WindowsBase.Facade/InternalTypeHelper.cs` file (`ranges: null`): 2/2 executable lines, 100%; branches 0/0, N/A. The 98% threshold was applied to the reported source scope. Zero reported branches are not a measured 100% branch result. Consumer override coverage is separate from this product-file result; aggregate module coverage has a different denominator.

The retained receipts are `/tmp/markup-contracts-v1884-results/InternalTypeHelper-comparison.json`, `/tmp/markup-contracts-v1898-helper-{official,candidate}-pe.json`, `/tmp/markup-contracts-v1890-InternalTypeHelperContractParityV1858-plain/receipt.json`, `/tmp/markup-contracts-v1895-InternalTypeHelperContractParityV1858-covered/receipt.json` and `/tmp/markup-contracts-v1895-InternalTypeHelperContractParityV1858-gate.json`. The coverage report SHA256 is `3D53B00EA14E01F6038729BD369D315CD8A49CD8F03D1E6A82DD5722D9A82991`; the gate records source SHA256 `EE52F296E95128903D31B7EBB210DA168126D4A5A181985D1CF2789BD1A3D6FE`.

Seventeen separate semantic metadata mutations were rejected and the whitespace control passed. Three negative compilations confirmed incomplete implementation (CS0534), cross-assembly override accessibility (CS0507), and unrelated protected access (CS0122). Fifteen damaged-closure cases were rejected; the pristine guard passed and original DLL/PDB hashes remained unchanged. The [retained evidence](validation/internal-type-helper-2026-10-18/README.md) and [replay fixture](../validation/InternalTypeHelperContractParityV1858/README.md) define the source-bound scope. These results do not establish markup-compiler or BAML integration.
