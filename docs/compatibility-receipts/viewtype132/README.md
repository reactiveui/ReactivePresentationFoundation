# Explicit collection-view type selection

`CollectionViewSource.CollectionViewType`, its dependency property, and the
protected virtual type-change hook match the WPF surface. Changes are permitted
during initialization; refresh deferral does not grant that permission. The hook
runs before discovery. Equal values do not invoke the hook. Source and View
dependency-property owner metadata now use WPF's FrameworkPropertyMetadata type
too. The registration-wide DefaultMetadata remains the base PropertyMetadata,
as in WPF; owner metadata is obtained with GetMetadata(typeof(CollectionViewSource)).

Requested types take precedence over factories. Custom construction uses WPF's
Activator overload and passes the IListSource backing list when present. Missing
constructors produce the canonical ArgumentException with the original
MissingMethodException; constructor failures retain reflection wrapping.
Cached concrete and proxy views must match the requested exact runtime type.
Backing-list aliases retain their shared record and registration behavior.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`CollectionViewSource.cs`, `MS/Internal/Data/ViewManager.cs`, and
`Resources/Strings.resx`; .NET WindowsDesktop 10.0.13 reference metadata.

The standalone Native AOT smoke source in this folder explicitly roots its
custom view's public constructors. It checks construction, backing-list input,
cached aliases and lazy currency. Arbitrary application-selected view types
need their constructors retained when trimming. The AOT build reports IL2104
warnings in WindowsBase and PresentationFramework; this is a functional smoke
check of the rooted path, not a warning-free or full-framework AOT claim.
Full WPF API/runtime parity remains incomplete.

To repeat the AOT check, copy AotSmoke.cs and AotSmoke.csproj.txt into an
external temporary folder, rename the latter to Smoke.csproj, then publish with
`dotnet publish Smoke.csproj -c Release -r linux-x64 -p:RpfOutput=/absolute/path/to/src/RPF.PresentationFramework/bin/Debug/net10.0`.
Run the generated native executable. The framework must be built first.

The selected reference comparison matches all 73 public/protected member and
property-attribute entries. Type-level BeforeFieldInit still differs because
RPF uses an explicit static initializer; that is tracked as separate work.
Provider-backed Source values also remain separate runtime work.

Linux x64 net10.0: strict framework/test builds passed with zero warnings and
errors; all 28 new focused TUnit cases passed. The regression cohort passed
1,755 core cases plus 19 isolated implicit-style cases (1,774 unique total,
zero failures/skips). Focused cases are included. Style process isolation
retains the documented throwing-fixture workaround from currency123. The
rooted Native AOT executable exited successfully; its publish warnings remain
visible in native-aot-publish.txt. No new analyzer suppressions were added.
