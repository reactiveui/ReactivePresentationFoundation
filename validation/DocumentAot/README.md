# Document Native AOT smoke tests

This standalone TUnit project exercises inline `FixedDocument` and
`FixedDocumentSequence` pagination and directly created serializer descriptor
metadata. It does not cover XAML or external document loading, plugin discovery,
or the complete document API. It is not included in the solution test run.

From the repository root on Windows, run the tests with the JIT using:

```powershell
dotnet test --project validation/DocumentAot/DocumentAot.csproj -c Release -p:PublishAot=false -p:RPFWpfGeneratorRoot="$PWD/validation/local-results/document-review-new/win-generators" --artifacts-path validation/local-results/document-review-new/jit-artifacts
```

To publish a Windows x64 Native AOT test executable and, if publishing succeeds,
run it:

```powershell
dotnet publish validation/DocumentAot/DocumentAot.csproj -c Release -r win-x64 -p:RPFWpfGeneratorRoot="$PWD/validation/local-results/document-review-new/win-generators" --artifacts-path validation/local-results/document-review-new/artifacts -o validation/local-results/document-review-new/publish
./validation/local-results/document-review-new/publish/DocumentAot.exe
```

On 2026-11-10, the Native AOT publish reported errors in generated runtime and
schema registrations and in XAML reflection paths. Examples include IL3050 for
`Enum.GetValues(Type)` and dynamically constructed arrays, and IL2111 and
IL2026 for reflection and trimming requirements. These diagnostics must be
resolved before this probe can establish whether its cases run under Native AOT.
A successful JIT test run does not establish Native AOT support.
The JIT tests passed all three cases on Windows and Fedora on 2026-11-10. The
Windows run used the default generator output location rather than the isolated
location above.
