public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => DataObjectEventArgsReferenceCaller.Construction();
    [Test] public void InvalidEvents() => DataObjectEventArgsReferenceCaller.InvalidEvents();
    [Test] public void Cancellation() => DataObjectEventArgsReferenceCaller.Cancellation();
    [Test] public void InheritedDispatch() => DataObjectEventArgsReferenceCaller.InheritedDispatch();
}
