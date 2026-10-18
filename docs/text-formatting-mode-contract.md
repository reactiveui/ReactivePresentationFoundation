# TextFormattingMode enum contract

`System.Windows.Media.TextFormattingMode` is declared directly in canonical `WindowsBase` (`10.0.0.0`, public key token `31bf3856ad364e35`):

```csharp
public enum TextFormattingMode
{
    Ideal = 0,
    Display = 1,
}
```

The underlying storage is `System.Int32`. The declaration preserves the historical `TypeForwardedFrom` attribute naming PresentationCore and its full public key. It is not a type forwarder: current ownership is WindowsBase.

The [fixture](../validation/TextFormattingModeContractParityV1997/README.md) and [dated dossier](validation/text-formatting-mode-2026-10-18/README.md) establish this bounded runtime API contract. Exact raw metadata matches the official Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 WindowsBase PE, including the historical attribute. Independent PE checks confirm the owner, literals and zero executable production method bodies; production line/branch coverage is N/A.

The shipped Microsoft.WindowsDesktop.App.Ref 10.0.13 artifact omits that attribute. Its raw comparison remains a retained failure, and the candidate compiler-generated reference artifact also retains the attribute. Runtime metadata agreement does not establish universal reference-artifact parity or resolve a future packaging policy for that discrepancy.

An unchanged caller compiled against four pinned official SDK reference assemblies passed runtime enum-name checks and six signed Int32 round-trips through the candidate. Its literal comparisons are compiled SDK constants; the raw and PE checks establish candidate literal metadata. Fifteen physical-closure negatives and an isolated expected CS0117 unknown-member compiler failure passed. The imported official Windows runtime PE was inspected statically; the caller ran on Linux against the candidate. No Windows execution, text measuring, rendering, formatting engine or integration behavior is claimed.

The current facade has ten direct declarations. The private V1991 ownership checkpoint retains its historical nine declarations; a future ownership migration must explicitly add this declaration and revalidate that migration. This section does not silently revise the frozen checkpoint.
