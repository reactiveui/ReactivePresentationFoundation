Native WPF probe, .NET 10 Windows, 2026-10-25.

Commands (run outside the repository so its Directory.Build.props does not apply):
$p = 'docs/compatibility-receipts/decorations215/current-coercion294/content-native'
$t = Join-Path $env:TEMP 'rpf-native-content294-agent'
New-Item -ItemType Directory -Force $t
Copy-Item "$p/Program.cs" $t
Copy-Item "$p/Native.csproj" $t
dotnet run --project "$t/Native.csproj" -c Release

Raw output: native-output.txt. Input SHA256 hashes: hashes.txt.
Indices refer to the supplied child argument list; -1 means no matching identity.
The probes establish logical adoption/enumeration only, not native visual projection parity.

Observed native behaviors:
- Enumeration captures effective Content even when the override omits or delays its base call.
- Each base call executes its supplied old/new transition, including stale outer hooks and saved/manual calls.
- Before-base and detach reentry can leave both obsolete and current children parented to the owner.
- Self attachment retires the old logical child before failing; enumeration still yields current self content.
- Foreign FE/FCE adoption transfers the logical parent while the old owner's Content/enumeration retain the child.
- An inherited DataContextChanged error during logical removal stops new-child adoption, retains raw/effective new content, and rethrows the original error.
- Assigning an already visually parented FE does not throw before layout. Actual ContentPresenter materialization subsequently throws ArgumentException in native WPF.

RPF changes match the scoped logical behaviors and defer eager visual attachment when a candidate still has a visual parent. They do not establish complete control/template/visual parity. In particular, RPF's shared visual-parent validation still throws InvalidOperationException during later materialization; native observed ArgumentException is recorded rather than claimed equivalent.

RPF scoped test commands (fresh build, warnings treated as errors by Directory.Build.props):
dotnet run --project tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 --no-restore -- --treenode-filter '/*/*/ContentControlLogicalOwnershipTests/*' --coverage --coverage-output-format cobertura --coverage-output artifacts/current-coercion294/content-native-net10.cobertura.xml
dotnet run --project tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net11.0 --no-restore -- --treenode-filter '/*/*/ContentControlLogicalOwnershipTests/*' --coverage --coverage-output-format cobertura --coverage-output artifacts/current-coercion294/content-native-net11.cobertura.xml

Mtpunittestmcp get_class_coverage read the net10 generated Cobertura report: ContentControl.cs 141/205 lines and 115/192 branches. This is coverage from the scoped tests, not a whole-project acceptance gate.
Results: net10.0 43 passed, 0 failed; net11.0 43 passed, 0 failed. No whole-solution gate was run by this delegated agent.
