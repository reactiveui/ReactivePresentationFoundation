# Transform group compatibility

This section follows `dotnet/wpf` v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`, `TransformGroup.cs` and
`Generated/TransformGroup.cs` in PresentationCore's media implementation.

`Children` is the content property. Its metadata supplies a frozen empty prototype
through the shared Freezable default factory. An instance gets a stable, mutable,
per-owner default on access; reading does not create a local dependency-property
value. The first mutation promotes the default. Clearing or replacing the
property retires that default's ownership, so later edits to a retired collection
do not restore the former local value.

`Value` enforces read access, returns the identity matrix for null or empty
children, and multiplies child matrices in order. Its first matrix comes directly
from the first child, matching WPF's construction. Declared public and protected
reference slots use WPF's oblivious nullable metadata.

Cloning and freezing use the existing Freezable graph implementation and the
[transform collection lifecycle](transform-collection-compatibility.md). This
section does not add compositor channels or establish broader native WPF parity.
Validation is recorded separately after building and exercising these contracts.

Local Linux validation on 23 October 2026 passed 60 selected cases, including
implicit XAML children through `System.Xaml.XamlServices.Parse`. The final strict
build reports zero warnings or errors. The scoped declaration audit has no
missing or extra entries; all seven examined reference annotation entries now
match WPF, and the nullable caller compiles against both libraries with warnings
treated as errors. These audits exclude most raw custom attributes, recursive
annotations, assembly identity and native runtime equivalence. Content-property
metadata is separately asserted by a focused test.
See the [validation receipts](validation/transform-group-2026-10-23/tests.json).

The WPF `System.Windows.Markup.XamlReader` wrapper remains a separate missing API;
the parsing test exercises RPF's existing System.Xaml entry point.
