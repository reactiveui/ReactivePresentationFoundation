# Windows verification for increment 290

The complete Release solution build passed with zero warnings and errors. The verification command produced all 39 first-party packages at `0.1.0-preview.0.1232`, built the SDK consumers and native baselines, and executed all 43 configured test modules.

The first complete suite finished with 16,594 passed, one failed and 30 prerequisite/platform skips (16,625 total). The failing Calendar constructor test scanned raw bytes for the call opcode and interpreted a byte inside an operand as another instruction. Its decoder now advances over complete instructions and retains the exact base-constructor, RemovedDate, AddedDate ordering. A regression places a call-looking byte inside an integer operand. Additional Debug checks now require the exact compiler-generated private-field debugger attribute; Release retains the pinned runtime field-attribute contract. No product code changed for these test repairs.

Fresh strict Debug and Release Presentation test builds passed on both targets. All seven Calendar tests passed in all four Windows configurations. The complete corrected Presentation modules then passed 5,702 tests each, with one native-dialog prerequisite skip each. Replacing those two earlier module results gives **16,595 passed, zero failed and 30 skips across all 43 modules**. This is a reconciled module result, not a claim that the initial canonical command exited successfully. [Final module counts](windows-final-modules.tsv) identify the exact evidence for each module.

The repaired Calendar class also passed **7/7 on Fedora Release for each target**. The snapshot initially held an older inline-insertion test with an ambiguous null constructor argument; copying the already committed, explicitly typed current fixture corrected that stale build input. The accepted scoped builds retain their MinVer no-Git-directory warning. A preliminary shell wrapper had a CRLF terminator and failed before building; the accepted LF wrapper and build/test identities are archived. Neither preliminary attempt is counted as a passing gate.

The separate repository smoke command rebuilt and passed all four packaged application routes: .NET 10 portable/native WPF and .NET 11 portable/native WPF, **five tests each**, zero failures/skips. A redundant outer invocation was cancelled after that complete four-route command exited zero; it is excluded from the accepted gates.

Commands:

```powershell
dotnet run tools/Build.cs -- verify
# The command above exposes the decoder failure; its other module results remain distinct.
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Debug -p:BuildProjectReferences=false -m:1 -nr:false
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -p:BuildProjectReferences=false -m:1 -nr:false
# Execute each freshly built target DLL for the Calendar class, then each Release DLL without a filter.
dotnet run tools/Build.cs -- smoke
```

The archive includes the initial canonical transcript, final Presentation and Calendar transcripts, the complete accepted smoke matrix, compiler-field metadata observations and raw executed Windows source inputs. The source hashes describe those raw inputs; Git's LF normalization can give the committed text different byte hashes. Archive manifests describe archived bytes, not an assertion that every loose text file preserves Windows line endings.

These gates verify this storage increment and the existing tested surface. They do not establish complete WPF, physical-device or whole-framework Native AOT parity. Run physical storage, live deferred event arguments and native publication integration remain required next work.
