# Timeline collections

TimelineCollection supplies WPF's generic and nongeneric list contracts, typed Clone and CloneCurrentValue operations, and the nested struct Enumerator. Children participate in Freezable ownership, change propagation and all four graph-copy modes. Frozen copies can share already frozen timelines; mutable copies retain independent children.

Enumeration is versioned. Replacing an entry, including replacement by the same reference, invalidates an existing enumerator. Current rejects positions before the first entry and after the last. Duplicate entries retain child-change notifications until the final reference is removed.

The public value/index parameter names and protected source names follow the pinned WindowsDesktop 10.0.13 declaration. Narrow analyzer suppressions preserve those names and the canonical enumerator metadata; ordinary implementation diagnostics are corrected. Implementation and focused Linux tests use C# and preserve SDK/settings-only migration.
