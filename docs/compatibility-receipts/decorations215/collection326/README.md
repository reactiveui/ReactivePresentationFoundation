# UIElementCollection composition and tree-change reentry (326)

UIElementCollection now derives from Object and implements the native nongeneric IList/ICollection/IEnumerable surface. It exposes the public split-parent constructor, virtual collection members, void Remove, nongeneric GetEnumerator, and nonvirtual protected logical-parent hooks. Its actual VisualCollection supplies slots, enumeration, capacity and SyncRoot. Internal layout traversal uses a stack-only typed cursor without adding public generic interfaces.

Operations follow the observed native phases. Logical insertion and initialization precede visual insertion; nested Initialized insertion returns outer index1/nested index0. An invalid visual insertion can retain initialized/logical-only ownership. Replacing an occupied visual slot clears the old logical parent and then throws ArgumentException while retaining the old visual. Removal callbacks see the old count and disconnected null slot; a thrown callback stops compaction and later logical cleanup. VisualCollection.RemoveAt now supplies this single-removal prerequisite too. Existing regression scenarios remain, with expectations grounded in native controls rather than the former atomic transaction model.

FrameworkElement initializes the logical owner before adoption and the visual child after successful visual-parent publication. Logical removal updates the native logical-child flag only after successful publication. Null logical-child hooks return before dispatcher access. A synchronous top tree-change frame prevents covered nonleaf reentry from recomputing inherited values, while leaves and ordinary recursive local writes retain their notifications. Finally restores the previous frame after exceptions. Nine new TUnit inheritance cases include an independent inherited attached property, application exceptions, and later recovery. Eight additional collection API cases cover declarations, split ownership, actual SyncRoot, hooks and foreign access.

## Same-source native comparisons

Each program runs against Windows WPF and RPF on net10/net11. All four outputs within each row are identical before Git line-ending normalization. SHA256 values refer to the original CRLF UTF-8 files.

| Program | Rows | SHA256 |
| --- | ---: | --- |
| api | 61 | 0F2EACCDF4FB51761BEF3D7A1538D118B5613EDD84676E87641CE4330A669BDB |
| add | 12 | 9EE6A13E0088F86323627ED4F8FE1FABAB8F33E7CEDD4E2606D16414EB6CA9C2 |
| access | 2 | 0BD701052F1A14E17F6B5B7C964F3C278357E4DD02E818A147A619CD1AA9AEB2 |
| errors | 3 | 9F625E392BAFE235705B003F24ABD5F4C9E992B729D27CD1349496C54E21F7A7 |
| inheritance | 9 | 69BD3CAA1126BADF14398EC89E5A6DC6EB4CF79BB0AB8D2BE8CF0ACB5486F19D |

The automatic, panel and raw folders are supporting native-only controls for the retained initialization/ownership scenarios; they do not establish same-source RPF parity. Native Window.Content initialization was observed without showing a desktop window. Native projects require Windows WPF. Rpf.csproj records the scratch absolute repository reference and facade-removal/runtime-identity setup; adjust the repository path on another checkout. Build Native.csproj and Rpf.csproj into separate output/intermediate directories when replaying from one folder.

## Validation

Isolated SDK11.0.100-rc.3.26522.148; Release module builds, net10.0/net11.0. Core and changed consumer builds have zero warnings/errors. TUnit assemblies run with `--coverage --coverage-output-format cobertura --report-trx`.

| Suite | net10.0 | net11.0 |
| --- | --- | --- |
| WindowsBase | 1094 passed | 1094 passed |
| Media | 119 passed | 119 passed |
| Presentation | 5950 passed, 1 failed, 1 skipped | 5950 passed, 1 failed, 1 skipped |
| Platform | 120 passed | superseded: stale execution, see correction below |
| Wpf.Skia | 408 passed | superseded: stale execution, see correction below |
| Linux.AtSpi | 42 passed, 4 skipped | superseded: stale execution, see correction below |

Presentation retains the existing SymbolicLinksRespectDereferenceOption failure caused by Windows symlink privilege and the expected native-dialog skip. Linux.AtSpi's four D-Bus tests require Linux/dbus-daemon. The historical net11 output attempted them from stale binaries; the corrected owner329 builds skip them on both targets on Windows. No tests were removed or suppressed. MTP inspected collection and logical-tree coverage: 13 and 19 missed lines respectively, with partial branches; this is not a full-coverage claim.

Validation correction, 2026-10-27: owner329 found that the cross-module portable command replaced the nearest tests/Directory.Build.props with a root-only import. It built net10 only, then executed stale net11 test binaries. The historical net11 Platform120, Skia363 and Linux.AtSpi42/fail4 outputs above are not fresh collection326 evidence. In particular, the old net11 D-Bus failures cannot establish a current test-runner defect. Preserve those logs as historical diagnostics, but use owner329's fresh matrix with CustomAfterMicrosoftCommonProps, which preserves the actual nearest project settings. The native comparison outputs remain recorded independently. The earlier root-only "dual-framework solution" override also did not preserve the complete target matrix; its failed build is not a dual-framework acceptance gate.

The portable net10 solution build passes with zero warnings/errors using singleton net10 runtime/Windows/platform framework properties. The portable dual-framework solution attempt reports 620 analyzer errors including unrelated OperationsDashboard sample sources; the default solution also requires the absent macOS workload. These broader builds do not establish full solution/net11/macOS acceptance. Logs and TRX/Cobertura reports remain under `C:/Temp/rpf-collection326-*` with core `*-final-*` names.

FrameworkParentChangeFirstErrorProbe builds with zero warnings/errors after its void Remove migration and target-typed object creation fix. FrameworkParentChangeVisualSample retains 41 analyzer errors in its existing Program/SampleScene structure, constants and expressions; its three void Remove call sites were migrated, but no successful sample build or visual acceptance is claimed.

## Explicit remaining work

- Generated/data-bound panels: implement IsItemsHost/IsDataBound ownership and native write rejection with an internal generator bypass, GetItemsOwner and CreateUIElementCollection integration. The current collection guard covers native unbound Panel dispatcher ordering only.
- Replace property-first context propagation with native node-first ordering; verify descendant exception state, split logical/visual route admission and removal, FrameworkContentElement roots and successful joint-removal flag completion. The frame introduced here addresses the captured reentrant roots, not full walker parity.
- Match initialization outside attachment: native unparented Measure does not initialize a root, and EndInit is node-only; current RPF layout/EndInit subtree behavior still differs. Verify raw attachment layout validity, same-parent logical reassertion and visual changes with an existing logical parent using independent native controls.
- Continue the wider API/mentor/resource/template/container, Linux/macOS and native AOT cohorts. This receipt does not certify complete WPF parity.

Official source cross-checks: [UIElementCollection](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/UIElementCollection.cs), [generated FrameworkElement](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Generated/FrameworkElement.cs), [TreeWalkHelper](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/TreeWalkHelper.cs), and [DescendentsWalkerBase](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/DescendentsWalkerBase.cs). Pinned native outputs are the behavioral authority for this cohort.
