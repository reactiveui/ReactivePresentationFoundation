public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => DpiChangedEventArgsReferenceCaller.Shape();
    [Test] public void Payload() => DpiChangedEventArgsReferenceCaller.Payload();
    [Test] public void NullBaseState() => DpiChangedEventArgsReferenceCaller.NullBaseState();
    [Test] public void TypedDelegate() => DpiChangedEventArgsReferenceCaller.TypedDelegate();
}
