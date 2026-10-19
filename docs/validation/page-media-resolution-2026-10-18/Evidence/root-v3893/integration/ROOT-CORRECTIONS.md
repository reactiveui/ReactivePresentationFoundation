# Root execution corrections

The sealed preparation exposed seven execution-time defects. Root corrected each before the admitted run:

1. all six carrier constructor summaries now use the repository's required `Initializes a new instance...` form;
2. the focused fixture clears the inherited single target and declares net8.0, net9.0, net10.0, and net11.0;
3. the focused fixture disables default compile discovery and compiles only `Contracts.cs`, preventing the shared caller from entering the TUnit test actor;
4. the focused assertions use named local constants so the strict analyzer build stays warning-free;
5. the three fixture projects use a local `Directory.Build.props` with project-specific intermediate paths, and the caller projects disable product analyzers while retaining warnings-as-errors;
6. the caller metadata tool fixes a local-name collision and compares the twelve carrier-scoped constructor/getter MemberRefs; C# scopes both `ToString` calls to `System.Object`, while the executable callers separately exercise both overrides;
7. the carrier metadata tool targets net11.0 so its SDK-provided `MetadataLoadContext` matches the active .NET 11 SDK, while it continues to inspect the pinned WPF 10.0.13 and four candidate actors without loading them.

The isolated package caller maps only `RPF.ReachFramework` to the fresh local feed and maps the SDK framework packs to NuGet.org. Its fresh package cache and assets file prove the package-under-test came from the local feed.
