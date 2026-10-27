# Native TUnit live-shaping controls (live349)

These nineteen C# TUnit cases are an isolated snapshot of the RPF live-shaping draft tests. They extend live346 with same-value and crossing equal-key sorts, multi-membership group order, grouped filtering of duplicate references, and four callback-state and currency scenarios. The native trace fixtures live347 through live350 supply additional context.

The isolated Release build completed with zero warnings or errors. Native WPF passed 19 of 19 tests on each of net10.0-windows and net11.0-windows, with no failures or skips. The uncommitted RPF draft also passed these 19 cases on each runtime before subsequent transaction edits. MTP coverage inspection found no native coverage data; no native coverage claim is made. Grouped transactions and sorting, larger live-sort trees and reentrant behavior remain incomplete or unverified.

Copy the project and both test sources outside repository build props, build with `dotnet build NativeTests.csproj -c Release`, and run each output with its matching Windows Desktop host and `--report-trx`. The parent replay reports are in `C:/Temp/rpf-live353-native-final-net10.0-windows` and `C:/Temp/rpf-live353-native-final-net11.0-windows`. Full WPF and native AOT parity remain unverified.
