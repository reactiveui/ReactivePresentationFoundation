# Native CollectionViewSource live capabilities (live370)

This C# WPF probe records the view and live-shaping capability/state for an ArrayList source, before and after requesting all three modes and replacing the list. Windows Desktop .NET 10 and .NET 11 produce identical results. Each list uses ListCollectionView, exposes all three capabilities, initially reports false, and reports true after requests are applied, including after replacement.

Copy Program.cs and Probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. The results cover this specific source and do not establish complete view parity.
