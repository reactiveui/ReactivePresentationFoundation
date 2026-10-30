// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Provides a qualified base owner with distinct factory visibilities.</summary>
public class XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner
{
    /// <summary>Identifies an unexpected public factory invocation.</summary>
    private const string UnexpectedPublicFactory = "The public candidate must not execute.";

    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner"/> class.</summary>
    /// <param name="state">The state received by the factory.</param>
    protected XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state) => State = state;

    /// <summary>Gets the state received by the factory.</summary>
    public XamlConstructionReentrancyParityTestsFactoryDerivedAccessState State { get; }

    /// <summary>Provides an inapplicable public candidate and preserves the protected overload.</summary>
    /// <returns>This method must not execute.</returns>
    public static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamily()
    {
        _ = (Func<XamlConstructionReentrancyParityTestsFactoryDerivedAccessState, XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner>)CreateFamily;
        throw new InvalidOperationException(UnexpectedPublicFactory);
    }

    /// <summary>Provides an inapplicable public candidate and preserves the private protected overload.</summary>
    /// <returns>This method must not execute.</returns>
    public static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamilyAndAssembly()
    {
        _ = (Func<XamlConstructionReentrancyParityTestsFactoryDerivedAccessState, XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner>)CreateFamilyAndAssembly;
        return CreateFamily();
    }

    /// <summary>Provides an inapplicable public candidate and preserves the protected internal overload.</summary>
    /// <returns>This method must not execute.</returns>
    public static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamilyOrAssembly()
    {
        _ = (Func<XamlConstructionReentrancyParityTestsFactoryDerivedAccessState, XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner>)CreateFamilyOrAssembly;
        return CreateFamilyAndAssembly();
    }

    /// <summary>Provides an inapplicable public candidate and preserves the private overload.</summary>
    /// <returns>This method must not execute.</returns>
    public static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreatePrivate()
    {
        _ = (Func<XamlConstructionReentrancyParityTestsFactoryDerivedAccessState, XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner>)CreatePrivate;
        return CreateFamilyOrAssembly();
    }

    /// <summary>Constructs through protected internal visibility.</summary>
    /// <param name="state">The per-call state.</param>
    /// <returns>The constructed root.</returns>
    protected internal static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamilyOrAssembly(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state) =>
        CreateFamily(state);

    /// <summary>Constructs through protected visibility.</summary>
    /// <param name="state">The per-call state.</param>
    /// <returns>The constructed root.</returns>
    protected static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamily(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state) =>
        CreateFamilyAndAssembly(state);

    /// <summary>Constructs through private protected visibility.</summary>
    /// <param name="state">The per-call state.</param>
    /// <returns>The constructed root.</returns>
    private protected static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFamilyAndAssembly(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state) =>
        CreatePrivate(state);

    /// <summary>Constructs through private visibility.</summary>
    /// <param name="state">The per-call state.</param>
    /// <returns>The constructed root.</returns>
    private static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreatePrivate(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state) => CreateFromState(state);

    /// <summary>Records factory entry.</summary>
    /// <param name="state">The per-call state.</param>
    /// <returns>The constructed root.</returns>
    private static XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner CreateFromState(XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state)
    {
        state.Calls++;
        return new(state);
    }
}
