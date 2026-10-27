# Items-host designation and generator prerequisites (328)

Panel exposes native IsItemsHostProperty, the bool wrapper and protected virtual OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost). Metadata defaults false and sets NotDataBindable without layout/inheritance flags. The wrapper carries Bindable(false)/Category("Behavior"), and Panel carries Localizability(Ignore). The accepted flag and hidden logical view are visible before the protected hook executes; repeated effective assignments do not invoke it again.

Standalone designation rejects Children/InternalChildren access without allocating a collection. It hides logical enumeration while preserving cached manual children and their logical parents. A previously obtained manual collection remains writable, and switching the flag off restores that same collection and enumeration. Markup AddChild rejects a designated host independently of generator connection, preserving the native missing-owner versus explicit-child errors.

UIElementCollection mutations now delegate to nonvirtual internal cores that preserve the existing logical/visual, validation, callback and layout phases. This prepares dedicated generator writes without granting application callbacks an ambient public-write bypass. Public signatures and virtual dispatch remain unchanged. The generator restriction itself is not implemented by this increment.

## Verified cohort

The same C# core probe emits 12 identical rows for native WPF and fresh RPF on net10/net11. Original CRLF UTF-8 SHA256 for all four outputs: `D511C4C6A20972C3EC946EA89C9EB56AF7971BE5978B233DEF2BE2D17366739E`. Both scratch builds and the fresh Release Presentation module build have zero warnings/errors. Copy a core project and Program.cs into an isolated scratch directory; native requires Windows WPF, while Rpf.csproj references fresh framework/supporting outputs with checkout paths that need adjustment elsewhere.

Seven new TUnit tests pass. Each full Presentation run records 6029 passed, one existing Windows symlink privilege failure in SymbolicLinksRespectDereferenceOption and one expected native-dialog skip. Scenarios were preserved, with no new suppressions. MTP reports no missed lines/branches for Panel.ItemsHost.cs; UIElementCollection retains 14 missed lines. This file-level evidence does not establish full coverage or complete generated-panel parity. Logs/reports: `C:/Temp/rpf-host328-fourth-build.log`, `C:/Temp/rpf-host328-<TFM>-tests.log`, corresponding results directories and `C:/Temp/rpf-host328-probe-build.log`.

## Required owned-generator work

The owned-controls folder is native-only evidence: 50 output rows agree across native net10/net11, with zero build warnings/errors and no displayed desktop window. It disproves several tempting shortcuts:

- Enabling an owned templated host clears a precached manual collection; first owned access replaces it through the virtual factory with null logical parent.
- Disabling an owned host clears generated children but retains the generated collection. Subsequent additions are visual-only. Reenabling clears those additions and regenerates using that collection.
- A first owned factory exception leaves the generator connected. The next access does not simply retry the factory: a fresh panel retains null, while a precached panel retains its emptied manual collection. Off/on permits recovery.
- Disabling in the factory prevents preparation. Disabling during preparation still produces two preparation calls and leaves one child in this two-item control. An unconditional stale-generation cancellation rule would differ from native WPF.

Current RPF admits direct ItemsControl template provenance in its owner check, but still uses the manual collection path there. The base hook does not yet connect/retire a generator. ItemsPresenter/group owner resolution, GetItemsOwner, actual null-logical collections, public mutation guards, streaming generator order and group/tab/popup/template lifecycles remain incomplete. Existing coordinators have not yet switched to the new internal methods. Preserve these failures and native observations while implementing the full lifecycle; do not claim that designation alone represents actual generator ownership.

The independent context-walk/initialization gaps in walk328-preflight remain reproducible against the integrated inheritance330 source. Ordinary metadata callback/default isolation and strict AOT diagnostics from mentor330 also remain separate work.

Official cross-checks: [Panel](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Panel.cs), [UIElementCollection](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/UIElementCollection.cs) and [ItemsControl owner lookup](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs). Pinned native controls are the authority for this cohort.
