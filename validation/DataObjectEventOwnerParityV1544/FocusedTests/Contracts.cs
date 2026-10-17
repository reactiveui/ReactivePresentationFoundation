public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Registration() => DataObjectEventOwnerReferenceCaller.Registration();
    [Test] public void AttachedHandlers() => DataObjectEventOwnerReferenceCaller.AttachedHandlers();
}
