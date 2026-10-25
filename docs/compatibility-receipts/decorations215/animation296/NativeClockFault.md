# Native custom clock fault calibration

Runtime: Windows WPF .NET 10.0.13. The file-based probe pins `RuntimeFrameworkVersion=10.0.13`, disables roll forward, and references native WPF with `UseWPF=true`. `PublishAot=false` is required for the WPF dependency. No RPF assemblies are referenced.

Source: `NativeClockFault.cs.txt`. Output: `native-clock-fault-output.txt`. Digests: `native-clock-fault-sha256.txt`.

The public custom `AnimationClock` subclass and its protected `GetCurrentTimeCore` override compile. However, native WPF does not invoke that override during clock creation, Begin, aligned seek, effective reads, CoerceValue, or InvalidateProperty in this probe. The custom callback count remains zero even while the override is armed to throw. The aligned seek therefore returns normally and delivers one time notification. This probe cannot reproduce RPF's custom pre-notification current-time callback failure through that public override. RPF invocation of this extension hook remains a separate compatibility boundary; this receipt does not certify it.

The directly observed cache behavior is conclusive: after the metadata coercer performs an aligned seek from progress .001 to .5, the effective value remains .1. A subsequent CoerceValue makes zero timeline calls and retains .1 despite the clock's accepted progress .5. InvalidateProperty makes one timeline call and changes the effective value to 50. Both animation base reads remain the raw default 20 because metadata coercion is identity.

Consequently, `AnimationPublicationAuthorityTests.ClockAcceptancePrecedesThrowingTimeCallback` must use InvalidateProperty for its final explicit animation refresh. Making a later CoerceValue discard the animation cache would contradict this native observation. The RPF-specific throwing extension control can continue to exercise its own source authority, with its native limitation stated separately.

Run from a scratch directory outside repository build imports:

`dotnet run --file NativeClockFault.cs`

The retained output was obtained with the same built source using:

`dotnet run --no-build --file NativeClockFault.cs`
