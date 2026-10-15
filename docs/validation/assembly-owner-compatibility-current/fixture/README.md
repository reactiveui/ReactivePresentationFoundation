# Assembly-owner fixture baseline

An unchanged fixture compiled against genuine `Microsoft.WindowsDesktop.App.Ref 10.0.13` fails all **11 isolated type-owner probes** and **10 field/constructor/getter/delegate/constant probes** with `TypeLoadException` on the sealed combined RPF closure. Recompiling the identical `Cases.cs` source directly against the six sealed RPF DLLs passes all 21 cases. This demonstrates a binary assembly-owner obstacle that successful source recompilation does not cover.

The fixture uses original SDK type names with no aliases, adapters or rewriting. Its TypeRef scopes were read from metadata and match these true WPF owners:

| WPF owner | Existing RPF defining assembly | Types |
| --- | --- | --- |
| PresentationFramework | RPF.WindowsBase | CornerRadius, PropertyPath, Thickness |
| PresentationFramework | PresentationCore | RoutedPropertyChangedEventArgs&lt;T&gt;, RoutedPropertyChangedEventHandler&lt;T&gt; |
| PresentationCore | PresentationFramework | Clipboard, DataFormats, DataObject, IDataObject, TextDataFormat |
| WindowsBase | PresentationCore | System.Windows.Input.Key |

Every case runs in its own process through the unchanged existing FrameworkName portable host and compatibility loader. The host, candidate runtime and original fixture hashes remain unchanged. The five main runtime DLLs plus RPF.Core exactly match `../inputs.json` and the completed sealed gate manifest. The Clipboard case only loads the type; it performs no OS clipboard operation. Enum probes compare public constants through reflection because ordinary enum values are embedded in IL and alone would not force a type load.

Baseline observations are in `genuine-observations.json` and `recompiled-observations.json`; individual JSON, exit codes and logs remain under `observations`. `genuine-typerefs-memberrefs.json` retains TypeRefs and MemberRef signature blobs. Microsoft implementation bodies were never read.

Ownership-repair acceptance is **11 owner probes and 9 existing-member probes passing**, with `UsePropertyPath` changing from `TypeLoadException` to `MissingMethodException`: the genuine fixture references `.ctor(string, object[])`, while the sealed/current RPF API only has `.ctor(string)`. Preserve this known residual instead of changing the original fixture or adding a constructor in the ownership slice. The clipboard/data types need canonical PresentationCore compilation with PresentationFramework backward forwards: a simple PresentationCore-to-PresentationFramework forward would create a project cycle. Ownership repair also does not repair the separate `Thickness`/`CornerRadius` init-only setter signatures or other missing members. No full type or behavioral compatibility is claimed.

An earlier frozen proposal table incorrectly listed RPF.WindowsBase as the five clipboard/data types' baseline owner. The raw candidate declaration snapshots and isolated runtime observations were correct. The first proposed product build failed five CS0234 errors and was retained. The corrected row above comes directly from those raw metadata records; no baseline fixture or runtime binary changed.

The RPF-source-compiled inspector initially had one nullable diagnostic; its explicit checked-inner-exception annotation was corrected and both final fixture builds passed with zero warnings/errors. The first failure log is retained. No product build occurred in the baseline phase.
