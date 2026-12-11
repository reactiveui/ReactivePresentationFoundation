# GTK sidebar ordering policy experiment

This test-only model is independent of production RPF. It investigates placing
application-owned Computer rows together, after other Computer rows, using the
application registration sequence rather than the label or URI. Ownership must
come from row identity registered by the host; matching a builtin URI or label
does not make a native row application-owned.

The model assumes an injected native comparator. GTK provides no public getter
for its original comparator, so this injection point is hypothetical: this
prototype cannot be connected to stock GTK as implemented. A production
implementation would need a separately reviewed integration approach.
It does not replace locale
collation with ordinal or managed culture comparison. Native rows in the same
section are passed to that callback unchanged. Thus bookmark index ordering,
drop feedback, placeholder placement, and native locale comparison remain the
host comparator's responsibility. The synthetic native callback in the tests
is an oracle for delegation, not an implementation of GTK collation.

Observed semantics were independently derived from GTK 3.24.52:

- [Sidebar implementation](https://raw.githubusercontent.com/GNOME/gtk/3.24.52/gtk/gtkplacessidebar.c),
  `list_box_sort_func`: connect-to-server is terminal; other rows follow section
  order; XDG pairs within Computer and Mounts use locale collation; bookmarks
  and feedback use their indices; a bookmark placeholder precedes a bookmark
  with the same index.
- [Private section definitions](https://raw.githubusercontent.com/GNOME/gtk/3.24.52/gtk/gtkplacessidebarprivate.h):
  Computer, Mounts, Cloud, Bookmarks, OtherLocations follow Invalid.
- [Public header](https://raw.githubusercontent.com/GNOME/gtk/3.24.52/gtk/gtkplacessidebar.h):
  shortcut insertion is public, but the row sorting implementation is private.

No upstream implementation text is incorporated. The wrapper uses comparisons
rather than index subtraction to avoid overflow. Applications must allocate
unique, immutable sequence indices and classify only genuine application rows.

The native GTK comparator returns ties for many mixed native pairs. Its
arbitrary synthetic inputs do not necessarily form a strict weak ordering;
this experiment does not assert otherwise. Transitivity and antisymmetry are
tested with a lawful native callback and include extreme sequence values.
Multiple distinct terminal rows, malformed ownership, dynamic native row
reclassification, native callback lifetime, asynchronous GTK row discovery,
GTK rendering, and dispatcher/thread affinity remain outside this model.

Windows net10.0 verification: `dotnet build` completed with zero warnings and
errors; all five TUnit tests passed. The generated Cobertura report contains no
usable coverage data. Linux, macOS, Native AOT, production integration, and WPF
parity have not been verified by this experiment.

```powershell
dotnet build validation/GtkSidebarOrdering/GtkSidebarOrdering.csproj
dotnet run --project validation/GtkSidebarOrdering/GtkSidebarOrdering.csproj --no-build -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```
