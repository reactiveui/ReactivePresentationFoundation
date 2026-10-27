# Native reentrant grouped live sorting (live357)

This C# WPF probe records property changes from a leaf Move callback without a transaction, during AddNew, and during EditItem. Native Windows Desktop .NET 10 and .NET 11 produce identical traces, independently replayed on each runtime.

In the tested cases WPF raises the group Move and its corresponding view Move before the dispatcher pump throws InvalidOperationException for a modified collection. The following pump succeeds but retains the observed unsorted order and the previous membership for a silently changed group. AddNew and EditItem remain active and can be committed. These observations are limited to the supplied scenarios.

Copy Program.cs and Probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. RPF implementation and validation remain in progress.
