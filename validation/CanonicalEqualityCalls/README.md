# Canonical equality source and binary calls

The same physical `Program.cs` compiles as a .NET 10 executable against either
genuine Microsoft WindowsDesktop 10.0.13 public references or RPF's actual
products. It checks named equality calls, equal/unequal behavior, both
RepeatBehavior operator parameter names, and zero public Rect readonly-method
or readonly-type attributes.

The independent .NET 11 metadata reader uses `MetadataLoadContext`; target
assemblies are metadata-only and their methods are not executed. It compares
the declared equality argument names and Rect readonly metadata against WPF
references. No implementation bodies or private members are inspected.

## Build and run

Prepare a fresh product directory containing these source-current Release
net10.0 files: `WindowsBase.dll` (the RPF facade), `RPF.WindowsBase.dll`,
`RPF.Core.dll`, `PresentationCore.dll`, and `System.Xaml.dll`. No product project
is built by these validation projects.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/CanonicalEqualityCalls/Genuine/Genuine.csproj \
  -c Release -m:1 -p:WpfReferenceDirectory=/absolute/path/to/official/ref/net10.0
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/CanonicalEqualityCalls/Candidate/Candidate.csproj \
  -c Release -m:1 -p:RpfProductDirectory=/absolute/path/to/products
dotnet validation/CanonicalEqualityCalls/Candidate/bin/Release/net10.0/CanonicalEqualityCalls.dll
```

To exercise the unchanged genuine-reference compiled binary, copy the
candidate output directory to a fresh staging directory, then replace only its
`CanonicalEqualityCalls.dll` with the genuine output. Keep the candidate's
dependency manifest so the forwarded RPF implementation assemblies can resolve.
Record the genuine binary's SHA256 before and after execution, and compare its
JSON output with the source-compiled RPF caller.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/CanonicalEqualityCalls/Metadata/Metadata.csproj \
  -c Release -m:1
dotnet validation/CanonicalEqualityCalls/Metadata/bin/Release/net11.0/CanonicalEqualityMetadata.dll \
  /absolute/path/to/official/ref/net10.0 /absolute/path/to/core/ref/net10.0 \
  /absolute/path/to/products
```

An optional official PresentationCore runtime attempt stopped at its module
initializer's missing `DirectWriteForwarder` prerequisite. No native dependency
was supplied. The successful runtime evidence is limited to RPF on Linux; public
WPF reference compilation and metadata inspection are separate evidence.

## Recorded result

All three builds pass with zero warnings or errors. The
[source-compiled result](records/candidate.json) and
[unchanged genuine-reference result](records/genuine-on-rpf.json) are
byte-identical: all 12 value assertions, both operator parameter-name guards
and both Rect readonly guards pass. The [metadata comparison](records/metadata.json)
matches all ten selected equality signatures and zero Rect readonly attributes.
The [input hashes](records/inputs.sha256) identify the tested product files,
caller source and the unchanged genuine binary before/after staging.
