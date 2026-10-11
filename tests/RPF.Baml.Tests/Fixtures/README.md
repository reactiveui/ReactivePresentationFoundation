# Microsoft SDK fixture provenance

These test resources were compiled with Microsoft's WPF SDK for net10.0-windows on 2026-10-11. Tests load the checked-in binary and resource bytes unchanged, without rewriting their assembly references or recompiling them against RPF.

The original project, XAML and code-behind are retained as `.txt` files. To regenerate on Windows, copy them into an isolated directory, remove the `.txt` suffixes and run `dotnet build GenuineWpfFixture.csproj -c Release`. Extract the BAML stream from the resulting `.g.resources` using ResourceReader. The separate TextControl.xaml fixture exercises a literal text record.

The runtime test constructs the original DLL's UserControl inside the compatibility host, including its original generated InitializeComponent, named field connection and compiled resource URI.
