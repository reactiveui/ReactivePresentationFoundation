// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>
/// Tests that the assemblies forward the types WPF 11.0.0 moved out of them, so that code compiled against an older layout of WPF
/// still finds each type under the assembly it was compiled against.
/// </summary>
public sealed class WpfTypeForwarderTests
{
    /// <summary>The types WindowsBase forwards to System.Xaml, as in WPF.</summary>
    private static readonly Type[] WindowsBaseToXaml =
    [
        typeof(AmbientAttribute),
        typeof(ArrayExtension),
        typeof(ConstructorArgumentAttribute),
        typeof(ContentPropertyAttribute),
        typeof(ContentWrapperAttribute),
        typeof(DateTimeValueSerializer),
        typeof(System.Windows.Markup.DependsOnAttribute),
        typeof(DictionaryKeyPropertyAttribute),
        typeof(IComponentConnector),
        typeof(INameScope),
        typeof(IProvideValueTarget),
        typeof(IUriContext),
        typeof(IValueSerializerContext),
        typeof(IXamlTypeResolver),
        typeof(MarkupExtension),
        typeof(MarkupExtensionReturnTypeAttribute),
        typeof(NameScopePropertyAttribute),
        typeof(NullExtension),
        typeof(RootNamespaceAttribute),
        typeof(RuntimeNamePropertyAttribute),
        typeof(StaticExtension),
        typeof(TrimSurroundingWhitespaceAttribute),
        typeof(TypeExtension),
        typeof(UidPropertyAttribute),
        typeof(UsableDuringInitializationAttribute),
        typeof(ValueSerializer),
        typeof(WhitespaceSignificantCollectionAttribute),
        typeof(XmlLangPropertyAttribute),
        typeof(XmlnsCompatibleWithAttribute),
        typeof(XmlnsDefinitionAttribute),
        typeof(XmlnsPrefixAttribute),
    ];

    /// <summary>The types WindowsBase forwards to the base class library, as in WPF.</summary>
    private static readonly Type[] WindowsBaseToRuntime =
    [
        typeof(FileFormatException),
        typeof(INotifyCollectionChanged),
        typeof(NotifyCollectionChangedAction),
        typeof(NotifyCollectionChangedEventArgs),
        typeof(NotifyCollectionChangedEventHandler),
        typeof(ObservableCollection<>),
        typeof(ReadOnlyObservableCollection<>),
        typeof(ValueSerializerAttribute),
    ];

    /// <summary>The markup types PresentationFramework forwards, as in WPF.</summary>
    private static readonly Type[] FrameworkForwarders =
    [
        typeof(ArrayExtension),
        typeof(IProvideValueTarget),
        typeof(NameScope),
        typeof(NullExtension),
        typeof(StaticExtension),
        typeof(TypeExtension),
    ];

    /// <summary>The types PresentationCore forwards, as in WPF.</summary>
    private static readonly Type[] CoreForwarders = [typeof(System.Windows.Input.ICommand), typeof(IUriContext), typeof(TextFormattingMode)];

    /// <summary>Verifies WindowsBase forwards the markup types that live in System.Xaml and the collection types of the base class library.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsBaseForwardsMarkupAndCollectionTypes()
    {
        var forwarded = typeof(DependencyObject).Assembly.GetForwardedTypes();

        await Assert.That(Missing(forwarded, WindowsBaseToXaml)).IsEmpty();
        await Assert.That(Missing(forwarded, WindowsBaseToRuntime)).IsEmpty();
        await Assert.That(typeof(MarkupExtension).Assembly).IsNotSameReferenceAs(typeof(DependencyObject).Assembly);
    }

    /// <summary>Verifies PresentationFramework, PresentationCore and System.Xaml forward the types WPF moved to other assemblies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationAssembliesForwardMovedTypes()
    {
        var framework = typeof(FrameworkElement).Assembly.GetForwardedTypes();
        var core = typeof(UIElement).Assembly.GetForwardedTypes();
        var xaml = typeof(MarkupExtension).Assembly.GetForwardedTypes();

        await Assert.That(Missing(framework, FrameworkForwarders)).IsEmpty();
        await Assert.That(Missing(core, CoreForwarders)).IsEmpty();
        await Assert.That(xaml).Contains(typeof(ValueSerializerAttribute));
    }

    /// <summary>Lists the expected types an assembly does not forward.</summary>
    /// <param name="forwarded">The types the assembly forwards.</param>
    /// <param name="expected">The types it should forward.</param>
    /// <returns>The names of the missing types.</returns>
    private static List<string> Missing(Type[] forwarded, Type[] expected)
    {
        List<string> missing = [];
        foreach (var type in expected)
        {
            if (Array.IndexOf(forwarded, type) < 0)
            {
                missing.Add(type.FullName!);
            }
        }

        return missing;
    }
}
