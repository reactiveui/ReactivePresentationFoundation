# Initializer scope resolver (source only)

Build and execute only after independent review. This project uses net11.0 and framework libraries only; it never loads or executes the product assembly.

```text
dotnet build InitializerScope/InitializerScope.csproj
dotnet run --no-build --project InitializerScope/InitializerScope.csproj -- NEWOUT "$ACTOR/PresentationFramework.dll" "$ACTOR/PresentationFramework.pdb" "$PRODUCER_SOURCE_ROOT"
```

Run these commands from the fixture directory. Set ACTOR to the verified product closure and PRODUCER_SOURCE_ROOT to the original absolute producer source root recorded in the PDB, confirmed by the root reviewer; that root must not be inferred or substituted. NEWOUT must not exist. All validation completes before output creation. A write failure can leave partial output and requires a fresh NEWOUT. The local Directory.Build.props isolates this standalone resolver from the parent fixture's net10.0 runtime policy. Program.cs and InitializerScope.csproj are retained byte-for-byte from the executed v2228 scope helper.

Expected census: four exact logical types' static constructors and all nested methods named `<.cctor>*`: Control has two callbacks, TextElement has one, FrameworkContentElement and ToolTip have none, for seven methods total. Unknown counts fail closed. Selection includes every visible sequence point interval of each complete method, merges overlapping intervals (not merely adjacent intervals), and requires precisely these six source anchors under `src/RPF.PresentationFramework/`: `Control.cs`, `Control.ContentAlignment.cs`, `FrameworkContentElement.cs`, `FrameworkContentElement.Names.cs`, `Documents/TextElement.cs`, and `ToolTip.cs`.

`scope.json` has the existing coverage tool's `{files:[{path,ranges:[{start,end}]}]}` shape. `receipt.json` records full PE/PDB identity and checksum validation, file hashes, method tokens, declaring types, readable complete RVA IL hashes, and every sequence point including hidden offsets. It supplements the external all-source PDB audit; it does not independently verify source file content hashes. Hidden points and compiler cache branches can lack separate source anchors, so these ranges cannot establish whole-method or branch execution coverage. They must not be narrowed to changed lines.

No build, execution, or tests were performed by the preparing agent.
