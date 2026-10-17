public sealed class Contracts
{
    [Test] public void Unhandled() => ReceiverCalls.Ordinary(false);
    [Test] public void Handled() => ReceiverCalls.Ordinary(true);
    [Test] public void InheritedAndCallBase() => ReceiverCalls.Inherited();
    [Test] public void AttachedDeclaringType() => ReceiverCalls.Attached();
    [Test] public void NoHandler() => ReceiverCalls.NullHandler();
    [Test] public void UnavailableAttachedDeclaringType() => ReceiverCalls.MissingDeclaringType();
    [Test] public void ReceiverException() => ReceiverCalls.Exceptions();
    [Test] public void ReuseAndReentry() => ReceiverCalls.ReuseAndReentry();
    [Test] public void RootExtensions() => ReceiverCalls.Root();
    [Test] public void ProvideValueException() => ReceiverCalls.ProvideValueException();
    [Test] public void IndirectForwardReference() => ReceiverCalls.ForwardReference(false);
    [Test] public void DirectForwardReference() => ReceiverCalls.ForwardReference(true);
    [Test] public void RootSelfReference() => ReceiverCalls.RootSelfReference();
}
