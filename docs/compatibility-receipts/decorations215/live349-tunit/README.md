# Native TUnit live-shaping controls (live349)

These ten C# TUnit cases are an isolated snapshot of the current RPF live-shaping draft tests. They extend live346 with same-value equal-key notifications and a move across another key into an equal-key block. Both additional expectations were also observed in native trace fixtures live348 and live349.

The isolated Release build completed with zero warnings or errors. Native WPF runs passed 10 of 10 tests on each of net10.0-windows and net11.0-windows, with no failures or skips. The same RPF draft passed 8 of 10 on each runtime; live grouping and the equal-key crossing case failed. MTP coverage inspection reported no coverage data for the native run; no coverage claim is made.

Copy the project and test source outside repository build props, build with `dotnet build NativeTests.csproj -c Release`, and run each output with its matching Windows Desktop host and `--report-trx`. The parent replay reports are in `C:/Temp/rpf-live349-native-net10.0-windows` and `C:/Temp/rpf-live349-native-net11.0-windows`. Full WPF and native AOT parity remain unverified.
