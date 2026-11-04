# Genuine WPF inheritance boundary oracle

Runs 47 TUnit cases against Microsoft.WindowsDesktop.App 10.0.13 on Windows.
The project has no RPF references. Build and test artifacts stay in this directory's
ignored `artifacts` folder.

```powershell
dotnet run --project validation/InheritanceBehaviorOracle/InheritanceBehaviorOracle.csproj -- --report-trx --results-directory C:\Projects\GitHub\ReactiveUI\RPF\validation\InheritanceBehaviorOracle\artifacts\results
```

Verified 2026-11-04: 47 cases passed (33 boundary and 14 coercion/animation cases).

- PageContent itself inherits owner DataContext. FixedPage does not inherit across
  its PageContent parent, even when PageContent has a local DataContext.
- An inheritable attached property with OverridesInheritanceBehavior crosses this boundary.
- Values set inside a FixedPage continue inheriting to that page's descendants.
- Resource lookup starting on PageContent includes its own and owner resources.
  Lookup starting on FixedPage excludes PageContent and higher tree resources,
  falling back to application resources. FixedPage's own resources remain usable.
- Detachment and reattachment preserve these rules.
- For an attached boundary, coercion operates on the retained inherited base value;
  beginning an animation invalidates that base value before the first tick. For a
  standalone uninitialized boundary, framework-element and framework-content-element
  children differ in their observed value and value source after these operations.
  Animation checks cover only the disconnected, pre-tick state, where no animated
  effective value is exposed; they do not establish behavior after an animation tick.
  RPF does not yet expose the element animation methods needed to run the animation
  comparisons against its implementation.
- DocumentReference inherits owner DataContext and resources. Its returned document
  is attached to the reference's owner and inherits directly from that owner.
- A disconnected document tree's dynamic resource expression caches its previously
  resolved application value after an application dictionary update, even after a
  dispatcher idle turn. Fresh lookup returns the new value; resetting the expression
  also resolves the new value. This oracle does not establish behavior for trees
  registered with an Application window.

These observations are a genuine WPF oracle only; this project does not test RPF.
Only TUnit assertions are used. The Mtpunittestmcp server currently exposes coverage
analysis operations, with no test execution operation; the executable TUnit runner
provides execution and its TRX report.
