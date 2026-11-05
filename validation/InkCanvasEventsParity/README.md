# Ink canvas event contract validation

The focused TUnit project compares the RPF stroke-erasing and stroke-collection
replacement event arguments and delegates with the observations in
`../InkCanvasEventOracle`. It checks public shape, null validation and ordering,
object identity, cancellation, delegate invocation, and nullable metadata.

From the repository root:

```powershell
dotnet run --project validation/InkCanvasEventsParity/FocusedTests/FocusedTests.csproj
```

The five tests passed on Windows and Fedora Linux. The macOS target
cross-compiled; runtime tests were not run on a macOS host. Native AOT execution
was not verified. Event dispatch through `InkCanvas` remains separate work.
