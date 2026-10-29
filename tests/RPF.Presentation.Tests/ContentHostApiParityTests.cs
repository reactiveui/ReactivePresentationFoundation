// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public WPF content-host interface contract.</summary>
public sealed class ContentHostApiParityTests
{
    /// <summary>The rectangle returned by the test host.</summary>
    private static readonly Rect _expectedBounds = new(1, 1, 1, 1);

    /// <summary>The interface has the WPF member signatures and nullable-oblivious metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterfaceHasWpfMembersAndMetadata()
    {
        const int expectedMethodCount = 4;
        var type = typeof(IContentHost);
        var hit = type.GetMethod(nameof(IContentHost.InputHitTest))!;
        var rectangles = type.GetMethod(nameof(IContentHost.GetRectangles))!;
        var sizeChanged = type.GetMethod(nameof(IContentHost.OnChildDesiredSizeChanged))!;
        var hosted = type.GetProperty(nameof(IContentHost.HostedElements))!;
        var nullable = new NullabilityInfoContext();

        await Assert.That(type.IsPublic && type.IsInterface && type.IsAbstract).IsTrue();
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetMethods().Length).IsEqualTo(expectedMethodCount);
        await Assert.That(hit.ReturnType).IsEqualTo(typeof(IInputElement));
        await Assert.That(hit.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(hit.GetParameters()[0].Name).IsEqualTo("point");
        await Assert.That(hit.GetParameters()[0].ParameterType).IsEqualTo(typeof(Point));
        await Assert.That(nullable.Create(hit.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(rectangles.ReturnType).IsEqualTo(typeof(ReadOnlyCollection<Rect>));
        await Assert.That(rectangles.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(rectangles.GetParameters()[0].Name).IsEqualTo("child");
        await Assert.That(rectangles.GetParameters()[0].ParameterType).IsEqualTo(typeof(ContentElement));
        await Assert.That(nullable.Create(rectangles.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(sizeChanged.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(sizeChanged.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(sizeChanged.GetParameters()[0].Name).IsEqualTo("child");
        await Assert.That(sizeChanged.GetParameters()[0].ParameterType).IsEqualTo(typeof(UIElement));
        await Assert.That(hosted.PropertyType).IsEqualTo(typeof(IEnumerator<IInputElement>));
        await Assert.That(hosted.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(hosted.SetMethod).IsNull();
        await Assert.That(hosted.GetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(nullable.Create(hosted).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Consumers can implement and invoke every member through the interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterfaceDispatchRetainsHostedObjects()
    {
        var element = new UIElement();
        var child = new ContentElement();
        var host = new TestHost(element);
        IContentHost contract = host;
        var point = new Point(1, 1);
        var rectangles = contract.GetRectangles(child);
        using var elements = contract.HostedElements;
        var hasElement = elements.MoveNext();
        var hosted = elements.Current;
        contract.OnChildDesiredSizeChanged(element);

        await Assert.That(contract.InputHitTest(point)).IsSameReferenceAs(element);
        await Assert.That(host.LastPoint).IsEqualTo(point);
        await Assert.That(host.LastChild).IsSameReferenceAs(child);
        await Assert.That(rectangles.Count).IsEqualTo(1);
        await Assert.That(rectangles[0]).IsEqualTo(_expectedBounds);
        await Assert.That(hasElement).IsTrue();
        await Assert.That(hosted).IsSameReferenceAs(element);
        await Assert.That(host.Resized).IsSameReferenceAs(element);
    }

    /// <summary>Implements the public contract for dispatch tests.</summary>
    /// <param name="element">The element returned by the host.</param>
    private sealed class TestHost(UIElement element) : IContentHost
    {
        /// <summary>Gets the last hit-test point.</summary>
        public Point LastPoint { get; private set; }

        /// <summary>Gets the last requested content child.</summary>
        public ContentElement? LastChild { get; private set; }

        /// <summary>Gets the last resized element.</summary>
        public UIElement? Resized { get; private set; }

        /// <inheritdoc/>
        public IEnumerator<IInputElement> HostedElements => ((IEnumerable<IInputElement>)new IInputElement[] { element }).GetEnumerator();

        /// <inheritdoc/>
        public IInputElement InputHitTest(Point point)
        {
            LastPoint = point;
            return element;
        }

        /// <inheritdoc/>
        public ReadOnlyCollection<Rect> GetRectangles(ContentElement child)
        {
            LastChild = child;
            return Array.AsReadOnly(new[] { _expectedBounds });
        }

        /// <inheritdoc/>
        public void OnChildDesiredSizeChanged(UIElement child) => Resized = child;
    }
}
