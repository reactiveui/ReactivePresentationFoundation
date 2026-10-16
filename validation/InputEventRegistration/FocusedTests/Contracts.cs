using InputEventRegistration.Validation;

namespace InputEventRegistration.Focused;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void RegisteredOwnerIdentitiesAndDeduplicatedCatalogs() => Checks.IdentitiesAndCatalog();

    [Test]
    public void UnchangedGenuineCallerUsesOwnerFieldsAliasesAndTypedWrappers() => Checks.GenuineCaller();

    [Test]
    public void TypedClassAndWrapperHandlersUseSharedIdentifiers() => Checks.TypedClassAndWrapperDelivery();
}
