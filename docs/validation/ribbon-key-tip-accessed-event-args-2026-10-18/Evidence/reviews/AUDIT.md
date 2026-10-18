# Ribbon passive API audit v3743

## Decision

Prepare one source/test-only proposal for `System.Windows.Controls.KeyTipAccessedEventArgs` and `System.Windows.Controls.KeyTipAccessedEventHandler`. The pair is absent from current `src` and `schema`, and its pinned implementation is a passive mutable reference plus a typed routed-event dispatch override. It does not construct, register or invoke `KeyTipService`, render a key tip, traverse a control tree, or require a native/platform service.

This is a private proposal. No live product, test, documentation, schema or project file was edited. No managed program, build, test, syntax check, authored script, Git command or network operation ran. The proposed tests and coverage statements are expectations for root execution.

## Audited surface and exclusions

The exact Microsoft.WindowsDesktop.App.Ref 10.0.13 Ribbon reference assembly declares seven public enums, one public non-enum struct, four public delegates and four public event-argument classes in the requested categories. There are no protected nested types in the retained public/protected inventory.

All seven enums have current `RPF.Ribbon` declarations: `KeyTipHorizontalPlacement`, `KeyTipVerticalPlacement`, `RibbonApplicationMenuItemLevel`, `RibbonControlLengthUnitType`, `RibbonDismissPopupMode`, `RibbonImageSize` and `RibbonSplitButtonLabelPosition`. They are the completed/excluded enum cohort or the current length cohort and are not re-proposed. The only public struct is the explicitly excluded `RibbonControlLength`, which is also present and under current work.

The remaining exact event surface is eight absent types: four event-argument classes and their four delegates. Exact whole-tree declaration and schema-name searches found zero current definitions for all eight. The retained 10.0.13 reference inventory gives 53 public/protected declared rows across those types. `ranked-gaps.tsv` records each pair once.

## Ranked, deduplicated gaps

1. **Ready and proposed — `KeyTipAccessedEventArgs` plus `KeyTipAccessedEventHandler` (9 rows).** The class is public, nonsealed, direct `RoutedEventArgs`, `BeforeFieldInit`, with one public parameterless constructor, public read/write `DependencyObject TargetKeyTipScope`, and protected virtual override `void InvokeEventHandler(Delegate genericHandler, object genericTarget)`. The delegate is public sealed `MulticastDelegate` with `void Invoke(object sender, KeyTipAccessedEventArgs e)`. Signatures are annotation-oblivious and have no custom attributes. Construction leaves the target scope and inherited routed-event identifier null. The property preserves any reference, including null. The override performs the genuine typed cast and invokes the handler with the supplied sender and the same payload. Current `RoutedEventArgs`, `DependencyObject`, and the canonical Ribbon owner are present, so there is no missing or platform-bearing prerequisite.
2. **Blocked on event owner — `RibbonDismissPopupEventArgs` plus handler (9 rows).** The payload otherwise holds only the present `RibbonDismissPopupMode`, but both genuine public constructors assign `RibbonControlService.DismissPopupEvent`. `RibbonControlService` is absent and is an 80-row attached-property/routed-event service. Omitting that assignment or inventing a one-field shell would change observable `RoutedEvent` behavior and create an unsupported stub.
3. **Blocked on service and control semantics — `ActivatingKeyTipEventArgs` plus handler (24 rows).** The payload exposes the two present placement enums, two validated double offsets, `Visibility`, and `UIElement PlacementTarget`. Its constructor assigns `KeyTipService.ActivatingKeyTipEvent`, and the genuine implementation also carries an internal `RibbonGroup` owner link. `KeyTipService` and `RibbonGroup` are absent. This pair belongs with real key-tip service/control work rather than a passive source-only slice.
4. **Blocked on control owner — `RibbonQuickAccessToolBarCloneEventArgs` plus handler (11 rows).** Its constructor stores a `UIElement` and assigns `RibbonQuickAccessToolBar.CloneEvent`; both public properties are `UIElement` references. `RibbonQuickAccessToolBar` is an absent 30-row `ItemsControl` with routed clone registration and UI behavior. A carrier that leaves `RoutedEvent` null would not be genuine.

No delegate is independently compilable or useful without its canonical payload. The four pair rankings therefore deduplicate the eight absent declarations.

## UI/data-definition dependencies kept outside the passive proposal

Seven additional names can look like data carriers but are not passive bags in genuine WPF:

- `RibbonControlSizeDefinition` derives from `Freezable`, registers six dependency properties, validates `RibbonControlLength` values, clones/freezes, and constructs shared frozen instances. Its collection derives from `FreezableCollection<RibbonControlSizeDefinition>`. This family also overlaps the excluded current `RibbonControlLength` work.
- `RibbonGroupSizeDefinitionBase`, `RibbonGroupSizeDefinition`, `RibbonGroupTemplateSizeDefinition` and `RibbonGroupSizeDefinitionBaseCollection` use `Freezable`, dependency properties, content-property metadata, `DataTemplate`, cloning and change propagation.
- `Ribbon.Primitives.StarLayoutInfo` derives from `DependencyObject` and registers four dependency properties with validation, change callbacks and coercion tied to star-layout allocation.

Those seven types are UI/property-engine contracts with executable validation, coercion, freezing or layout behavior. The related `IProvideStarLayoutInfo`, `IProvideStarLayoutInfoBase` and `ISupportStarLayout` interfaces lead directly into Ribbon panels. None is included in the source/test proposal.

Converters, commands, automation peers, services, interfaces, panels, controls and windows are outside the requested passive categories. The existing `RibbonControlLengthConverter` and `StringCollectionConverter` are not re-audited as carriers.

## Exact proposed contract

`proposed/src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` preserves the reference owner, namespace, public/nonsealed/base/type flags, annotation-oblivious signatures, constructor, mutable property, protected override and delegate parameter names. Explicit private storage avoids adding `CompilerGeneratedAttribute` to accessible members. The analyzer suppressions follow current RPF source style and are conditional; root's exact metadata gate must confirm that no `SuppressMessageAttribute` is emitted.

The implementation deliberately follows the pinned genuine body:

```csharp
public DependencyObject TargetKeyTipScope { get; set; }

protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
{
    KeyTipAccessedEventHandler handler = (KeyTipAccessedEventHandler)genericHandler;
    handler(genericTarget, this);
}
```

The explicit field/accessors in the proposal are semantically identical and change no public/protected metadata. No event registration or platform function is claimed.

## Authority and proof limits

`authority/INPUTS.sha256` pins the exact inputs. The reference DLL and XML are Microsoft.WindowsDesktop.App.Ref 10.0.13. The genuine runtime DLL is the exact `runtimes/win-x64/lib/net10.0/System.Windows.Controls.Ribbon.dll` entry from the locally retained Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package; both package and entry hashes are pinned. The licensed implementation source is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; the retained archive, upstream MIT license and every source member used for the ready/blocker decisions have SHA-256 pins.

The retained reference declaration inventory was produced from the same byte-identical 10.0.13 reference Ribbon DLL and proves the exact accessible rows, flags, owner, base, members, parameter names and signatures stated above. The runtime bytes contain the selected implementation, while the pinned licensed source proves its managed behavior. Because this task forbids managed execution, no fresh runtime/candidate metadata extraction, build, test or body comparison is claimed. Those remain root gates.

## Integration map and required root gates

- `proposed/src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` -> `src/RPF.Ribbon/KeyTipAccessedEventArgs.cs`
- `proposed/validation/RibbonKeyTipAccessedCarrierParityV3743/` -> `validation/RibbonKeyTipAccessedCarrierParityV3743/`

Before acceptance, root should:

1. Review and copy only the proposed source/test files, then build the real Ribbon owner with strict analyzers for all supported target frameworks.
2. Run an exact owner-qualified public/protected metadata comparison for both types against the SHA-pinned 10.0.13 REF, runtime and fresh candidate. Require exact type/member flags, base/interfaces, constructors, parameter names/flags, properties/accessors, attributes and nullability. Confirm that no analyzer-suppression or nullable attributes enter the accessible surface.
3. Run the three drafted focused tests. They cover construction, null and reference-preserving mutation, typed dispatch, null sender, exception identity, wrong-delegate rejection, and exact accessible reflection shape.
4. Measure the complete new product file at at least 98% executable line coverage. The authored source has no conditional branch; branch coverage is N/A only if the final PE/PDB denominator is zero. Run the existing Ribbon loader/package and SDK regression gates before integration.

The proposal establishes only this passive carrier/delegate behavior. It does not establish key-tip display/access service behavior, routed registration, Ribbon controls, popup dismissal, cloning, dependency-property data definitions, layout or Windows UI behavior.
