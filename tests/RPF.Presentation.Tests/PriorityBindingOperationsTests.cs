// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks canonical priority lookup metadata and binding creation guards.</summary>
public sealed class PriorityBindingOperationsTests
{
    /// <summary>Checks lookup returns retain WPF's oblivious reference metadata.</summary>
    /// <param name="methodName">The canonical lookup method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(BindingOperations.GetPriorityBinding))]
    [Arguments(nameof(BindingOperations.GetPriorityBindingExpression))]
    public async Task LookupReturnMetadataIsOblivious(string methodName)
    {
        var method = typeof(BindingOperations).GetMethod(methodName)!;
        var metadata = new NullabilityInfoContext().Create(method.ReturnParameter);
        await Assert.That(metadata.ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks target null guards precede property guards in canonical lookups.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LookupRejectsTargetBeforeProperty()
    {
        await Assert.That(Capture(static () => BindingOperations.GetPriorityBinding(null!, null!))).IsEqualTo("target");
        await Assert.That(Capture(static () => BindingOperations.GetPriorityBindingExpression(null!, null!))).IsEqualTo("target");
        await Assert.That(Capture(static () => BindingOperations.GetPriorityBinding(new(), null!))).IsEqualTo("dp");
    }

    /// <summary>Checks rejected read-only targets still freeze a binding after expression creation begins.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectedReadOnlyTargetStillSealsDefinition()
    {
        var key = DependencyProperty.RegisterAttachedReadOnly("ReadOnly", typeof(object), typeof(PriorityBindingOperationsTests), new(null));
        var definition = new PriorityBinding();
        var target = new FrameworkElement();
        await Assert.That(() => BindingOperations.SetBinding(target, key.DependencyProperty, definition)).Throws<ArgumentException>();
        await Assert.That(() => definition.FallbackValue = "changed").Throws<InvalidOperationException>();
        await Assert.That(() => definition.Bindings.Add(new Binding())).Throws<InvalidOperationException>();
    }

    /// <summary>Reads the public null-argument diagnostic from a lookup.</summary>
    /// <param name="lookup">The invalid lookup to invoke.</param>
    /// <returns>The rejected argument name, or null when no null guard runs.</returns>
    private static string? Capture(Action lookup)
    {
        try
        {
            lookup();
            return null;
        }
        catch (ArgumentNullException exception)
        {
            return exception.ParamName;
        }
    }
}
