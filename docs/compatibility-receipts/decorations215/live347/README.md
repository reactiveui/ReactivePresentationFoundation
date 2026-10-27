# Native live-group callback states (live347)

This C# native WPF console fixture extends live346 with callback-time states during live regrouping. It covers a move into a new group and into an existing group, each with the changed item or another item current. It observes root Groups, old/new group Items and ItemCount, view collection/property/currency events, Count, current position/item, indexing, enumeration and group contents. The probe catches and records exceptions when an intermediate indexed read is invalid.

Both WindowsDesktop net10/net11 executions produced identical snapshot traces. At group insertion, native creates the destination group, raises its ItemCount change, inserts the item into that group's Items, then emits the view Add and Count notifications. During the ItemCount callback, Count can lead indexed access, which throws ArgumentOutOfRangeException. Removing the old membership raises ItemCount twice, then group Items Reset, removes the now-empty source group and emits view Remove followed by Count. The view's transient sequence contains both old and new appearances. During removal callbacks, indexing can already show the new count while enumeration still contains the old appearance. Moving another current item shifts its position during these steps without CurrentChanging, CurrentChanged or CurrentPosition property notifications in the tested scenarios.

To check that the act of inspecting callback state did not alter event order, `PROBE_PASSIVE=1` logs only event labels and arguments. The passive output equals the snapshot output with its state suffixes removed. Both builds and executions were independently replayed by the parent with zero build warnings/errors; no window is shown. These observations establish the tested scenarios, not all nested/multi-membership/currency behavior.

UTF-8 LF-normalized SHA256 on both runtimes:

- Snapshot: `2F4181302E64C646C6159AF483D339F5C225BA56B85284D93210D9E3D75DA06B`.
- Passive: `2F7803DC6CF1D61470F756AA99BCCAE1CA335071E9A70A24DCC5833C8F3E9A9A`.

Copy Program.cs and Probe.csproj outside the repository's build props. With DOTNET_ROOT and PATH set to C:/Temp/rpf-dotnet-11-rc3, build with `dotnet build Probe.csproj -c Release`. Run net10 using C:/Program Files/dotnet/dotnet.exe and net11 using the temporary host. Set PROBE_PASSIVE=1 only for the passive run. Clear it before snapshot runs. The full traces are retained alongside this README.

The RPF live engine and its drafted TUnit tests are still uncommitted and unvalidated. Existing full-projection rebuilding and reference-based group synchronization cannot reproduce these intermediate appearances or mode isolation. Complete occurrence-aware group planning, guarded incremental publication, dispatcher lifetime, and native comparisons before claiming the live capability. Full WPF and native AOT parity remain incomplete.
