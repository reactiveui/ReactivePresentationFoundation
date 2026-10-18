# Dependency-property consumer metadata fixture

This fixture compiles against eight real candidate DLLs, not linked product source. Supply a coherent `CandidateDir` containing `CANDIDATE-SHA256SUMS`, six matching product DLL/PDB pairs and all dependencies/satellites. Build with the retained SDK and package configuration:

```sh
dotnet build FocusedTests/FocusedTests.csproj -c Release -r linux-x64 -p:CandidateDir="$ACTOR" --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false
```

Use .NET 10.0.13 for execution. Plain execution has thirteen cases: twelve behavioral cases and one physical-closure guard. For coverage, select `/*/*/(!ActorClosureTests)/*` and use `--coverage --coverage-output-format cobertura --coverage-settings "$PWD/coverage-settings.xml"`. The whole-initializer manifest includes every static initializer in the three changed types, the FrameworkContentElement Name partial initializer, and the FontSize validation lambda. Require at least 98% of both executable lines and branches.

Back up and hash every recursive runner DLL/PDB before instrumentation, restore and verify every original byte afterward, then run `/*/*/ActorClosureTests/*`. Final scoped evidence records 13/13 plain, 12/12 covered, 82/82 lines, 4/4 branches and 1/1 restored guard. These executions overlap; they are not additional unique tests.

The [consumer guide](../../docs/dependency-property-consumer-metadata.md) explains inheritance and default binding behavior. The [dated dossier](../../docs/validation/dependency-property-consumer-metadata-2026-10-18/README.md) retains source-bound raw evidence. ToolTip keeps RPF's Popup alias; this does not establish WPF property identity, native dismissal, complete binding/layout parity or Windows WPF runtime execution.
