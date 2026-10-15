# Canonical visual-parent hook validation

The [public hook guide](../../visual-parent-notifications.md) describes the canonical override and retained parameterless RPF extension. The change adds no field to Visual or FrameworkElement. Both overload paths share the existing synchronous notification frame, ownership revisions and cleanup.

## Local checks

The net10.0 candidate uses PresentationCore SHA-256 `e30ef79e022fae0a96221c6ffe572e47bdab13ff2cbe6e80397bcc454a9177ec` and PresentationFramework `33787be919c92275e3519eda433615aa32583af4df9d31374f5c524cac6c7553`. Builds use SDK 11.0.100-rc.2.26504.105; runtime checks use Linux x64/.NET 10.0.12.

| Check | Result |
| --- | --- |
| Strict core/framework/test builds | Zero warnings/errors |
| Framework tests | 1,343 passed, including 11 new hook cases; zero failures/skips |
| Unchanged SDK test actor | 321 passed; zero failures/skips |
| Unchanged compatibility and Skia actors | 10 and 159 passed; zero failures/skips |
| Unchanged Microsoft-reference caller | Three methods return 31; previous product returns 1 for each |
| Earlier unchanged callers | Nine pass, including older RPF binaries and both bounded weak-release observations |
| Same strict ordinary override source | Previous RPF CS0115; candidate compiles successfully |
| Public metadata | Canonical owner, accessibility, virtual slots, parameter type/name and effective oblivious annotation match reference 10.0.13; legacy slots remain |
| Unchanged sample/dashboard/native actors | All pass; all five images match their previous captures |

The focused cases cover canonical-only, legacy-only and both-hook subclasses, ordinary and joint ownership, replacement arguments, omitted/repeated base calls, nested reparenting, same-owner ABA, first-exception identity and frame retirement. Existing Decorator cases retain their delayed ordinary-base and lifetime checks.

The native check uses the real generated sample and Rust host: visible/loaded capture, exactly one close, final unload and completed dispatcher shutdown on one owner thread. The dashboard edit produces one owner-thread notification and 934 changed pixels. These are RPF execution checks; native Windows and macOS remain unverified. GitHub Actions credits are unavailable.

## Reproduce

Build the presentation and SDK test projects in Release using the repository's normal strict policy, then run their net10.0 executables. A focused framework invocation is:

```sh
dotnet tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll \
  --treenode-filter '/*/*/VisualParentHookTests/*' \
  --report-trx --results-directory /absolute/new-result-directory
```

The [reference caller](../../../validation/VisualParentHook/README.md) describes strict Microsoft WPF compilation and unchanged-binary replay. The [shared consumer guide](../../../validation/DecoratorContent/README.md) describes rendering and native lifetime checks. Allocation uses the same frozen [C# observer](../../../benchmarks/DecoratorContent.Measurements/README.md) as the preceding feature.

The same frozen allocation observer ran in 22 fresh processes against the preceding and updated runtimes. Only PresentationCore and PresentationFramework differ among their 13 runtime files. All counts are unchanged: FrameworkElement construction 1,744 bytes; Border and Decorator construction 1,752 each; warmed add/clear, replacement, context-write pairs and cached layout zero; invalidated layout 72 bytes per operation. Thread rejection and the allocation/GC positive controls pass. These workloads show no allocation regression; diagnostic elapsed ticks establish no CPU ranking or WPF performance parity.

A separate clean checkout of the preceding Decorator commit `cc1e33b` also builds strictly and passes 321 SDK and 1,332 framework tests on .NET 11 RC2, including the SDK helper's NET11 conditional branch. Temporary-path and native-library setup failures were corrected through environment settings, with no source change. This supplementary check covers that published commit; it is not execution evidence for this newer hook on .NET 11.

Selected observations, source/runtime inventories, strict build and test logs are in [records](records), with their [hash inventory](records.sha256). The unchanged images are the [preceding sample capture](../decorator-content/records/consumers/sample.png) and [dashboard capture](../decorator-content/records/consumers/dashboard.png); the new native receipts and raster comparison verify their identity. Microsoft reference binaries and implementation bodies are not included.
