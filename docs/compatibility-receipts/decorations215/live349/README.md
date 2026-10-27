# Native live sorting into equal keys (live349)

This C# WPF fixture observes a changed item crossing an intermediate key into a block of three equal keys, for ascending and descending sorts, one or two references to the changed object, and key, null and empty property notifications. It records the view and move events before and after the dispatcher runs. Both Windows Desktop net10 and net11 produced identical 24-line traces, independently replayed. Their UTF-8 LF-normalized SHA-256, including the final newline, is `E422DD0305275850BB82AE55C29DC0036493512570C57EB20695D34A37D5CDE9`.

In these cases the changed item is placed within the equal-key block, and duplicate references each produce a move. Placement depends on the original side of the block. These observations do not establish behavior for larger trees, multiple independently dirty items, custom comparers, or reentrant callbacks.

Copy `Program.cs` and `Probe.csproj` outside repository build props and build with a Windows Desktop SDK. Run each framework's assembly with its matching host. No window is shown. The RPF live-shaping draft currently fails the corresponding equal-key regression; no parity claim follows from the native trace.
