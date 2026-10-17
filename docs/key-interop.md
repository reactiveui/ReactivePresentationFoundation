# Key interop

`System.Windows.Input.KeyInterop` provides two static, managed conversions between Win32 virtual-key integers and `System.Windows.Input.Key`: `KeyFromVirtualKey(int)` and `VirtualKeyFromKey(Key)`. The WindowsBase facade forwards the type to `RPF.WindowsBase`.

Unrecognized virtual-key values return `Key.None`; keys without a virtual-key mapping return `0`. This includes `Key.None`, `LineFeed`, `System` and `DeadCharProcessed`. The table includes OEM, IME, ABNT, browser and media keys. Generic SHIFT, CONTROL and MENU virtual keys select the left key; converting back uses the left-specific virtual key. Aliases and these generic forms make the conversion non-bijective, so round trips need not preserve the original integer or enum spelling.

The conversion uses no native calls and does not inspect a keyboard, the active layout or the operating system. It converts numeric identifiers; it does not generate input or translate keys into text.

Complete declared public/protected metadata agrees semantically with Microsoft.WindowsDesktop.App.Ref 10.0.13, with the explicit `WindowsBase` → `RPF.WindowsBase` packaging alias. Raw metadata is not equal. All 52 leaf mutation controls were rejected. Pinned, licensed dotnet/wpf v10.0.0 sources are retained as unbuilt guidance.

One exhaustive focused TUnit test passed in an actual .NET 10.0.13 process, covering all 256 virtual-key bytes, every named key and alias, numeric keys from -256 through 512, and extreme values. Whole-file coverage reached 346/346 executable lines and 425/425 branches (100% each), passing both 98% gates. A genuine-reference-compiled caller also passed against the frozen product actor. Official reference assemblies supply declarations and compile the caller; genuine Windows WPF was not executed.

The [evidence dossier](validation/key-interop-2026-10-17/README.md) retains the fresh recovery receipts, scoped sources and six-module/1,043-document actor proof. Acceptance is limited to this managed conversion and its facade forwarder. The frozen actor also contains other cohorts; its identity proof does not establish their acceptance or acceptance of later repository changes.

The enclosing validation batch wrapper exited 1 for an unresolved reason; child success and coverage acceptance are supported by their raw receipts and independent gate rechecks, not an aggregate wrapper pass.

Strict PresentationFramework and WindowsBase facade builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors. These compilation checks cover the product dependency closure and do not redefine the frozen actor.
