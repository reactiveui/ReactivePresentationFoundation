public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => NavigationFailedReferenceCaller.Shape();
    [Test] public void Payload() => NavigationFailedReferenceCaller.Payload();
    [Test] public void NullPayload() => NavigationFailedReferenceCaller.NullPayload();
    [Test] public void Handled() => NavigationFailedReferenceCaller.Handled();
    [Test] public void Delegates() => NavigationFailedReferenceCaller.Delegates();
}
