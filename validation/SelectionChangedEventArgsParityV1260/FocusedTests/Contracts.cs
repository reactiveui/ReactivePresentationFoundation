public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void ConstructionAndSnapshots() => SelectionChangedEventArgsReferenceCaller.Construction();
    [Test] public void NullValidationOrder() => SelectionChangedEventArgsReferenceCaller.Validation();
    [Test] public void CanonicalDelegateDispatch() => SelectionChangedEventArgsReferenceCaller.Dispatch();
}
