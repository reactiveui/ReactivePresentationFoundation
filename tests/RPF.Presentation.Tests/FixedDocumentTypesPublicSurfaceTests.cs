// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Pins the declared public and protected members of the fixed document and composition types to the WPF 11.0.0 reference surface.</summary>
public sealed class FixedDocumentTypesPublicSurfaceTests
{
    /// <summary>The members that the tests list: public and protected, declared by the type itself.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The name of the source property of the two reference types.</summary>
    private const string SourceName = "Source";

    /// <summary>The name of the print ticket property.</summary>
    private const string PrintTicketName = "PrintTicket";

    /// <summary>The name of the constructor member.</summary>
    private const string ConstructorName = ".ctor";

    /// <summary>The name of the logical children member.</summary>
    private const string LogicalChildrenName = "LogicalChildren";

    /// <summary>DocumentReference declares the five members of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentReferenceDeclaresTheWpfMembers()
    {
        await AssertMembers(typeof(DocumentReference), ConstructorName, "GetDocument", "SetDocument", SourceName, "SourceProperty");
        await AssertDependencyProperty(DocumentReference.SourceProperty, SourceName, typeof(Uri), typeof(DocumentReference));
        await Assert.That(typeof(DocumentReference).IsSealed).IsTrue();
        await Assert.That(typeof(DocumentReference).BaseType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(typeof(DocumentReference).GetCustomAttribute<UsableDuringInitializationAttribute>()!.Usable).IsFalse();
    }

    /// <summary>FixedDocumentSequence declares the seven members of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedDocumentSequenceDeclaresTheWpfMembers()
    {
        await AssertMembers(
            typeof(FixedDocumentSequence),
            ConstructorName,
            "DocumentPaginator",
            LogicalChildrenName,
            "OnCreateAutomationPeer",
            PrintTicketName,
            "PrintTicketProperty",
            "References");
        await AssertDependencyProperty(FixedDocumentSequence.PrintTicketProperty, PrintTicketName, typeof(object), typeof(FixedDocumentSequence));
        await Assert.That(typeof(FixedDocumentSequence).BaseType).IsEqualTo(typeof(FrameworkContentElement));
        await Assert.That(typeof(FixedDocumentSequence).GetCustomAttribute<ContentPropertyAttribute>()!.Name).IsEqualTo("References");
        await Assert.That(new FixedDocumentSequence().Focusable).IsTrue();
    }

    /// <summary>PageContent declares the eleven members of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageContentDeclaresTheWpfMembers()
    {
        await AssertMembers(
            typeof(PageContent),
            ConstructorName,
            "Child",
            "GetPageRoot",
            "GetPageRootAsync",
            "GetPageRootAsyncCancel",
            "GetPageRootCompleted",
            "LinkTargets",
            LogicalChildrenName,
            "ShouldSerializeChild",
            SourceName,
            "SourceProperty");
        await AssertDependencyProperty(PageContent.SourceProperty, SourceName, typeof(Uri), typeof(PageContent));
        await Assert.That(typeof(PageContent).IsSealed).IsTrue();
        await Assert.That(typeof(PageContent).GetCustomAttribute<ContentPropertyAttribute>()!.Name).IsEqualTo("Child");
    }

    /// <summary>FrameworkTextComposition declares the five members of WPF and no public constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkTextCompositionDeclaresTheWpfMembers()
    {
        await AssertMembers(typeof(FrameworkTextComposition), "Complete", "CompositionLength", "CompositionOffset", "ResultLength", "ResultOffset");
        await Assert.That(typeof(FrameworkTextComposition).IsSealed).IsFalse();
        await Assert.That(typeof(FrameworkTextComposition).GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
    }

    /// <summary>FrameworkRichTextComposition declares the four members of WPF and is sealed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkRichTextCompositionDeclaresTheWpfMembers()
    {
        await AssertMembers(typeof(FrameworkRichTextComposition), "CompositionEnd", "CompositionStart", "ResultEnd", "ResultStart");
        await Assert.That(typeof(FrameworkRichTextComposition).IsSealed).IsTrue();
        await Assert.That(typeof(FrameworkRichTextComposition).BaseType).IsEqualTo(typeof(FrameworkTextComposition));
    }

    /// <summary>Checks the accessibility of the members that WPF exposes to derived or assembly callers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedMembersKeepTheWpfAccessibility()
    {
        var automationPeer = typeof(FixedDocumentSequence).GetMethod("OnCreateAutomationPeer", Declared)!;
        await Assert.That(automationPeer.IsFamily).IsTrue();
        var logicalChildren = typeof(PageContent).GetProperty(LogicalChildrenName, Declared)!.GetMethod!;
        await Assert.That(logicalChildren.IsFamilyOrAssembly).IsTrue();
        logicalChildren = typeof(FixedDocumentSequence).GetProperty(LogicalChildrenName, Declared)!.GetMethod!;
        await Assert.That(logicalChildren.IsFamilyOrAssembly).IsTrue();
    }

    /// <summary>Compares the visible member names of a type with the expected names.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="expected">The expected member names.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMembers(Type type, params string[] expected)
    {
        var names = new List<string>();
        var members = type.GetMembers(Declared);
        for (var index = 0; index < members.Length; index++)
        {
            var member = members[index];
            if (IsVisible(member) && !names.Contains(member.Name))
            {
                names.Add(member.Name);
            }
        }

        names.Sort(StringComparer.Ordinal);
        var sorted = (string[])expected.Clone();
        Array.Sort(sorted, StringComparer.Ordinal);
        await Assert.That(string.Join("|", names)).IsEqualTo(string.Join("|", sorted));
    }

    /// <summary>Returns whether a member is part of the public or protected surface.</summary>
    /// <param name="member">The member to test.</param>
    /// <returns>True for a visible constructor, method, property, event or field that is not an accessor.</returns>
    private static bool IsVisible(MemberInfo member) => member switch
    {
        ConstructorInfo constructor => constructor.IsPublic || constructor.IsFamily || constructor.IsFamilyOrAssembly,
        MethodInfo method => !method.IsSpecialName && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly),
        PropertyInfo property => IsAccessorVisible(property.GetMethod ?? property.SetMethod!),
        EventInfo eventInfo => IsAccessorVisible(eventInfo.AddMethod!),
        FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly,
        _ => false,
    };

    /// <summary>Returns whether the accessor of a property or event is public or protected.</summary>
    /// <param name="accessor">The accessor method.</param>
    /// <returns>True when the accessor is visible outside the assembly or to derived types.</returns>
    private static bool IsAccessorVisible(MethodInfo accessor) => accessor.IsPublic || accessor.IsFamily || accessor.IsFamilyOrAssembly;

    /// <summary>Checks the registration of a dependency property.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="name">The expected registered name.</param>
    /// <param name="propertyType">The expected value type.</param>
    /// <param name="ownerType">The expected owner type.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDependencyProperty(DependencyProperty property, string name, Type propertyType, Type ownerType)
    {
        await Assert.That(property.Name).IsEqualTo(name);
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.OwnerType).IsEqualTo(ownerType);
    }
}
