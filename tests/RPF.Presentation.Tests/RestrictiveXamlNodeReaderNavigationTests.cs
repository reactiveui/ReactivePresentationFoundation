// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Xaml;
using NodeReader = System.Xaml.XamlReader;

namespace System.Windows.Markup.Tests;

/// <summary>Checks navigation types in the restrictive XAML type policy.</summary>
public sealed class RestrictiveXamlNodeReaderNavigationTests
{
    /// <summary>Blocks navigation types and derived types while retaining ordinary controls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultPolicyBlocksNavigationTypesAndSubclasses()
    {
        using NodeReader reader = CreateReader(
        [
            typeof(WebBrowser),
            typeof(MediaElement),
            typeof(DerivedMediaElement),
            typeof(Frame),
            typeof(DerivedFrame),
            typeof(NavigationWindow),
            typeof(DerivedNavigationWindow),
            typeof(Grid)
        ]);

        await Assert.That(ReadTypes(reader)).IsEquivalentTo(new[] { typeof(Grid) });
    }

    /// <summary>Trusted explicit policy takes precedence over the navigation restriction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TrustedPoliciesAllowNavigationTypes()
    {
        Type[] types = [typeof(MediaElement), typeof(Frame), typeof(NavigationWindow)];
        using NodeReader explicitType = CreateReader(types, safeTypes: types);
        using NodeReader configuredName = CreateReader(
            types,
            names: [typeof(MediaElement).FullName!, typeof(Frame).FullName!, typeof(NavigationWindow).FullName!]);
        using NodeReader wildcard = CreateReader(types, names: ["*"]);

        await Assert.That(ReadTypes(explicitType)).IsEquivalentTo(types);
        await Assert.That(ReadTypes(configuredName)).IsEquivalentTo(types);
        await Assert.That(ReadTypes(wildcard)).IsEquivalentTo(types);
    }

    /// <summary>Rejects a WPF-looking type from another assembly unless trusted policy explicitly allows it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamespaceSpoofRequiresExplicitTypePolicy()
    {
        Type[] types = [typeof(DerivedGrid)];
        using NodeReader implicitPolicy = CreateReader(types);
        using NodeReader explicitPolicy = CreateReader(types, safeTypes: types);

        await Assert.That(ReadTypes(implicitPolicy)).IsEmpty();
        await Assert.That(ReadTypes(explicitPolicy)).IsEquivalentTo(types);
    }

    /// <summary>Constructs a filter over the supplied object types.</summary>
    /// <param name="types">Types to write into the input stream.</param>
    /// <param name="names">Trusted configured type names.</param>
    /// <param name="safeTypes">Trusted explicit types.</param>
    /// <returns>The filtering reader.</returns>
    private static NodeReader CreateReader(Type[] types, IEnumerable<string>? names = null, IEnumerable<Type>? safeTypes = null)
    {
        XamlSchemaContext schema = new();
        XamlNodeList nodes = new(schema);
        foreach (Type type in types)
        {
            nodes.Writer.WriteStartObject(schema.GetXamlType(type));
            nodes.Writer.WriteEndObject();
        }

        nodes.Writer.Close();
        Type readerType = typeof(XamlReader).Assembly.GetType("System.Windows.Markup.RestrictiveXamlNodeReader", true)!;
        MethodInfo factory = readerType.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!;
        return (NodeReader)factory.Invoke(null, [nodes.GetReader(), safeTypes, names])!;
    }

    /// <summary>Collects object types retained by the filter.</summary>
    /// <param name="reader">The reader to consume.</param>
    /// <returns>The retained types.</returns>
    private static Type[] ReadTypes(NodeReader reader)
    {
        List<Type> retained = [];
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                retained.Add(reader.Type.UnderlyingType);
            }
        }

        return [.. retained];
    }

    /// <summary>Provides a navigation-derived type in the implicit WPF namespace family.</summary>
    public sealed class DerivedMediaElement : MediaElement;

    /// <summary>Provides a frame-derived type in the implicit WPF namespace family.</summary>
    public sealed class DerivedFrame : Frame;

    /// <summary>Provides a navigation-window-derived type in the implicit WPF namespace family.</summary>
    public sealed class DerivedNavigationWindow : NavigationWindow;

    /// <summary>Provides a non-navigation DependencyObject in a WPF-looking namespace from the test assembly.</summary>
    public sealed class DerivedGrid : Grid;
}
