# Native live grouping transaction controls (live354)

These 48 C# TUnit cases turn the native live353 transaction observations into regression controls. They cover add and edit transactions, pending and unrelated changes, commit and cancel, dispatcher timing and all three placeholder positions. Each case compares projected items, root groups, count and currency at each stage.

Native WPF Release runs passed 48 of 48 cases on both net10.0-windows and net11.0-windows. The uncommitted RPF draft passed 37 of 48 on each runtime; the remaining failures concern grouped add commit currency and pending unrelated changes. The repository's strict Release build succeeded for both targets. These tests do not yet assert every callback notification from live353, and they do not establish full WPF parity.

Copy the project and test source outside repository build props, build with `dotnet build NativeTests.csproj -c Release`, and run each output with its matching Windows Desktop host and `--report-trx`. Native replay reports are in `C:/Temp/rpf-live354-native-final-net10.0-windows` and `C:/Temp/rpf-live354-native-final-net11.0-windows`; RPF reports are in `C:/Temp/rpf-live354-ListCollectionViewLiveGroupingTransactionTests-net10.0` and the corresponding net11 directory. MTP coverage inspection of the native test assembly yielded no native coverage data.
