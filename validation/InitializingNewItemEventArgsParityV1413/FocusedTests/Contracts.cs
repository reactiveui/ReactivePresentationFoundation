public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => InitializingNewItemEventArgsReferenceCaller.Construction();
    [Test] public void NullItem() => InitializingNewItemEventArgsReferenceCaller.NullItem();
    [Test] public void ReferenceIdentity() => InitializingNewItemEventArgsReferenceCaller.ReferenceIdentity();
    [Test] public void ValueIdentity() => InitializingNewItemEventArgsReferenceCaller.ValueIdentity();
    [Test] public void Inheritance() => InitializingNewItemEventArgsReferenceCaller.Inheritance();
}
