public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => DataObjectCopyingEventArgsReferenceCaller.Construction();
    [Test] public void TypedDispatch() => DataObjectCopyingEventArgsReferenceCaller.Dispatch();
}
