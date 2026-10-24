# CollectionViewSource weak-event and Culture surface

`CollectionViewSource` implements `IWeakEventListener` and forwards explicit
interface calls to the protected virtual `ReceiveWeakEvent(Type, object,
EventArgs)` hook. The base hook returns false, matching WPF's retained stub,
including null inputs. Derived overrides control the result.

`Culture` uses the canonical `CultureInfoIetfLanguageTagConverter` attribute.
The extra RPF `DefaultValue` attribute is removed. Tests exercise actual IETF
language-tag conversion and verify interface dispatch as well as metadata.

Authority: .NET WindowsDesktop 10.0.13 reference metadata and dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`, `CollectionViewSource.cs`.
This bounded contract does not establish full WPF API/runtime parity.

Linux x64 net10.0 validation: strict framework/test builds passed with zero
warnings/errors. Six new focused cases passed. The regression cohort passed
1,727 core cases plus 19 isolated implicit-style cases (1,746 unique total,
zero failures/skips). Focused cases are included. The style process separation
follows the retained fixture-interference limitation documented in currency123.
No new analyzer suppressions were introduced. `CollectionViewType` remains the
next missing public API family on this class; other WPF families remain open.
