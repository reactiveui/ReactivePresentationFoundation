# XAML object source information

XamlObjectEventArgs preserves the WPF public constructor and properties, including
the private setters visible through reflection. Narrow analyzer suppressions retain
those setters rather than changing the property metadata. A null constructor
instance throws; ordinary public constructor calls retain default source values.

The object writer retains the latest non-deferred StartObject node's line and
column on the writer context. AfterBeginInit receives those coordinates and the
writer base URI, falling back to SourceBamlUri. The location is not restored when
a child closes: a parent constructed after a nested constructor argument receives
the latest child's start location, as in WPF. Clear also retains this context-wide
location. Derived hook calls use it regardless of the supplied instance. Other
lifecycle callbacks retain WPF's default source payload. This behavior follows
System.Xaml in dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

This is a loader prerequisite, not a complete presentation loader, BAML reader or
source-information debugger service. Focused validation and declaration checks
are recorded in a dated validation record, since removed from the tree and kept in Git history.

The generic writer also classifies x:Base as a construction directive, matching
WPF's IsConstructionDirective table. It can therefore read the root URI before
creating the object or raising AfterBeginInit. Constructor-created objects are
covered by the callback tests; this section does not broaden lifecycle guarantees
to every converter-produced value or complete deferred/BAML loading.
