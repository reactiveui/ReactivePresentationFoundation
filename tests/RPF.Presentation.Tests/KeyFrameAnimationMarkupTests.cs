// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies markup guards around overridable key frame animation methods.</summary>
public sealed class KeyFrameAnimationMarkupTests
{
    /// <summary>Exposes derived handler observations and protected core entry points.</summary>
    private interface IMarkupProbe : IAddChild
    {
        /// <summary>Gets the source animation.</summary>
        Freezable Animation { get; }

        /// <summary>Gets a value indicating whether the child override executed.</summary>
        bool ChildCalled { get; }

        /// <summary>Gets a value indicating whether the text override executed.</summary>
        bool TextCalled { get; }

        /// <summary>Invokes the base child implementation.</summary>
        /// <param name="child">The child to validate.</param>
        void AddBaseChild(object child);

        /// <summary>Invokes the base text implementation.</summary>
        /// <param name="childText">The text to validate.</param>
        void AddBaseText(string childText);
    }

    /// <summary>Null children and text never reach derived markup handlers.</summary>
    /// <param name="kind">The animation value family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Double")]
    [Arguments("Point")]
    [Arguments("Color")]
    [Arguments("Object")]
    [Arguments("String")]
    [Arguments("Boolean")]
    [Arguments("Char")]
    [Arguments("Vector")]
    public async Task InterfaceRejectsNullBeforeVirtualDispatch(string kind)
    {
        var probe = CreateProbe(kind);
        var childError = Capture(() => probe.AddChild(null!));
        var textError = Capture(() => probe.AddText(null!));
        await Assert.That(childError is ArgumentNullException).IsTrue();
        await Assert.That(textError is ArgumentNullException).IsTrue();
        await Assert.That(probe.ChildCalled).IsFalse();
        await Assert.That(probe.TextCalled).IsFalse();
    }

    /// <summary>Frozen and foreign thread writes fail before derived handlers execute.</summary>
    /// <param name="kind">The animation value family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Double")]
    [Arguments("Point")]
    [Arguments("Color")]
    [Arguments("Object")]
    [Arguments("String")]
    [Arguments("Boolean")]
    [Arguments("Char")]
    [Arguments("Vector")]
    public async Task InterfaceGuardsMutationBeforeVirtualDispatch(string kind)
    {
        var mutable = CreateProbe(kind);
        Exception? foreignThreadError = null;
        var thread = new Thread(() => foreignThreadError = Capture(() => mutable.AddChild(new())));
        thread.Start();
        thread.Join();
        var frozen = CreateProbe(kind);
        frozen.Animation.Freeze();
        var frozenError = Capture(() => frozen.AddChild(new()));
        var frozenNullError = Capture(() => frozen.AddChild(null!));
        await Assert.That(foreignThreadError is InvalidOperationException).IsTrue();
        await Assert.That(frozenError is InvalidOperationException).IsTrue();
        await Assert.That(frozenNullError is InvalidOperationException).IsTrue();
        await Assert.That(mutable.ChildCalled).IsFalse();
        await Assert.That(frozen.ChildCalled).IsFalse();
    }

    /// <summary>A successful derived handler still raises the interface change notification.</summary>
    /// <param name="kind">The animation value family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Double")]
    [Arguments("Point")]
    [Arguments("Color")]
    [Arguments("Object")]
    [Arguments("String")]
    [Arguments("Boolean")]
    [Arguments("Char")]
    [Arguments("Vector")]
    public async Task InterfaceNotifiesAfterVirtualDispatch(string kind)
    {
        var probe = CreateProbe(kind);
        var changed = false;
        probe.Animation.Changed += (_, _) => changed = true;
        probe.AddChild(new());
        probe.AddText(" \t\r\n");
        await Assert.That(probe.ChildCalled).IsTrue();
        await Assert.That(probe.TextCalled).IsTrue();
        await Assert.That(changed).IsTrue();
    }

    /// <summary>Protected core methods retain their distinct null and text rejection behavior.</summary>
    /// <param name="kind">The animation value family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Double")]
    [Arguments("Point")]
    [Arguments("Color")]
    [Arguments("Object")]
    [Arguments("String")]
    [Arguments("Boolean")]
    [Arguments("Char")]
    [Arguments("Vector")]
    public async Task ProtectedCoreRejectsInvalidChildrenAndAllText(string kind)
    {
        var probe = CreateProbe(kind);
        var childError = Capture(() => probe.AddBaseChild(null!));
        var nullTextError = Capture(() => probe.AddBaseText(null!));
        var whitespaceError = Capture(() => probe.AddBaseText(" \t\r\n"));
        var emptyTextError = Capture(() => probe.AddBaseText(string.Empty));
        var textError = Capture(() => probe.AddBaseText("text"));
        await Assert.That(childError?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(nullTextError is InvalidOperationException).IsTrue();
        await Assert.That(whitespaceError is InvalidOperationException).IsTrue();
        await Assert.That(emptyTextError is InvalidOperationException).IsTrue();
        await Assert.That(textError is InvalidOperationException).IsTrue();
    }

    /// <summary>Captures a synchronous failure before asynchronous assertions can change threads.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The thrown exception, or null when the operation succeeds.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Creates an override probe for a supported animation family.</summary>
    /// <param name="kind">The animation value family.</param>
    /// <returns>The mutable probe.</returns>
    private static IMarkupProbe CreateProbe(string kind) => kind switch
    {
        "Double" => new DoubleMarkupProbe(),
        "Point" => new PointMarkupProbe(),
        "Color" => new ColorMarkupProbe(),
        "Object" => new ObjectMarkupProbe(),
        "String" => new StringMarkupProbe(),
        "Boolean" => new BooleanMarkupProbe(),
        "Char" => new CharMarkupProbe(),
        "Vector" => new VectorMarkupProbe(),
        _ => throw new ArgumentException("Unknown animation family.", nameof(kind)),
    };

    /// <summary>Observes markup dispatch for double animations without mutating their collections.</summary>
    private sealed class DoubleMarkupProbe : DoubleAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for point animations without mutating their collections.</summary>
    private sealed class PointMarkupProbe : PointAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for color animations without mutating their collections.</summary>
    private sealed class ColorMarkupProbe : ColorAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for object animations without mutating their collections.</summary>
    private sealed class ObjectMarkupProbe : ObjectAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for string animations without mutating their collections.</summary>
    private sealed class StringMarkupProbe : StringAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for boolean animations without mutating their collections.</summary>
    private sealed class BooleanMarkupProbe : BooleanAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for char animations without mutating their collections.</summary>
    private sealed class CharMarkupProbe : CharAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }

    /// <summary>Observes markup dispatch for vector animations without mutating their collections.</summary>
    private sealed class VectorMarkupProbe : VectorAnimationUsingKeyFrames, IMarkupProbe
    {
        /// <inheritdoc/>
        public Freezable Animation => this;

        /// <inheritdoc/>
        public bool ChildCalled { get; private set; }

        /// <inheritdoc/>
        public bool TextCalled { get; private set; }

        /// <inheritdoc/>
        public void AddBaseChild(object child) => base.AddChild(child);

        /// <inheritdoc/>
        public void AddBaseText(string childText) => base.AddText(childText);

        /// <inheritdoc/>
        protected override void AddChild(object child) => ChildCalled = true;

        /// <inheritdoc/>
        protected override void AddText(string childText) => TextCalled = true;
    }
}
