# Children browsability: native evidence and pending implementation

The user subsequently authorized the required member-local SST1482 override on
2026-10-26. The attribute has been restored in the working tree for children320
validation. Its expanded native controls found a VisualBrush inheritance-mentor
runtime gap; a retained TUnit regression currently fails while the other six
focused cases pass. The attribute has not yet been shipped. The original
pre-approval snapshot and evidence below remain historical records.

Status: **not implemented in the shipped assemblies**. `PendingAttribute.cs` and
`PendingTests.cs` preserve the reviewable C# work outside production and test
compilation. No RPF passing result is claimed for this cohort.

The exact native contract exposes a mutable `IncludeDescendants` property and a
hash derived from that property's current value. The strict RPF build rejects
this native behavior with SST1482. A user decision is pending on a narrowly
documented parity exception; no suppression has been added. The other initial
compiler/analyzer diagnostics were corrected. Moving the pending files here
keeps unrelated parity work buildable while preserving this decision.

The native console probe produces **27 identical rows** on installed WPF
net10.0-windows and isolated WPF net11.0-windows. It covers assembly placement,
all six declared public members, type flags and AttributeUsage, default/equality/
mutable hash behavior, direct/deep logical ownership, detachment, document Run
ownership, raw visual/content bridges, logical-versus-visual priority, UI parent
override acceptance and one isolated callback invocation, and null argument names.

SHA256 of the raw output:
`B5AD232F3D38C0B518779E4406EDC40D9F7299D02D7C316974C62841024D69D3`.

To reproduce, copy only `Program.cs` and `Native.csproj` to an isolated scratch
directory outside this checkout. Build Release using the pinned SDK from
source305, then execute each target with its matching Microsoft WindowsDesktop
runtime. The project explicitly excludes the pending source/test files.

The parent route selects logical FE/FCE ownership first, then skips core visual,
3D visual or content bridge nodes to the nearest framework object. FE additionally
tries its UI parent override; FE/FCE can use inheritance-context mentors. Raw
objects do not acquire that mentor fallback. The pending C# implementation follows
these distinct routes instead of treating every raw visual edge as a framework
parent. Additional mentor, UI callback exception/reentry and 3D integration tests
remain necessary before acceptance.

Primary sources:

- [WPF attribute](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/AttachedPropertyBrowsableForChildrenAttribute.cs)
- [Framework parent route](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/FrameworkObject.cs)
