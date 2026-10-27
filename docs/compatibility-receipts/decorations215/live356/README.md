# Native grouped live sorting (live356)

This C# WPF probe records eight grouped live-sort scenarios: same-leaf movement, cross-leaf order changes, repeated references, multiple memberships, disabled grouping and filtering, multiple sort keys, and currency. Windows Desktop net10 and net11 produced identical traces, independently replayed. The UTF-8 LF-normalized SHA-256, including the final newline, is `6965F04007E8C9D7111BCABBDD579DEAB238E19F314F509A2A4E5E3F32E339EE`.

In these scenarios a leaf move raises its group Items Move before the view Move; a backbone move across groups can produce no view event. Repeated and multiple memberships can produce several moves. The numeric current position and current item remain unchanged through the observed moves, even when they no longer correspond to one another. Disabled live grouping and filtering retain their prior memberships.

Copy `Program.cs` and `Probe.csproj` outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. The RPF grouped-sort implementation is in progress; this evidence does not establish full parity.
