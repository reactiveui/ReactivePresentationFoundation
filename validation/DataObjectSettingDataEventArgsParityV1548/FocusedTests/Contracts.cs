public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Construction() => DataObjectSettingDataEventArgsReferenceCaller.Construction();
    [Test] public void TypedDispatch() => DataObjectSettingDataEventArgsReferenceCaller.Dispatch();
}
