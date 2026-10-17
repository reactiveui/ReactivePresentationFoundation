public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => NavigationEventArgsReferenceCaller.Shape();
    [Test] public void RawStorage() => NavigationEventArgsReferenceCaller.RawStorage();
    [Test] public void NullStorage() => NavigationEventArgsReferenceCaller.NullStorage();
    [Test] public void Delegates() => NavigationEventArgsReferenceCaller.Delegates();
}
