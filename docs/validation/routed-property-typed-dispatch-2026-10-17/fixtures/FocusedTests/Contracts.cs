public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => RoutedPropertyTypedDispatchReferenceCaller.Construction();
    [Test] public void IntegerDispatch() => RoutedPropertyTypedDispatchReferenceCaller.Dispatch();
    [Test] public void ReferenceDispatch() => RoutedPropertyTypedDispatchReferenceCaller.ReferenceDispatch();
    [Test] public void RealRoutedDispatch() => RoutedPropertyTypedDispatchReferenceCaller.RoutedDispatch();
}
