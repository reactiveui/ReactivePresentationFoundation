# Native TUnit live-shaping controls (live349)

These eleven C# TUnit cases are an isolated snapshot of the current RPF live-shaping draft tests. They extend live346 with same-value equal-key notifications, a move across another key into an equal-key block, and the order of new groups from a multi-membership item. The sort expectations were also observed in native trace fixtures live348 and live349.

The isolated Release build completed with zero warnings or errors. Native WPF runs passed 11 of 11 tests on each of net10.0-windows and net11.0-windows, with no failures or skips. Before the latest draft edits, RPF passed 8 of the prior 10 cases on each runtime; live grouping and the equal-key crossing case failed. The new draft still needs a combined build and test run. MTP coverage inspection reported no coverage data for the native run; no coverage claim is made.

Copy the project and test source outside repository build props, build with `dotnet build NativeTests.csproj -c Release`, and run each output with its matching Windows Desktop host and `--report-trx`. The parent replay reports are in `C:/Temp/rpf-live351-native-all-net10.0-windows` and `C:/Temp/rpf-live351-native-all-net11.0-windows`. Full WPF and native AOT parity remain unverified.
