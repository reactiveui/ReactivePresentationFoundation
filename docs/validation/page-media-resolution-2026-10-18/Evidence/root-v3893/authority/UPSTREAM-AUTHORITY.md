# Authority pins

The source authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied locally as WPF 10.0.13. The persistent source archive and its relevant member hashes are recorded in `INPUTS.sha256`. The upstream MIT license is byte-identical to the live ReachFramework retained license.

The reference metadata input is Microsoft.WindowsDesktop.App.Ref 10.0.13 `ReachFramework.dll`, 49,960 bytes, SHA-256 `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482`. The generated reference source retained by the prior inventory is pinned separately, and `ReachFramework.ref.excerpt.txt` reproduces only the two proposed declarations.

The runtime metadata input is the locally retained Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 `ReachFramework.dll`, 1,578,832 bytes, SHA-256 `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921`. Its embedded product string is `10.0.13-servicing.26504.104+4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. The pinned prior runtime inventory reports both proposed types as public sealed classes, direct `System.Object` subclasses, with `BeforeFieldInit` and no type custom attributes. The separately pinned reference inventory reports the same type-level metadata. This audit does not execute a fresh member-level metadata extractor; exact REF/runtime/candidate member comparison remains a root gate.
