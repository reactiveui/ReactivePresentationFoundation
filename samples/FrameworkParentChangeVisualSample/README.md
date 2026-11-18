# Native parent-change lifetime sample

The sample passed on Linux with an actual PlatformWpfWindow on an X11 display provided by Xvfb. Its strict .NET 10 build had zero warnings/errors; the real window capture showed 12 readable retained rows, and ordinary Close completed dispatcher unload and host retirement. See the [validation record and captures](../../docs/validation/framework-parent-change-lifetime/README.md) for source/module identities, original observations and the Linux-only scope.

This bounded .NET 10 C# sample uses the existing PlatformWpfBootstrap factory and retains its actual PlatformWpfWindow. One window loads two ordinary branches and their Button descendants. The first branch is detached by a genuine collection removal whose DataContextChanged callback throws. The second callback reenters another genuine parent collection and throws the same original exception from the nested notification. It then removes/readds to that latest parent before pumping, testing pending-unload cancellation against the current parent. A final ordinary detach checks eventual subtree unload.

The sample records immutable state/counter snapshots and actual callback observations before Close or fallback application cleanup. Callback records include the visual parent and owner thread, and Unloaded callbacks record both branch and descendant state. Expected values are independent of the implementation: each branch starts loaded; both removals retain the original exception and committed latest ownership; detach emits one branch/descendant unload after pumping; reentry emits no transient unload/load during cancellation and one unload at its final detach. Readable retained rows display actual versus expected counts. A behavior mismatch still produces native rows and report.json, with status `differs` and exit code 1; matching observations use status `passed` and exit code 0. Infrastructure failures do not produce a success report.

Build against an explicitly selected runtime source checkout. The [initialization sample](../../validation/FrameworkInitializationVisualSample/README.md) documents native SDK/library prerequisites and the native resolver. Example after native assets are available:

```sh
dotnet restore /absolute/path/to/FrameworkParentChangeVisualSample.csproj -p:RpfSourceRoot=/absolute/path/to/isolated-runtime-source
dotnet build /absolute/path/to/FrameworkParentChangeVisualSample.csproj -c Release --no-restore -p:RpfSourceRoot=/absolute/path/to/isolated-runtime-source -p:TargetFrameworks=net10.0
```

Keep the deployed SkiaSharp/HarfBuzz runtime assets and copy the real platform `rpf_window` native library beside RPF.Platform.dll, as for the existing initialization sample. Run on an available actual desktop display:

```sh
dotnet /absolute/path/to/output/FrameworkParentChangeVisualSample.dll /absolute/path/to/fresh-receipt-directory
```

After the new final observation frame is presented, ready.json gives the actual window title and a unique AckName. Capture and inspect the actual desktop window, then create the empty file named by AckName in the receipt directory. Readiness and acknowledgment each have a 30-second deadline. For a run without a requested screenshot, append `--no-capture`; ready.json and report.json then contain no acknowledgment name. The sample does not inspect the screenshot and always records `ScreenshotVerificationClaimed=false`.

The final report is published only after genuine Close, dispatcher source unload and application cleanup complete. It includes actual loaded first-party module full identities, MVIDs and SHA-256, deployed native-file SHA-256, and stable exact source SHA-256. Its explicit source scope is the twelve runtime C# files listed in Program.ReadSources and all top-level authored files in this sample. Generated and deployed binary hashes are recorded separately. These hashes do not themselves prove source/binary correspondence; retain the complete isolated source/build-input closure, exact build log and output bundle alongside the receipts. No private lifecycle fields or application-publication state are changed.

The recorded run reused the existing rpf_window and rpf_native libraries unchanged. Thirty deployed native files include cross-architecture assets and are distinct from the eight loaded managed modules. PresentedFrames counts presentation calls; it is not an FPS measurement. The sample does not establish Windows/macOS execution, complete FrameworkElement compatibility or Microsoft WPF callback-error parity.
