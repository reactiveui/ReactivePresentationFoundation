# Calendar template ownership

Both projects compile the same `CalendarTemplateOwnershipTests.cs` from the presentation tests. `WpfOracle.csproj` uses genuine WPF 11 and `Rpf.csproj` uses the source RPF implementation. The native project runs on an STA thread.

The tests cover named-part attachment, repeated application, replacement, missing and incorrectly typed parts, clearing a template, and the absence of implicit CalendarItemStyle assignment in custom templates. They observe the internal Owner property through reflection so the lifecycle can be compared directly; they do not establish calendar presentation or Native AOT parity.

Run from the repository root:

```powershell
dotnet test --project validation/CalendarTemplateOwnership/WpfOracle.csproj
dotnet test --project validation/CalendarTemplateOwnership/Rpf.csproj
```
