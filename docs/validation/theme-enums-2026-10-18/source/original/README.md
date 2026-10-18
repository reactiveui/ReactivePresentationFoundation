# Theme missing enums v3268 — source-only proposal

Seven enum declarations (51 literals) grouped into six physical canonical assembly owners. No live repository writes, projects, build changes, runtime attributes, backend code, managed execution, builds, tests, or Git operations were performed. Root review and owner admission remain required.

| Physical assembly owner | Declaration | Literals | Admission |
|---|---|---:|---|
| PresentationFramework.Aero | Microsoft.Windows.Themes.ScrollGlyph | 7 | Missing owner |
| PresentationFramework.Aero2 | Microsoft.Windows.Themes.ScrollGlyph | 7 | Missing owner |
| PresentationFramework.AeroLite | Microsoft.Windows.Themes.ScrollGlyph | 3 | Missing owner |
| PresentationFramework.Classic | Microsoft.Windows.Themes.ClassicBorderStyle | 17 | Missing owner |
| PresentationFramework.Luna | Microsoft.Windows.Themes.ScrollGlyph | 7 | Missing owner |
| PresentationFramework.Luna | Microsoft.Windows.Themes.ThemeColor | 3 | Missing owner |
| PresentationFramework.Royale | Microsoft.Windows.Themes.ScrollGlyph | 7 | Missing owner |

`proposal/<canonical owner>/` contains only enum declarations and source comments. Keep all owners separate: repeated full type names across these assemblies are genuine. AeroLite has no arrow members; its grippers have values 1 and 2, unlike other ScrollGlyph owners (5 and 6). These declarations must not be inserted into RPF.PresentationFramework or deduplicated by full type name.

Repository inspection of `/workspace/ReactivePresentationFoundation/src` and `/workspace/ReactivePresentationFoundation/schema` found no theme-owner project, no Microsoft.Windows.Themes namespace, and no declarations of these enum names. The only matching owner-name text was a Luna example in ResourceDictionaryLocation documentation. Project and assembly-name listings and the search result are retained under evidence. The existing PresentationFramework project is a different canonical owner. All six need explicit owner admission; no project scaffolding or backend stubs are proposed here.

## Provenance

Inventory: `/workspace/scratch/wpf-enum-inventory-v3249/inventory.json`, SHA256 `478d15f63f3fea4885e1344e481fd8ee921b8725d50698ce49c0ff981d3c375e`. Candidate manifest SHA256 `c37724a5d89acff29cc605a9889ed7467131a6fdfaac126220436d5ab27b1af4`.

Inventory genuine references: Microsoft.WindowsDesktop.App.Ref 10.0.13, `ref/net10.0`; relevant DLL/XML paths, lengths and hashes are retained in `evidence/genuine-owner-inputs.json`. `evidence/missing7.json` retains the exact seven missing records, including literal values, Int32 backing signatures, empty custom-attribute lists, and absent-owner status. These records report all seven missing everywhere and all six candidate owners explicitly listed but without input. They are metadata evidence, not runtime proof.

Pinned source: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied checkout `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Source prefix: `src/Microsoft.DotNet.Wpf/src/Themes/`.

For Aero, Aero2, AeroLite, Luna and Royale, `proposal/<owner>/ScrollGlyph.cs` is a byte-for-byte copy of `<owner>/Microsoft/Windows/Themes/ScrollGlyph.cs` in the pinned checkout. Full upstream copies are also retained under `upstream/`.

ClassicBorderStyle is extracted verbatim from `<PresentationFramework.Classic>/Microsoft/Windows/Themes/ClassicBorderDecorator.cs`: original license lines 1–2, namespace opening and enum/docs lines 12–106, then a namespace closing brace. Only unrelated using directives and the rendering class were omitted. Full source retained in `upstream/PresentationFramework.Classic/ClassicBorderDecorator.cs`.

ThemeColor is extracted verbatim from `<PresentationFramework.Luna>/Microsoft/Windows/Themes/ButtonChrome.cs`: original license lines 1–2, namespace opening and enum/docs lines 12–22, then a namespace closing brace. Only unrelated using directives and the rendering class were omitted. Full source retained in `upstream/PresentationFramework.Luna/ButtonChrome.cs`.

`LICENSE.TXT` is the full upstream MIT license. `SHA256SUMS` records all delivered files except itself, including complete original source files and extracted declarations. Original license headers and implicit enum member values are preserved. No attributes were added. Runtime attribute assessment is pending root proof against genuine runtime metadata; reference metadata here reports none.

Readiness: declaration source preparation complete; owner project admission, genuine runtime attribute proof, root metadata validation, and applicable coverage decisions remain pending. No Windows behavior or coverage claims are made.
