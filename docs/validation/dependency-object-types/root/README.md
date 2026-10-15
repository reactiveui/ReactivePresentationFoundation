# Current descriptor integration

Parent: `bc1c0a378514613b8ddf4792aff23d00b4f1ba38`. This snapshot preserves canonical named arguments and nullable extension contracts, name scopes, binding/resource behavior, dispatcher lifetime and AngleSharp 1.8.5.

RPF.WindowsBase, its facade and PresentationFramework build strictly with zero warnings/errors. The remaining Core, System.Xaml and PresentationCore families are retained unchanged. `products.sha256` identifies all 18 actual DLL/PDB/XML files. Actual WB SHA256 is `5a584b1fad3a6f485e3b52515880b1cb2acc3683ac1d828147fa3c29f824d71c`, PF is `d64db9845313859e989895709ba6e1de41e3e81f62362ea6d432e6cee3bb1505`. All 517 product source/project inputs and all 18 products retain their hashes after execution.

| Linux actor | Compilation | Passed | Failed / skipped |
| --- | --- | ---: | ---: |
| WindowsBase | Fresh strict build, including six descriptor cases | 158 | 0 / 0 |
| Presentation | Retained current named-argument actor | 1,484 | 0 / 0 |
| Skia rendering | Retained current rendering actor | 159 | 0 / 0 |
| **Total** | | **1,801** | **0 / 0** |

The six descriptor tests cover genuinely fresh concurrent type initialization, hierarchy/comparisons, actual owner/override/read-only metadata, invalid arguments and collectible type lifetime including constructed generics. They are not six additional runs of a preexisting actor. The two retained actors execute over the new complete 18-product closure; they are not described as fresh compilations or new cases.

To avoid copying hundreds of megabytes of unused native debug assets, immutable files from frozen prior test runtimes are hardlinked into new staging directories. All 18 candidate products are copied separately into previously absent paths; generated prior `artifacts` outputs are excluded. Test runs cannot overwrite a previous product through those links. Complete staged-runtime hashes pass afterward.

The physically unchanged nullable fixture compiles strictly against these actual products. That original candidate project uses Microsoft.NET.Sdk and proves the pinned nullable declaration boundary. The separate actual RPF `SourceSdk` project, added during root integration, links the same unchanged nullable caller plus the original reference runtime caller and proves SDK substitution with zero warnings/errors. Its private-runtime observations and exact reference paths are recorded in the adjacent independent review.

Independent checks match the canonical 12-row class shape, new getter/metadata overload declarations and 11 new nullable method/accessor rows. Both the unchanged genuine reference caller and newly built actual SDK caller execute all eight original identity/hierarchy/metadata/allocation entries coherently. Ordinary DO construction remains 120 B/object; warmed descriptor/getter/metadata/property operations allocate 0 B. These observations establish no native WPF speed ranking.

Raw test logs, numeric exits, strict build logs, actor/source/product identities, TRX counters and raw TRX hashes are retained here. Complete binaries/runtimes and full reports remain in ignored `artifacts/dependency-object-types-root`. Native Windows/macOS execution and broader dependency-property compatibility remain separate work.
