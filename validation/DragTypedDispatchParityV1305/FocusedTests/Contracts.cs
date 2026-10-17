public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => DragTypedDispatchReferenceCaller.Construction();
    [Test] public void Dispatch() => DragTypedDispatchReferenceCaller.Dispatch();
    [Test] public void Failures() => DragTypedDispatchReferenceCaller.Failures();
    [Test] public void Routing() => DragTypedDispatchReferenceCaller.Routing();
}
