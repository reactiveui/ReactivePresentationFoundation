public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => PagesChangedEventArgsReferenceCaller.Construction();
    [Test] public void IntegerBoundaries() => PagesChangedEventArgsReferenceCaller.IntegerBoundaries();
    [Test] public void IndependentState() => PagesChangedEventArgsReferenceCaller.IndependentState();
    [Test] public void Inheritance() => PagesChangedEventArgsReferenceCaller.Inheritance();
    [Test] public void DelegateIdentity() => PagesChangedEventArgsReferenceCaller.DelegateIdentity();
    [Test] public void DelegateMulticast() => PagesChangedEventArgsReferenceCaller.DelegateMulticast();
}
