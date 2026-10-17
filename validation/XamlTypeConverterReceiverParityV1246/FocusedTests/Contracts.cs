public sealed class Contracts
{
    [Test] public void Unhandled() => ReceiverCalls.Ordinary(false);
    [Test] public void Handled() => ReceiverCalls.Ordinary(true);
    [Test] public void InheritedAndCallBase() => ReceiverCalls.Inherited();
    [Test] public void AttachedUnhandled() => ReceiverCalls.Attached(false);
    [Test] public void AttachedHandled() => ReceiverCalls.Attached(true);
    [Test] public void UnavailableAttachedDeclaringType() => ReceiverCalls.MissingDeclaringType();
    [Test] public void InputEligibility() => ReceiverCalls.Eligibility();
    [Test] public void CanConvertFromPolicy() => ReceiverCalls.ConversionPolicy(false);
    [Test] public void IgnoreCanConvertPolicy() => ReceiverCalls.ConversionPolicy(true);
    [Test] public void ReceiverException() => ReceiverCalls.Exceptions(false);
    [Test] public void ConversionException() => ReceiverCalls.Exceptions(true);
    [Test] public void MetadataFallbacks() => ReceiverCalls.MetadataFallbacks();
    [Test] public void UnknownMemberRejected() => ReceiverCalls.UnknownMember();
    [Test] public void RootInitialization() => ReceiverCalls.Initialization(false);
    [Test] public void NestedInitialization() => ReceiverCalls.Initialization(true);
    [Test] public void ReuseAndReentry() => ReceiverCalls.ReuseAndReentry();
    [Test] public void DirectiveAndDictionaryBoundary() => ReceiverCalls.DirectiveBoundary();
}
