// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Dynamic;
using LinqExpression = System.Linq.Expressions.Expression;

namespace RPF.Presentation.Tests;

/// <summary>Checks dynamic indexers supplied by a custom metaobject.</summary>
public sealed class BindingDynamicMetaObjectTests
{
    /// <summary>Rebinds a shared call site when its instance restriction no longer matches.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SharedIndexerCallSiteHonorsInstanceRestrictions()
    {
        var first = new RestrictedSource("first");
        var second = new RestrictedSource("second");
        var firstTarget = new TextBlock();
        var secondTarget = new TextBlock();
        using var firstBinding = (BindingExpression)BindingOperations.SetBinding(firstTarget, TextBlock.TextProperty, new Binding("[key]") { Source = first });
        using var secondBinding = BindingOperations.SetBinding(secondTarget, TextBlock.TextProperty, new Binding("[key]") { Source = second });

        firstBinding.UpdateTarget();

        await Assert.That(firstTarget.Text).IsEqualTo("first");
        await Assert.That(secondTarget.Text).IsEqualTo("second");
        await Assert.That(firstBinding.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(secondBinding.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Implements the DLR protocol directly instead of deriving from DynamicObject.</summary>
    /// <param name="value">The result embedded in the instance-specific rule.</param>
    private sealed class RestrictedSource(string value) : IDynamicMetaObjectProvider
    {
        /// <inheritdoc/>
        public DynamicMetaObject GetMetaObject(LinqExpression parameter) => new RestrictedMetaObject(parameter, this, value);
    }

    /// <summary>Creates a rule that is valid only for the original source instance.</summary>
    /// <param name="expression">The source expression.</param>
    /// <param name="source">The source instance.</param>
    /// <param name="value">The result for this instance.</param>
    private sealed class RestrictedMetaObject(LinqExpression expression, RestrictedSource source, string value)
        : DynamicMetaObject(expression, BindingRestrictions.Empty, source)
    {
        /// <inheritdoc/>
        public override DynamicMetaObject BindGetIndex(GetIndexBinder binder, DynamicMetaObject[] indexes) =>
            new(LinqExpression.Constant(value, typeof(object)), BindingRestrictions.GetInstanceRestriction(Expression, Value));
    }
}
