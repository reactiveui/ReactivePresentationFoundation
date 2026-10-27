# ItemCollection supplementary metadata audit (api342)

This C# diagnostic supplements the frozen api340 base/member/interface-slot inventory. It adds raw parameter flags and default values, parameter and return custom attributes and modifiers, generic parameter constraints and attributes, named attribute arguments, field constants/modifiers and type layout/abstract/sealed flags. Attribute types are not filtered by visibility: internal compiler attributes can carry source-visible annotations. Attribute constructors are never executed.

The fixture is not a complete API acceptance gate. Use api340 for declared versus inherited members and explicit interface maps. Assembly identity, accessibility of referenced types, forwarded types, interface implementation metadata and arbitrary runtime behavior are outside this supplementary inventory. Generic/default-value serialization is implemented but this ItemCollection cohort does not exercise every possible metadata shape. Custom attributes use full type names without assembly versions; equal output alone does not prove semantic equivalence.

Both copied projects built in Release with zero warnings and zero errors. Native WPF outputs contain 429 lines and match across WindowsDesktop net10/net11; RPF outputs contain 347 lines and match across net10/net11. SHA256 of UTF-8 output after LF normalization:

- Native: `FBED93126743F792738FDE8CCEBE34CA7E37C1B324C0330F5C5A93A04E238B55`.
- RPF: `2D351099B8A9703F1158ACDD263079A0C275656649245BC440DDF088457A65E6`.

The implementations deliberately differ. The RPF snapshot reads existing built assemblies, which still expose the pre-migration generic collection base. It does **not** represent the uncommitted API341 migration. The production migration currently fails CA1725/SST1318 because native WPF parameter names differ from inherited/interface names. No new suppressions were applied and no migrated TUnit tests have run. Previously approved Panel and mutable-hash suppressions are separate decisions.

The RPF PresentationFramework input assembly SHA256 values were:

- net10: `98645F870E0C4BA8A053C772AFFA6CA76D5600F60D3B57BAF189FCD3E145D2C6`.
- net11: `108A8CB93BE89359EDA0C88E2291190E04584B379AC717FB5575124BEF00A666`.

## Reproduction

Copy Program.cs, native/Native.csproj and rpf/Rpf.csproj to an isolated directory outside the repository, preserving the relative paths. The RPF project references checkout-specific existing Release assemblies; rebuild the production code separately before using this fixture to assess a later implementation. Do not apply repository build props or analyzer suppressions to these diagnostic projects.

Parent replay used `C:/Temp/rpf-api342-replay`. Build both projects with `C:/Temp/rpf-dotnet-11-rc3/dotnet.exe build <project> -c Release`. Run native net10 with `C:/Program Files/dotnet/dotnet.exe`, native net11 with the temporary SDK host, and RPF with the corresponding runtime. Each executable writes its snapshot to stdout and shows no window. Normalize CRLF to LF before hashing. The checked-in diff compares the two net10 snapshots; differences are evidence, not a parity percentage.

An independent read-only review found the initial attribute-visibility filter could omit internal nullable metadata. The parent removed that filter before the final replay. No product implementation or tests changed in this commit. Full WPF parity and native AOT acceptance remain incomplete.
