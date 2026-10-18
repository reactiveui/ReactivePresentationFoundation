# Project runtime identity reproduction

This source-only packet retains the 28-case actual-task fixture and a small project-reference reproduction for the renamed-output SDK defect. Root's recorded runs passed all 28 cases, with 84/84 executable lines and 52/52 branches in the complete new task file. The [validation record](../../docs/validation/project-runtime-identity-2026-10-18/README.md) retains execution evidence separately. Publication does not constitute a new test run.

The fixture reads the actual task DLL and physical WindowsBase/PresentationCore output metadata. It compiles no replacement product implementation. Its logging engine is the only fake service. JSON inputs are explicitly synthetic dependency graphs; one deliberately versionless toy PE is a negative validation input and never represents actual WPF or RPF extraction evidence. SourceTests copies the exact executed fixture test files; only the project link paths were adapted for publication. SDK/runtime 11 matches the actual MSBuild host assemblies. The earlier .NET 10 fixture compiler failure is retained in the dated evidence.

Build the repository task and product references first. In a private copy of this packet, set TASK_DLL and CANDIDATE_DIR to their absolute physical paths, then run:

```bash
dotnet build FocusedTests/FocusedTests.csproj -c Release -p:TaskAssemblyPath="$TASK_DLL" -p:CandidateDir="$CANDIDATE_DIR"
dotnet FocusedTests/bin/Release/net11.0/RPF.ProjectRuntimeIdentity.Tests.dll --progress off --no-ansi
```

For coverage, back up all fixture DLL/PDB files first, use the retained coverage settings and whole-file manifest, then restore every original byte. Root measured coverage through an independent source-bound gate; a total assembly percentage does not describe this file's coverage.

The probe deliberately outputs a toy attribute assembly named WindowsBase, publicly signed with the repository's Microsoft WPF public key and assembly version 10.0.0.0. Its custom MarkerAttribute is exclusively a reproduction aid, not a WPF API. The baseline is expected to fail a typed attribute load with FileNotFoundException. Enabling the repository hook should preserve its existing graph and repair the runtime version entry. Run these from the packet's probe directory in a private copy:

```bash
dotnet build Consumer/Consumer.csproj -c Release
dotnet Consumer/bin/Release/net10.0/Consumer.dll
dotnet build Consumer/Consumer.csproj -c Release -p:RepairRuntimeIdentity=true
dotnet Consumer/bin/Release/net10.0/Consumer.dll
```

Compare the original and repaired dependency files; only the existing project runtime version fields should differ. Root also verified unchanged hash/timestamp on an incremental build, normal publish, and forced regenerated publish. Those observations are bounded to the recorded Linux SDK environment. Source/license terms follow the repository [MIT license](../../LICENSE). SOURCE-SHA256SUMS inventories every other retained file; it is not an execution seal.
