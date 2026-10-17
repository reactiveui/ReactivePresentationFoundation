# Source Repair V491

Source-only repair of shared V482 manipulation sources. No build, runtime, test, or Git commands were run by this repair agent; root-owned strict validation remains authoritative.

- Retained public types, explicit public getters, `ManipulationVelocities2D.Zero` as a public static readonly field, and existing internal constructor parameter types/order/names.
- Renamed only private backing fields; retained arithmetic operation order, lazy first-successful-read caching and exception retry behavior.
- Added missing XML documentation, required headers, target-typed creations, field/member ordering, named full-turn multiplier, and cached validation CompositeFormat values.
- Split internal `Lazy<T>` and `Manipulations2DUtil` into matching source files; explicitly included both in `SelectProductSources.targets`. Converted utility extensions to extension block declarations with existing invocation behavior.
- Added equality implementations to internal geometry structs using component Single.Equals semantics, matching inherited value equality while avoiding boxing for typed comparisons. Existing arithmetic remains unchanged.
- Retained narrow existing SST1496 abstract-base suppressions. Added a member-scoped SST2304 justification on the internal callback event because the existing callback requires the changed property name and synchronous multicast exception/subscription semantics.
- Replaced terminal conditional throws with inverse early returns; preserved validation predicate evaluation order.

Hashes below cover this agent's sources only, at handoff. Shared inventory/hash manifests are root-owned and were not regenerated here.

```text
be95fe7f2e66d768a085afe00bc84c60d86d1d8728290b11b31fed4df664090d  Sources/InertiaExpansionBehavior2D.cs
4747042dbcf826a2767a9bd27c69dfff6e255db4f32dcd9634bb05558d3cedb1  Sources/InertiaParameters2D.cs
fd0162f1dd06c1db086f6e46a29b7c092433370db46aabb9eebb1788a360cf2d  Sources/InertiaRotationBehavior2D.cs
ffeae6e64ca81814fd8c3a21476fe06dbd890781be2ff6d0cdec38a62c326a37  Sources/InertiaTranslationBehavior2D.cs
44f3e36718d873705931990ce1bb9f53399632c3b2872134ce36b44c73c1932e  Sources/InertiaValidation.cs
9075eff38752001d98cb44d2c2873d47b00c8e52cc49e13d359e0605f6b36393  Sources/Lazy.cs
b868238b3a18d43c9e92a2e988ab0cc77de87f3cdadb9b897ce35b177dceda6a  Sources/Manipulation2DCompletedEventArgs.cs
ec52713a51414002f91d72b4b157114143a97677b16d01804adc5c940a9241fc  Sources/Manipulation2DDeltaEventArgs.cs
c89178cbbedd28ab438ec950565e5e04720beeeb66eb8a89beecdf120e0803c2  Sources/Manipulation2DStartedEventArgs.cs
aaebb8b5525cad129dfca8ec465756a4ee64985b8ff7b92ca53e8e46995a086a  Sources/ManipulationDelta2D.cs
1797a2a8033aef370575830203bc7f50959a3bb9f782e36a97852ba947a9b344  Sources/ManipulationParameters2D.cs
be03e101a0eb278bdac32c3a729527af88b2365d91e4616a5562c07651ed413c  Sources/ManipulationPivot2D.cs
5c65cb2f552dc0991b0d323c644d24d75f829d1d201ebd20e0fecd1ef04cde04  Sources/ManipulationProcessorValidation.cs
7c5832a53fc8a84b992f35a343c5cd4bc21095659c979e89aadc01d9bcea3cad  Sources/ManipulationVelocities2D.cs
86738b29c56bb9af59b6b0023822ffb1d1b819c2ad99e516bb59fe85496fc7f8  Sources/Manipulations2D.cs
0ee5eb822ac1863bd671ce01697965a089716a23dd56cd30f7cf5d4fafe04e40  Sources/Manipulations2DUtil.cs
10076e889bb2808d2665dfaa402ddf5841946943cc3d7ad3f56a98723c6a9c00  Sources/PointF.cs
809974ee56817a111e77734425312b8f663a76952d540037426584882befc015  Sources/VectorF.cs
```
