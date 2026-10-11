// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF schema members expose and use their dependency-property identities.</summary>
public sealed class WpfSchemaMemberTests
{
    /// <summary>The empty default value used by the regular and attached dependency properties.</summary>
    internal const string EmptyString = "";

    /// <summary>The fully qualified type name of WPF's shared XAML schema context.</summary>
    private const string SharedSchemaContextTypeName = "System.Windows.Baml2006.WpfSharedXamlSchemaContext";

    /// <summary>The CLR namespace declaration used by the XML fixtures.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The XAML presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The singleton member name exposed by the shared schema context.</summary>
    private const string InstanceMemberName = "Instance";

    /// <summary>The text assigned by the XML object-graph fixture.</summary>
    private const string MarkupValue = "assigned by markup";

    /// <summary>The exception message used when a dependency-property-backed member is missing.</summary>
    private const string DependencyPropertyMemberMissingMessage = "The dependency-property-backed member was not found.";

    /// <summary>The XML markup that assigns a dependency-property-backed CLR wrapper.</summary>
    private const string MemberMarkup = $"<local:MemberTarget xmlns=\"{PresentationNamespace}\" xmlns:local=\"{FixtureNamespace}\" Value=\"{MarkupValue}\" />";

    /// <summary>The schema context used for ordinary text XAML member discovery.</summary>
    private static readonly XamlSchemaContext SchemaContext = GetSharedSchemaContext();

    /// <summary>Rejects reflection wrappers and reuses descriptors for genuine runtime types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedContextRequiresRuntimeTypesAndCachesDescriptors()
    {
        await Assert.That(static () => SchemaContext.GetXamlType(new TypeDelegator(typeof(MemberTarget)))).Throws<ArgumentException>();
        await Assert.That(SchemaContext.GetXamlType(typeof(MemberTarget))).IsSameReferenceAs(SchemaContext.GetXamlType(typeof(MemberTarget)));
    }

    /// <summary>Reflects ordinary and attached members from the shared WPF schema context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaResolvesDependencyPropertyAndAttachedMembers()
    {
        XamlType targetType = SchemaContext.GetXamlType(typeof(MemberTarget));
        XamlMember valueMember = targetType.GetMember(nameof(MemberTarget.Value))
            ?? throw new InvalidOperationException(DependencyPropertyMemberMissingMessage);
        XamlMember attachedMember = SchemaContext.GetXamlType(typeof(AttachedOwner)).GetAttachableMember(AttachedOwner.AttachedValueName)
            ?? throw new InvalidOperationException("The attached dependency-property-backed member was not found.");

        await Assert.That(valueMember.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(valueMember.IsReadOnly).IsFalse();
        await Assert.That(valueMember.Invoker.GetValue(new MemberTarget())).IsEqualTo(string.Empty);
        await Assert.That(attachedMember.IsAttachable).IsTrue();
        await Assert.That(attachedMember.Type.UnderlyingType).IsEqualTo(typeof(string));

        var target = new MemberTarget();
        valueMember.Invoker.SetValue(target, MarkupValue);
        await Assert.That(target.GetValue(MemberTarget.ValueProperty)).IsEqualTo(MarkupValue);
        await Assert.That(valueMember.Invoker.GetValue(target)).IsEqualTo(MarkupValue);

        var attachedTarget = new DependencyObject();
        attachedMember.Invoker.SetValue(attachedTarget, MarkupValue);
        await Assert.That(attachedTarget.GetValue(AttachedOwner.AttachedValueProperty)).IsEqualTo(MarkupValue);
        await Assert.That(attachedMember.Invoker.GetValue(attachedTarget)).IsEqualTo(MarkupValue);
    }

    /// <summary>Uses the WPF schema context while reading and writing a real dependency-object graph.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlReaderAndObjectWriterAssignThroughDependencyProperty()
    {
        using var reader = new XamlXmlReader(new StringReader(MemberMarkup), SchemaContext);
        using var writer = new XamlObjectWriter(SchemaContext);
        XamlServices.Transform(reader, writer);

        var result = writer.Result as MemberTarget
            ?? throw new InvalidOperationException("The XAML object writer did not create a MemberTarget.");
        await Assert.That(result.GetValue(MemberTarget.ValueProperty)).IsEqualTo(MarkupValue);
        await Assert.That(result.ReadLocalValue(MemberTarget.ValueProperty)).IsEqualTo(MarkupValue);
    }

    /// <summary>Rejects ordinary CLR properties from attached-member lookup and reports exact dependency-property targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedLookupRequiresAttachedAccessorsAndTargetPropertyIsDependencyProperty()
    {
        XamlType ordinaryType = SchemaContext.GetXamlType(typeof(MemberTarget));
        XamlMember ordinaryOnly = ordinaryType.GetAttachableMember(nameof(MemberTarget.OrdinaryValue));
        XamlMember valueMember = ordinaryType.GetMember(nameof(MemberTarget.Value))
            ?? throw new InvalidOperationException(DependencyPropertyMemberMissingMessage);
        var target = (IProvideValueTarget)valueMember;

        await Assert.That(ordinaryOnly).IsNull();
        await Assert.That(target.TargetProperty).IsSameReferenceAs(MemberTarget.ValueProperty);
        await Assert.That(() => target.TargetObject).Throws<NotSupportedException>();
    }

    /// <summary>Preserves read-only dependency-property metadata and falls back to a CLR content getter only for null DP values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadOnlyShapeAndNullContentPropertyFallbackMatchWpf()
    {
        XamlType readOnlyType = SchemaContext.GetXamlType(typeof(MemberTarget));
        XamlMember readOnlyMember = readOnlyType.GetMember(nameof(MemberTarget.ReadOnlyValue))
            ?? throw new InvalidOperationException("The read-only dependency-property-backed member was not found.");
        XamlType contentType = SchemaContext.GetXamlType(typeof(ContentTarget));
        XamlMember contentMember = contentType.ContentProperty
            ?? throw new InvalidOperationException("The dependency-property content member was not found.");
        var contentTarget = new ContentTarget();

        await Assert.That(readOnlyMember.IsReadOnly).IsTrue();
        await Assert.That(readOnlyMember.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(readOnlyMember.Invoker.UnderlyingSetter).IsNull();
        await Assert.That(MemberTarget.ReadOnlyValueProperty.ReadOnly).IsTrue();
        await Assert.That(readOnlyMember.Invoker.GetValue(new MemberTarget())).IsEqualTo(MemberTarget.ReadOnlyValueProperty.GetMetadata(typeof(MemberTarget)).DefaultValue);
        await Assert.That(contentMember.Name).IsEqualTo(nameof(ContentTarget.Items));
        await Assert.That(contentTarget.ReadLocalValue(ContentTarget.ItemsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(contentMember.Invoker.GetValue(contentTarget)).IsSameReferenceAs(contentTarget.Items);
    }

    /// <summary>Uses local dependency-property state and a matching ShouldSerialize hook for serialization decisions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShouldSerializeUsesDependencyPropertyStateAndCustomHook()
    {
        XamlType type = SchemaContext.GetXamlType(typeof(MemberTarget));
        XamlMember valueMember = type.GetMember(nameof(MemberTarget.Value))
            ?? throw new InvalidOperationException(DependencyPropertyMemberMissingMessage);
        XamlMember guardedMember = type.GetMember(nameof(MemberTarget.GuardedValue))
            ?? throw new InvalidOperationException("The custom serialization member was not found.");
        var target = new MemberTarget();
        var guarded = new MemberTarget { SerializeGuardedValue = true };
        var suppressed = new MemberTarget { SerializeGuardedValue = false };
        var attachedTarget = new DependencyObject();
        XamlMember attachedMember = SchemaContext.GetXamlType(typeof(AttachedOwner)).GetAttachableMember(AttachedOwner.AttachedValueName)
            ?? throw new InvalidOperationException("The attached dependency-property-backed member was not found.");

        await Assert.That(valueMember.Invoker.ShouldSerializeValue(target)).IsEqualTo(ShouldSerializeResult.False);
        target.SetValue(MemberTarget.ValueProperty, MarkupValue);
        await Assert.That(valueMember.Invoker.ShouldSerializeValue(target)).IsEqualTo(ShouldSerializeResult.Default);
        await Assert.That(guardedMember.Invoker.ShouldSerializeValue(guarded)).IsEqualTo(ShouldSerializeResult.True);
        await Assert.That(guardedMember.Invoker.ShouldSerializeValue(suppressed)).IsEqualTo(ShouldSerializeResult.False);
        await Assert.That(attachedMember.Invoker.ShouldSerializeValue(attachedTarget)).IsEqualTo(ShouldSerializeResult.False);
        attachedTarget.SetValue(AttachedOwner.AttachedValueProperty, MarkupValue);
        await Assert.That(attachedMember.Invoker.ShouldSerializeValue(attachedTarget)).IsEqualTo(ShouldSerializeResult.Default);
    }

    /// <summary>Finds the shared context through its internal singleton surface.</summary>
    /// <returns>The WPF schema context.</returns>
    private static XamlSchemaContext GetSharedSchemaContext()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType(SharedSchemaContextTypeName, throwOnError: true)!;
        PropertyInfo? instanceProperty = contextType.GetProperty(InstanceMemberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        MethodInfo? getter = instanceProperty?.GetGetMethod(nonPublic: true);
        object? instance = getter is null ? null : InvokeUnwrapped(getter, null);
        if (instance is null)
        {
            FieldInfo instanceField = contextType.GetField(InstanceMemberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("The shared WPF schema context singleton was not found.");
            instance = instanceField.GetValue(null);
        }

        return instance as XamlSchemaContext
            ?? throw new InvalidOperationException("The shared WPF schema context singleton did not contain a schema context.");
    }

    /// <summary>Invokes reflected singleton accessors while preserving their original exception.</summary>
    /// <param name="method">The reflected method.</param>
    /// <param name="target">The invocation target.</param>
    /// <returns>The invocation result.</returns>
    private static object? InvokeUnwrapped(MethodInfo method, object? target)
    {
        try
        {
            return method.Invoke(target, null);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }
}
