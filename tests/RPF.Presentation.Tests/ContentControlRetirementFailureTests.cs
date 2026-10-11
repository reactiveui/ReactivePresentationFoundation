// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks authoritative cleanup of implicit presenters across detachment callbacks.</summary>
[NotInParallel]
public sealed class ContentControlRetirementFailureTests
{
    /// <summary>The primary exception raised while the generated child is detached.</summary>
    private const string ChildFailure = "child-detachment-failure";

    /// <summary>The secondary exception raised while the implicit presenter is detached.</summary>
    private const string OwnerFailure = "owner-detachment-failure";

    /// <summary>A generated child failure cannot leave a ghost implicit presenter or replace the first cause.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingGeneratedChildStillRetiresPresenterAndPreservesFirstFailure()
    {
        var childFailure = new InvalidOperationException(ChildFailure);
        var ownerFailure = new InvalidOperationException(OwnerFailure);
        var owner = CreateOwner(_ => throw childFailure);
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        var child = (DetachElement)VisualTreeHelper.GetChild(presenter, 0);
        owner.VisualChange = () =>
        {
            if (VisualTreeHelper.GetChildrenCount(owner) != 0)
            {
                return;
            }

            throw ownerFailure;
        };
        var replacement = new ControlTemplate(typeof(RetirementHost)) { VisualTree = new(typeof(Border)) };

        var failure = await Assert.That(() => owner.Template = replacement).Throws<InvalidOperationException>();
        owner.VisualChange = null;
        await Assert.That(failure).IsSameReferenceAs(childFailure);
        await Assert.That(presenter.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(presenter)).IsNull();
        await Assert.That(child.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(child)).IsNull();
        _ = owner.ApplyTemplate();
        await Assert.That(VisualTreeHelper.GetChild(owner, 0)).IsTypeOf<Border>();
    }

    /// <summary>A newer reparenting operation keeps authority when retired-child callbacks move its presenter.</summary>
    /// <param name="sameOwner">Whether the callback readmits the presenter to its original owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetirementDoesNotDetachReadmittedPresenter(bool sameOwner)
    {
        ContentPresenter? presenter = null;
        var replacementOwner = new ContentControl { OverridesDefaultStyle = true };
        RetirementHost? owner = null;
        owner = CreateOwner(_ =>
        {
            owner!.ReleaseVisual(presenter!);
            if (sameOwner)
            {
                owner.ReadmitVisual(presenter!);
            }
            else
            {
                replacementOwner.Content = presenter!;
            }
        });
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        var child = (DetachElement)VisualTreeHelper.GetChild(presenter, 0);
        owner.Template = new(typeof(RetirementHost)) { VisualTree = new(typeof(Border)) };

        await Assert.That(VisualTreeHelper.GetParent(presenter)).IsSameReferenceAs(sameOwner ? owner : replacementOwner);
        await Assert.That(presenter.TemplatedParent).IsNull();
        await Assert.That(child.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(child)).IsNull();
    }

    /// <summary>Creates a canonical default presenter whose generated child has a detachment callout.</summary>
    /// <param name="detach">The application callback raised after the child is physically detached.</param>
    /// <returns>The unmeasured content host.</returns>
    private static RetirementHost CreateOwner(Action<DetachElement> detach)
    {
        var factory = new FrameworkElementFactory(typeof(DetachElement));
        factory.SetValue(DetachElement.DetachActionProperty, detach);
        return new() { Content = new(), ContentTemplate = new() { VisualTree = factory } };
    }

    /// <summary>Exposes application-authored visual reparenting and owner notifications.</summary>
    public sealed class RetirementHost : ContentControl
    {
        /// <summary>Initializes a new instance of the <see cref="RetirementHost"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public RetirementHost() => OverridesDefaultStyle = true;

        /// <summary>Gets or sets an optional application callback for visual membership changes.</summary>
        public Action? VisualChange { get; set; }

        /// <summary>Removes one retained visual through the protected framework operation.</summary>
        /// <param name="visual">The visual to detach.</param>
        public void ReleaseVisual(Visual visual) => RemoveChildVisual(visual);

        /// <summary>Readmits one visual as a newer application-authored ownership transition.</summary>
        /// <param name="visual">The detached visual to attach.</param>
        public void ReadmitVisual(Visual visual) => AddChildVisual(visual);

        /// <inheritdoc/>
        protected override void OnVisualChildrenChanged()
        {
            base.OnVisualChildrenChanged();
            VisualChange?.Invoke();
        }
    }

    /// <summary>Raises a callout only when an attached generated child is detached.</summary>
    public sealed class DetachElement : Border
    {
        /// <summary>Identifies the detachment application callback.</summary>
        public static readonly DependencyProperty DetachActionProperty = DependencyProperty.Register(
            "DetachAction",
            typeof(Action<DetachElement>),
            typeof(DetachElement),
            new((object?)null));

        /// <summary>Tracks whether the previous physical state had a parent.</summary>
        private bool _attached;

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            var wasAttached = _attached;
            _attached = VisualParent is not null;
            base.OnVisualParentChanged();
            if (!wasAttached || _attached)
            {
                return;
            }

            ((Action<DetachElement>?)GetValue(DetachActionProperty))?.Invoke(this);
        }
    }
}
