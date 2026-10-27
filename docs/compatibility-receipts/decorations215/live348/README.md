# Native same-value live notifications (live348)

This C# native WPF probe covers notifications for an unchanged key on the first and second of two equal items and on a third item. Each scenario raises `PropertyChanged` with the key name, null, or an empty name. It observes view order and collection events before and after the dispatcher runs; the grouping cases also observe group membership and group-item events, and the filtering cases count predicate calls.

For these scenarios, native live sorting preserves the order of equal items without collection events. Live grouping leaves membership unchanged without view or group-item collection events. Live filtering re-evaluates the notified item once after the dispatcher runs, including an excluded item, without a collection event. These results do not establish behavior for every comparer, property path, or reentrant callback.

The 27 output lines matched on net10.0-windows and net11.0-windows; independent runs reproduced the traces. The SHA-256 of either UTF-8, LF-normalized trace including its final newline is `F056680982ECE16796943A1231D22A8DB0CD40F1787DB739BD2DB8FA06028827`.

Copy `Program.cs` and `Probe.csproj` outside repository build props and build with a Windows Desktop SDK. Run the net10 assembly with the installed .NET 10 host and the net11 assembly with the matching .NET 11 host. No window is shown. The RPF live-shaping implementation remains in progress; this fixture is evidence for these native scenarios, not a claim of RPF or full WPF parity.
