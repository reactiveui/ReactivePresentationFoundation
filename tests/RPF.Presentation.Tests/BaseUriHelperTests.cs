// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public base URI contract and WPF-compatible tree lookup order.</summary>
public sealed class BaseUriHelperTests
{
    /// <summary>The application pack base URI used when no element supplies a base.</summary>
    private const string ApplicationBaseUri = "pack://application:,,,/";

    /// <summary>The absolute element base URI.</summary>
    private const string AbsoluteBaseUri = "pack://application:,,,/views/page.xaml";

    /// <summary>The parent base URI for precedence checks.</summary>
    private const string ParentBaseUri = "pack://application:,,,/parent/";

    /// <summary>The local relative element base URI.</summary>
    private const string RelativeBaseUri = "images/";

    /// <summary>The base URI supplied by a local URI context.</summary>
    private const string ContextBaseUri = "pack://application:,,,/context/";

    /// <summary>The expected count for a single public member.</summary>
    private const int SingleMemberCount = 1;

    /// <summary>The expected count when no public constructors are declared.</summary>
    private const int NoMemberCount = 0;

    /// <summary>Initializes the packaging URI parser before constructing test pack URIs.</summary>
    static BaseUriHelperTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Verifies the exact public surface and non-inheriting attached-property metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractAndPropertyMetadataMatchWpf()
    {
        var helperType = typeof(BaseUriHelper);
        var publicMethods = helperType.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var publicFields = helperType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var publicConstructors = helperType.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var method = publicMethods[0];
        var parameter = method.GetParameters()[0];
        var propertyField = publicFields[0];
        var property = BaseUriHelper.BaseUriProperty;
        var metadata = property.DefaultMetadata;
        var nullability = new NullabilityInfoContext();

        await Assert.That(helperType.IsAbstract && helperType.IsSealed).IsTrue();
        await Assert.That(publicMethods.Length).IsEqualTo(SingleMemberCount);
        await Assert.That(method.Name).IsEqualTo(nameof(BaseUriHelper.GetBaseUri));
        await Assert.That(method.ReturnType).IsEqualTo(typeof(Uri));
        await Assert.That(publicFields.Length).IsEqualTo(SingleMemberCount);
        await Assert.That(propertyField.Name).IsEqualTo(nameof(BaseUriHelper.BaseUriProperty));
        await Assert.That(propertyField.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(propertyField.IsInitOnly).IsTrue();
        await Assert.That(publicConstructors.Length).IsEqualTo(NoMemberCount);
        await Assert.That(parameter.Name).IsEqualTo("element");
        await Assert.That(parameter.ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property.Name).IsEqualTo("BaseUri");
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(property.OwnerType).IsEqualTo(helperType);
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(metadata is FrameworkPropertyMetadata).IsFalse();
    }

    /// <summary>Verifies missing values use the application pack base and null elements are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingBaseUriUsesApplicationBaseAndNullIsRejected()
    {
        var result = BaseUriHelper.GetBaseUri(new());

        await Assert.That(result).IsEqualTo(new(ApplicationBaseUri, UriKind.Absolute));
        await Assert.That(static () => BaseUriHelper.GetBaseUri(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies absolute attached values are retained and relative values use the application base.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedValuesAreRetainedOrResolvedAgainstApplicationBase()
    {
        var absolute = new DependencyObject();
        absolute.SetValue(BaseUriHelper.BaseUriProperty, new Uri(AbsoluteBaseUri, UriKind.Absolute));
        var relative = new DependencyObject();
        relative.SetValue(BaseUriHelper.BaseUriProperty, new Uri(RelativeBaseUri, UriKind.Relative));

        await Assert.That(BaseUriHelper.GetBaseUri(absolute)).IsEqualTo(new(AbsoluteBaseUri, UriKind.Absolute));
        Uri applicationUri = new(ApplicationBaseUri, UriKind.Absolute);
        Uri relativeUri = new(RelativeBaseUri, UriKind.Relative);
        await Assert.That(BaseUriHelper.GetBaseUri(relative)).IsEqualTo(new(applicationUri, relativeUri));
    }

    /// <summary>Verifies an attached value on a node wins over that same node's URI context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedValuePrecedesUriContextOnSameNode()
    {
        var element = new UriContextObject
        {
            BaseUri = new(ContextBaseUri, UriKind.Absolute),
        };
        element.SetValue(BaseUriHelper.BaseUriProperty, new Uri(AbsoluteBaseUri, UriKind.Absolute));

        await Assert.That(BaseUriHelper.GetBaseUri(element)).IsEqualTo(new(AbsoluteBaseUri, UriKind.Absolute));
    }

    /// <summary>Verifies a URI context is considered before the element's parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UriContextPrecedesAncestorAttachedValue()
    {
        var parent = new StackPanel();
        parent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(ParentBaseUri, UriKind.Absolute));
        var child = new UriContextElement();
        ((IUriContext)child).BaseUri = new(ContextBaseUri, UriKind.Absolute);
        _ = parent.Children.Add(child);

        await Assert.That(BaseUriHelper.GetBaseUri(child)).IsEqualTo(new(ContextBaseUri, UriKind.Absolute));
    }

    /// <summary>Verifies UI visual parents win when present and logical parents remain the fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UiParentPrefersVisualParentAndFallsBackToLogicalParent()
    {
        var visualParent = new ParentOwner();
        var logicalParent = new ParentOwner();
        var child = new Border();
        visualParent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(AbsoluteBaseUri, UriKind.Absolute));
        logicalParent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(ParentBaseUri, UriKind.Absolute));
        visualParent.AddVisual(child);
        logicalParent.AddLogical(child);

        await Assert.That(BaseUriHelper.GetBaseUri(child)).IsEqualTo(new(AbsoluteBaseUri, UriKind.Absolute));

        var fallbackParent = new ParentOwner();
        var logicalChild = new Border();
        fallbackParent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(ParentBaseUri, UriKind.Absolute));
        fallbackParent.AddLogical(logicalChild);

        await Assert.That(BaseUriHelper.GetBaseUri(logicalChild)).IsEqualTo(new(ParentBaseUri, UriKind.Absolute));
    }

    /// <summary>Verifies content-operation parents participate while a framework logical parent alone does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentParentsSupplyBaseUri()
    {
        var contentParent = new ContentElement();
        var contentChild = new ContentElement();
        contentParent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(ParentBaseUri, UriKind.Absolute));
        ContentOperations.SetParent(contentChild, contentParent);

        await Assert.That(BaseUriHelper.GetBaseUri(contentChild)).IsEqualTo(new(ParentBaseUri, UriKind.Absolute));

        var frameworkParent = new ParentOwner();
        var frameworkContentChild = new FrameworkContentElement();
        frameworkParent.SetValue(BaseUriHelper.BaseUriProperty, new Uri(AbsoluteBaseUri, UriKind.Absolute));
        frameworkParent.AddLogical(frameworkContentChild);

        await Assert.That(ContentOperations.GetParent(frameworkContentChild)).IsNull();
        await Assert.That(BaseUriHelper.GetBaseUri(frameworkContentChild)).IsEqualTo(new(ApplicationBaseUri, UriKind.Absolute));
    }

    /// <summary>Verifies a nonvisual dependency object does not search its inheritance context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonvisualDependencyObjectStopsBeforeInheritanceContext()
    {
        var owner = new Border();
        owner.SetValue(BaseUriHelper.BaseUriProperty, new Uri(AbsoluteBaseUri, UriKind.Absolute));
        var brush = new SolidColorBrush();
        owner.Background = brush;

        await Assert.That(BaseUriHelper.GetBaseUri(brush)).IsEqualTo(new(ApplicationBaseUri, UriKind.Absolute));
    }

    /// <summary>A nonvisual dependency object with a local URI context.</summary>
    private sealed class UriContextObject : DependencyObject, IUriContext
    {
        /// <summary>Gets or sets the URI context value.</summary>
        public Uri? BaseUri { get; set; }
    }

    /// <summary>A framework element with a local URI context.</summary>
    private sealed class UriContextElement : FrameworkElement, IUriContext
    {
        /// <summary>Gets or sets the URI context value.</summary>
        Uri? IUriContext.BaseUri { get; set; }
    }

    /// <summary>A framework element that can expose independent visual and logical ancestry.</summary>
    private sealed class ParentOwner : FrameworkElement
    {
        /// <summary>Adds the supplied visual through the framework's visual-child contract.</summary>
        /// <param name="child">The visual child.</param>
        internal void AddVisual(Visual child) => AddVisualChild(child);

        /// <summary>Adds the supplied object through the framework's logical-child contract.</summary>
        /// <param name="child">The logical child.</param>
        internal void AddLogical(object child) => AddLogicalChild(child);
    }
}
