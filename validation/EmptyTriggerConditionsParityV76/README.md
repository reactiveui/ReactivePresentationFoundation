# Empty setter conjunction compilation

Canonical pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
MultiTrigger.cs and MultiDataTrigger.cs construct condition arrays from the
collection count, including zero. StyleHelper.cs setter lookup initializes the
match to true before testing existing conditions. Empty setter conjunctions
therefore apply unconditionally. Separate empty-condition action state is outside
this scope.

The compiler now accepts omitted and explicit empty Conditions for both types.
Unused private counting was removed; malformed condition children remain invalid.
Four actual generated consumers verify initial activation, unrelated changes,
style retirement and reassignment. Existing runtime snapshot tests remain the
evidence for mutable empty public collections after sealing.

All 111 SDK cases in ten groups pass without skips; compiler and SDK tests build
with strict analyzers, zero warnings and errors. This section changes no runtime
source. See [receipts](../../docs/compatibility-receipts/empty76/README.md).
Trigger actions and full WPF compatibility remain incomplete.
