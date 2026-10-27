# Native live-sort density boundary (live371)

This C# WPF probe records ordered moves and final order for 16 cases around the live-sort density threshold, with tied and distinct keys and forward and reverse property notifications. Windows Desktop .NET 10.0.13 and .NET 11 RC2 trace bodies agree; independent replay also matched on .NET 10.0.13 and .NET 11 RC3, apart from the runtime header.

For 100 accepted items, 79 and 80 dirty occurrences use sparse behavior, while 81 use dense behavior; 80 of 99 also uses dense behavior. In these cases the dense event stream and final order do not depend on notification direction. These traces correct the earlier live350 case labels: 80 of 100 is below the threshold because the denominator is 101. Large-list RPF parity remains unfinished.

Copy Program.cs and Probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown.
