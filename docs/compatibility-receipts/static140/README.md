# CollectionViewSource static initialization

The type now carries the canonical BeforeFieldInit flag. Public dependency
property fields register through private field-initialization helpers instead
of an explicit static constructor. The private mutation keys are assigned
during registration and retained for all seven read-only properties. Public
fields remain static readonly; defaults, owner metadata and callbacks are
unchanged. No analyzer suppression is required.

Tests verify the type flag, all twelve public dependency-property fields,
read-only write rejection, writable requests and view replacement. This
supersedes the type-flag limitation in the type-selection receipt.

Authority: .NET WindowsDesktop 10.0.13 reference metadata and dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The selected class/member metadata
comparison is bounded evidence; provider-backed sources and full WPF runtime
parity remain separate work.

Linux x64 net10.0 validation: strict framework/test builds passed with zero
warnings/errors. Three new focused cases passed. The regression cohort passed
1,758 core cases plus 19 isolated implicit-style cases (1,777 unique total,
zero failures/skips); focused cases are included. Style isolation follows the
retained throwing-fixture limitation documented in currency123.

The rooted custom-view Native AOT smoke from viewtype132 was republished and
run in a fresh process against this section and exited successfully. The same
assembly IL2104 trimming warnings remain recorded; no full-framework or
unrooted-reflection AOT claim is made. No new suppressions were introduced.
