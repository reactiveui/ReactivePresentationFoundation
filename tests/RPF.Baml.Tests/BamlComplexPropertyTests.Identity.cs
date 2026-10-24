// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Baml.Tests;

/// <summary>Exercises complex property records from an actual Microsoft WPF Page compilation.</summary>
public sealed partial class BamlComplexPropertyTests
{
    /// <summary>Retains the genuine TemplateBinding dependency property when a CLR wrapper is hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenuineTemplateBindingUsesExactDependencyPropertyDespiteHiddenClrWrapper()
    {
        var page = LoadFixture();
        var template = ((ContentControl)page.Children[1]).Template!;
        var owner = new ShadowContentControl { Template = template };
        var initial = new object();
        owner.SetValue(ContentControl.ContentProperty, initial);

        await Assert.That(owner.ApplyTemplate()).IsTrue();
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        await Assert.That(ReferenceEquals(presenter.GetValue(ContentPresenter.ContentProperty), initial)).IsTrue();
        await Assert.That(owner.ContentGetterCalls).IsEqualTo(0);
        await Assert.That(BindingOperations.GetBinding(presenter, ContentPresenter.ContentProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpression(presenter, ContentPresenter.ContentProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpressionBase(presenter, ContentPresenter.ContentProperty)).IsNull();
        await Assert.That(BindingOperations.IsDataBound(presenter, ContentPresenter.ContentProperty)).IsFalse();
        await Assert.That(presenter.ReadLocalValue(ContentPresenter.ContentProperty)).IsEqualTo(DependencyProperty.UnsetValue);

        var replacement = new object();
        owner.SetValue(ContentControl.ContentProperty, replacement);

        await Assert.That(ReferenceEquals(presenter.GetValue(ContentPresenter.ContentProperty), replacement)).IsTrue();
        await Assert.That(owner.ContentGetterCalls).IsEqualTo(0);
        await Assert.That(presenter.ReadLocalValue(ContentPresenter.ContentProperty)).IsEqualTo(DependencyProperty.UnsetValue);
    }

    /// <summary>Exposes a same-named CLR property which must never supply the genuine TemplateBinding.</summary>
    private sealed class ShadowContentControl : ContentControl
    {
        /// <summary>Gets unrelated content to distinguish CLR lookup from dependency property lookup.</summary>
        public new object Content
        {
            get
            {
                ContentGetterCalls++;
                return "unrelated shadow content";
            }
        }

        /// <summary>Gets the number of reads of the unrelated CLR wrapper.</summary>
        internal int ContentGetterCalls { get; private set; }
    }
}
