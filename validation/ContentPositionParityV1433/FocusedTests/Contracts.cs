public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Singleton() => ContentPositionReferenceCaller.Singleton();
    [Test] public void SentinelShape() => ContentPositionReferenceCaller.SentinelShape();
    [Test] public void Inheritance() => ContentPositionReferenceCaller.Inheritance();
    [Test] public void ObjectSemantics() => ContentPositionReferenceCaller.ObjectSemantics();
    [Test] public void ConcurrentReads() => ContentPositionReferenceCaller.ConcurrentReads();
}
