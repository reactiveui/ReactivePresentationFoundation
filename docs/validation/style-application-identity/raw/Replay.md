# Read-only replay inputs

Candidate product SHA256: f9d4b95de4ce5a97ac2c45feee597476461dc67d4aa005e9c8dac7258c25b01b.
Frozen source snapshot: /dev/shm/style-application-current-source-stage (manifest bb4bd1dec2783319f1033f1a2789d62b8fae65553fcbdf36d04d08948757dd2a).
No compiler lease is required for these runtime replays.

From /workspace/ReactivePresentationFoundation/artifacts/style-application-current-evidence, verify:

    sha256sum -c candidate-observer-before.sha256 style-fixtures-before.sha256 allocation-closures-before.sha256

Run the identical fd71 observer once per fresh process, with one argument from this list:

    explicit equal chain
    implicit equal chain
    content equal chain
    explicit throwing hash
    implicit throwing hash

Command:

    DOTNET_GCHeapHardLimit=0x10000000 dotnet candidate-observer/Probe.dll '<case name>'

The corresponding control is baseline-observer/Probe.dll. Actual control fails all five; candidate passes all five.
The source is archived under the clone's docs/validation/style-application-identity/observer-inputs, and the v1 history remains separately preserved.

The unchanged genuine Style fixture and previously compiled actual SDK Page run together:

    DOTNET_GCHeapHardLimit=0x10000000 dotnet candidate-style-fixture/StyleSetters.PortableHost.dll

Read candidate-style-fixture/observed.json: passed true, marker43, ordinary42, triggered84, restored42, sealedGraph true. The control command uses baseline-style-fixture. No new SDK source compilation is claimed.

The unchanged c800 allocation observer may be replayed from baseline-allocation/StyleSetterEvidence.dll and candidate-allocation/StyleSetterEvidence.dll with the same 256 MiB runtime cap. Two alternating fresh process pairs are already in 015-*; no timing is collected and forced resource refresh is unmeasured.

The final strict test assembly is /workspace/ReactivePresentationFoundation/artifacts/style-application-current-d08565f3/tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll. Selected treenode filter is /*/*/StyleApplicationIdentityTests/* (7 cases); the complete assembly passes1250/1250 without skips. Its test-runtime-before.sha256 ledger uses paths relative to that clone.

Before/after product source checks run from /workspace/ReactivePresentationFoundation/artifacts/style-application-current-d08565f3:

    sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/style-application-current-evidence/candidate-common-inputs.sha256 /workspace/ReactivePresentationFoundation/artifacts/style-application-current-evidence/candidate-feature-sources-final.sha256

These cover all1138 common inputs and the final three feature files. The control ledger and exact common-input-delta.diff establish that only two product hashes changed (three comparer expressions); the test file is new. Source-only downstream logical composition must apply those expressions to its current FE/FCE files, preserving logical changes.
