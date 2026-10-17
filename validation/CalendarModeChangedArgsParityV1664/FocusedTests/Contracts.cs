public sealed class CalendarModeChangedContracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void DefinedPairs() => CalendarModeChangedReferenceCaller.DefinedPairs();
    [Test] public void UndefinedValues() => CalendarModeChangedReferenceCaller.UndefinedValues();
    [Test] public void InheritedState() => CalendarModeChangedReferenceCaller.InheritedState();
    [Test] public void OpenClass() => CalendarModeChangedReferenceCaller.OpenClass();
}
