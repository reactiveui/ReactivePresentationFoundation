# XAML ambient value contracts

The accepted source change supplies `System.Xaml.AmbientPropertyValue` and `System.Xaml.IAmbientProvider`. `AmbientPropertyValue` retains the supplied `XamlMember` and value by reference and exposes them through read-only properties. Null inputs are retained. The public declarations preserve the canonical nullable-oblivious contract.

`IAmbientProvider` declares three `GetAllAmbientValues` and two `GetFirstAmbientValue` overloads for ambient types, properties and ceiling scopes. It defines a service boundary; a caller or XAML implementation must supply the ambient search service. These declarations do not implement a framework object-stack search or writer service.

```csharp
var result = new System.Xaml.AmbientPropertyValue(member, value);
// result.RetrievedProperty is member; result.Value is value.
```

Both own types match their complete canonical metadata rows exactly, including owner, flags, signatures, parameter/attribute data and nullability. In the root's composed Linux candidate, the frozen genuine-reference caller produced all 41 ordered unique observations with exact complete-row equality: 26 returns and 15 throws. That corpus also exercises the upstream `System.Xaml.Permissions.XamlAccessLevel` owner and is broader than the two accepted source files.

The composed candidate's `XamlAccessLevel` forwarder and official `System.Windows.Extensions` owner are external inputs to this ambient receipt. A separate [Extensions boundary record](validation/extensions-boundary-2026-10-17/README.md) now accepts the actual loader policy and private MSBuild task against a source-guided public-boundary matrix. Package-consumer integration remains pending independent acceptance. Neither the 41 ambient observations nor that bounded source matrix establishes a committed or shippable external-owner/package closure. Raw three-type reference metadata comparison remains **FAIL** because one upstream getter's `CompilerGeneratedAttribute` appears in three serializer representations. A separate, explicit pinned net10 policy passes with 21 rejection controls; the original failure is preserved.

Whole-file coverage for the new `AmbientPropertyValue` implementation is 6/6 executable lines (100%). It has zero executable branches, so branch percentage is N/A. `IAmbientProvider` has five abstract methods, each with RVA 0 and zero sequence points; declaration coverage is N/A. Upstream executable code receives no RPF own-coverage claim.

See the [validation record](validation/xaml-ambient-contracts-2026-10-17/README.md) for exact source snapshots, compressed original observations, the single unfiltered coverage report, process lineage, restoration receipts, metadata policy and reproduction requirements. Evidence covers .NET 10.0.12 on Linux; framework producer integration, native Windows/macOS behavior and security enforcement are outside this bounded result.
