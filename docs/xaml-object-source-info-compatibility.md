# XAML object source information

XamlObjectEventArgs preserves the WPF public constructor and properties, including
the private setters visible through reflection. Narrow analyzer suppressions retain
those setters rather than changing the property metadata. A null constructor
instance throws; ordinary public constructor calls retain default source values.

The object writer saves each StartObject node's source line and column before
construction is delayed by initialization members. AfterBeginInit receives those
saved coordinates and the writer base URI, falling back to SourceBamlUri. Other
lifecycle callbacks retain WPF's default source payload. This behavior follows
System.Xaml in dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

This is a loader prerequisite, not a complete presentation loader, BAML reader or
source-information debugger service. Focused validation and declaration checks
are recorded in `validation/xaml-source-info-2026-10-23/`.

The generic writer also classifies x:Base as a construction directive, matching
WPF's IsConstructionDirective table. It can therefore read the root URI before
creating the object or raising AfterBeginInit. Constructor-created objects are
covered by the callback tests; this section does not broaden lifecycle guarantees
to every converter-produced value or complete deferred/BAML loading.
