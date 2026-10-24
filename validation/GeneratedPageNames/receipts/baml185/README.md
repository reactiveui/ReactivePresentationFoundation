# Genuine BAML complex-property fixture

The unchanged Shared NamesPage.xaml and C# compile with Microsoft's WPF reference
pack 10.0.13 on this Linux machine. The Debug DLL and BAML were copied and hashed
before loader edits. `frozen-inputs.json` records those inputs. The unavailable
historical Release actor is not represented as recovered or byte-identical.

All four unchanged public Entry methods run through the existing adapter and
real WpfCompatibilityHost in a private assembly context. Before the change each
fails PropertyComplexStart at offset 845. Afterward each returns marker 31 with
no target or observer error, and the original generated actor hash is unchanged:

- ProbeGeneratedFieldsControl
- ProbeNamesBeforeLayout
- ProbeOriginalNameAlias
- ProbeForwardElementName

The observation JSON records the actual framework identities, hashes, paths and
contexts. `loader-only-closure-hashes.json` shows the first loader-only success
for these probes. The final `closure-hashes.json` verifies that only RPF.Baml and
PresentationFramework change relative to that frozen baseline; the latter adds
the separately tested BindingOperations template-query correction. All other
framework/adapter DLL bytes are retained. No genuine actor, generated connector,
BAML input or shared caller source is rewritten for success.

The loader uses explicit element/property scopes, assigns completed object
values to the correct owner, installs Binding expressions through the runtime,
and retains ControlTemplate visual definitions as FrameworkElementFactory trees.
Template instances are created later. Template names do not enter the page scope;
unsupported deferred template connection IDs fail explicitly. Optimized type
references and this fixture's TemplateBinding record use the canonical wire
payloads from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

Strict net10.0 Debug loader, test, reference fixture, adapter and host builds pass
with zero warnings/errors. The full BAML TUnit cohort passes 24 cases, including
14 new cases: four positive behaviors and ten malformed/unsupported cases. The
new test embeds the exact 1,195 genuine BAML bytes as C# text and checks SHA-256.
Template materialization checks seal the definition before LoadContent, retain
independent instances, apply the template, verify live content updates, and assert
that TemplateBinding is not exposed as an ordinary/local Binding.

Scope remains bounded: arbitrary BAML records/markup extensions, deferred style
connector callbacks, and general parameterized/attached-property binding paths
are incomplete. Compiled TemplateBinding validates its source owner/property and
uses the existing source compiler's property-name lowering and template marker.
It does not add the missing public TemplateBindingExtension API or repair the
binding engine's general PropertyPath.PathParameters observation. The latter has
its own durable queue item. Native Windows/macOS, pixel equivalence, arbitrary
prebuilt applications and full WPF parity are not established by this fixture.
Required reactive-memory, multi-agent and TUnit MCP tools were unavailable;
direct collaboration and local TUnit tooling were used.

The JIT-only resource inspection independently confirms that the unchanged DLL's
embedded namespage.baml exactly matches the frozen/test bytes. Actual actor logs
retain the generated DLL path, hash and private-context identity for each probe.
This dynamic resource inspection does not claim trim or Native AOT acceptance.
