# Reverted Calendar presentation prototype

On 2026-11-11, a prototype added a portable Calendar template through `DefaultControlStyle.Register`. It composed real day buttons and month/year/decade navigation, enforced blackout/display bounds for pointer selection, and retained application/local-template precedence. The prototype and its tests were **reverted** because it changed an observable initial dependency-property value. No Calendar/DatePicker presentation implementation or inventory removal remains from this experiment. The OperationsDashboard planner retains its existing working ListBox.

## Observed contract difference

The WPF probe used genuine `PresentationFramework, Version=11.0.0.0`, in a new Application before showing any Window.

| Observation | Genuine WPF 11 | Reverted RPF prototype |
| --- | --- | --- |
| `Control.TemplateProperty.GetMetadata(typeof(Calendar)).DefaultValue` | null | null |
| Initial `calendar.Template` | null | nonnull |
| `DependencyPropertyHelper.GetValueSource(calendar, Control.TemplateProperty).BaseValueSource` | Default | DefaultStyle |
| `calendar.ReadLocalValue(Control.TemplateProperty)` | UnsetValue | UnsetValue |

The RPF observations were asserted by a focused TUnit test. `FrameworkElement.GetValueCore` eagerly calls `RefreshResources`; `CollectStyleSetterValues` immediately collects registered default-style setters. A globally registered Calendar template therefore resolves earlier than WPF's theme lifecycle. Deferring it correctly needs a deliberate per-instance theme-lifecycle change, rather than changing Template metadata or assigning a local template.

To reproduce the WPF observation, use an STA console entry point in a `Microsoft.NET.Sdk` project with `TargetFramework=net11.0-windows`, `UseWPF=true` and `OutputType=Exe`:

```csharp
[STAThread]
static void Main()
{
    var application = new System.Windows.Application();
    var calendar = new System.Windows.Controls.Calendar();
    var property = System.Windows.Controls.Control.TemplateProperty;
    Console.WriteLine(property.GetMetadata(calendar.GetType()).DefaultValue is null);
    Console.WriteLine(calendar.Template is null);
    Console.WriteLine(System.Windows.DependencyPropertyHelper.GetValueSource(calendar, property).BaseValueSource);
    Console.WriteLine(calendar.ReadLocalValue(property) == System.Windows.DependencyProperty.UnsetValue);
}
```

Expected WPF output: `True`, `True`, `Default`, `True`. The local probe remains at `C:/Temp/rpf-calendar-wpf11/Probe.csproj` in the session environment.

## Deferred theme lifecycle follow-up

The per-instance activation infrastructure and shared native/RPF lifecycle fixture now live in `validation/DeferredControlTheme`. Registered template setters remain absent until initialization or explicit theme refresh, without changing template metadata or creating a local assignment. Existing brush defaults remain eager. The fixture uses an isolated RPF test registration; production Calendar and DatePicker default templates remain absent.

## Prototype verification and limits

- Windows prototype framework analyzer build: zero warnings/errors. Focused TUnit tests: seven passed; coverage inspected with Mtpunittestmcp. This did not establish full parity. Local artifacts: `C:/Temp/rpf-calendar-3bc/tests.log` and `results/`.
- Fedora verification did not complete. Its isolated run remained inside MinVer 8.0.0 on the mounted Windows checkout for more than three minutes and was stopped. No Fedora success is claimed.
- ComputerRun launched the normal packaged dashboard. Switching its planner to Calendar showed a blank region because its package closure lacked the prototype source template. That sample edit was reverted; this was not source-backed graphical verification. The observed window was closed gracefully.
- Unimplemented areas included DatePicker presentation/popup wiring, CalendarItem/day-title templating, complete range-selection gestures, focus navigation and automation navigation/header children. No Native AOT or platform parity claim was made.
