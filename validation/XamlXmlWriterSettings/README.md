# XamlXmlWriterSettings validation

This fixture validates the selected public/protected `System.Xaml.XamlXmlWriterSettings` contract and its settings behavior. The accepted source is [XamlXmlWriterSettings.cs](../../src/RPF.System.Xaml/XamlXmlWriterSettings.cs); the consumer contract is described in [the API guide](../../docs/xaml-xml-writer-settings.md).

`Metadata` reads target assemblies exclusively through `MetadataLoadContext`; Microsoft reference assemblies are never executed. It compares the full selected shape against Microsoft Windows Desktop reference 10.0.13, including assembly-qualified identities, class/member flags, inheritance, interfaces, constructors, exposed fields/events, attributes and arguments, accessor signatures, parameter flags/defaults/modifiers, and nullable trees. Both the worker and independent root metadata diffs are empty. In particular, the declared parameterless nonvirtual `Copy()` returns `XamlXmlWriterSettings` with oblivious (`Unknown`) nullable metadata; there is no declared copy constructor.

`Caller` compiles against the 10.0.13 canonical reference. `Probe` runs the same caller bytes against the genuine System.Xaml 10.0.12 runtime oracle and the frozen RPF actor. The observation comparison removes only target file identity and hash; assembly identity, caller hash, values, types, and exceptions remain compared. The runtime diff is empty. Observations cover defaults, all Boolean combinations, resetting either flag, independent instances, copying default and changed values, canonical XML settings returned from derived instances without derived state, independent source/copy mutation, base settings construction (including null), and null receiver property/copy exceptions.

`FocusedTests` passed 5/5 independently at root: defaults and independent instances; independent mutation and reset; inheritance and base construction; copies preserving flags while discarding derived state, including repeated copies; and public metadata. Each test checks and records the loaded actor path and MVID. The launch compares and hashes the runner DLL/PDB against the frozen actor before and after tests, verifies source/actor/oracle/reference inputs, and pins the canonical caller before and after both probes. These guards bind the results to the accepted actor rather than an incidental build output.

Root changed-file coverage passed the 98% gate with 11/11 executable lines (100%). There are 0/0 branches; branch coverage is not applicable, not 100%. Whole-assembly coverage printed by the test runner is not the changed-file gate.

Accepted identities:

| Input | SHA-256 |
| --- | --- |
| `src/RPF.System.Xaml/XamlXmlWriterSettings.cs` | `986f90dd0633394426895e97059b1b29830be920797c5b44b89cfd4ef5ac3438` |
| RPF `System.Xaml.dll` | `c50a40c88ca2c8f5a40caf2b5d703f4be4f7ac8e42eda9eca11da7012b6f56e5` |
| RPF `System.Xaml.pdb` | `44aa3705666df5362be390eb8f67816df177132e508ea75e92701417e913021c` |
| Canonical caller | `891471c3f1df3efc6d4fe20e34b27c824f4f783c894954673c4985965f5d17e3` |

The actor MVID is `97c12eb9-b624-4ede-b3e1-d298241ed7c4`. The strict product build succeeded in 6.63 seconds with 0 warnings and 0 errors. An earlier actor without `Copy()` was rejected before acceptance; its preliminary checks must not be read as a completed-contract result.

Retained evidence:

- [Worker records](records/worker/): full metadata and runtime comparisons, caller/input hashes, runtime guards, focused log, compressed coverage, and receipt.
- [Root records](records/root/): independently produced metadata/runtime comparisons, hashes, per-test runtime guards, focused log, and changed-file coverage receipt.
- [Records](records/): canonical reference metadata, genuine runtime observations and caller provenance, source freeze and fixture input pins, and retained product build evidence.
- Original independent run: `artifacts/xaml-xml-writer-settings-composed-v7/root-review`; summary: `artifacts/root-xaml-xml-writer-settings-review-v7.log`; strict product build: `artifacts/xaml-xml-writer-settings-composed-v7/build.log`.

To repeat against an already built frozen actor in the prepared workspace, run:

```bash
bash validation/XamlXmlWriterSettings/run.sh /absolute/path/to/new-evidence /absolute/path/to/System.Xaml.dll
```

Use a fresh evidence destination. The script verifies the frozen source, builds only the validation projects with product project references disabled, compares metadata and runtime behavior, verifies caller and actor provenance, runs focused tests, and applies the changed-file coverage gate. Its configured reference, oracle, and SDK paths must already exist. This fixture establishes settings API and behavior parity; XML writer pipeline integration and actual output closing are outside its scope.
