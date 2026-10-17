public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => DpiScaleReferenceCaller.Shape();
    [Test] public void Defaults() => DpiScaleReferenceCaller.Defaults();
    [Test] public void RawValues() => DpiScaleReferenceCaller.RawValues();
    [Test] public void Copies() => DpiScaleReferenceCaller.Copies();
    [Test] public void Cultures() => DpiScaleReferenceCaller.Cultures();
    [Test] public void Equality() => DpiScaleReferenceCaller.Equality();
}
