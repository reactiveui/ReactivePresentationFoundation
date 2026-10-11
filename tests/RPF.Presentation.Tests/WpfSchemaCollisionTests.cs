// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Preserves WPF schema failures when registered members collide with CLR members.</summary>
public sealed class WpfSchemaCollisionTests
{
    /// <summary>A dependency property collision with a CLR event keeps WPF's explicit failure.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task DependencyPropertyAndClrEventCollisionThrowsNotImplementedException()
    {
        RuntimeHelpers.RunClassConstructor(typeof(SchemaDpCollisionTarget).TypeHandle);
        XamlType schemaType = GetSharedSchema().GetXamlType(typeof(SchemaDpCollisionTarget));

        await Assert.That(() => schemaType.GetMember(nameof(SchemaDpCollisionTarget.Clash))).Throws<NotImplementedException>();
    }

    /// <summary>A routed event collision with a CLR property keeps WPF's explicit cast failure.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RoutedEventAndClrPropertyCollisionThrowsInvalidCastException()
    {
        RuntimeHelpers.RunClassConstructor(typeof(SchemaEventCollisionTarget).TypeHandle);
        XamlType schemaType = GetSharedSchema().GetXamlType(typeof(SchemaEventCollisionTarget));

        await Assert.That(() => schemaType.GetMember(nameof(SchemaEventCollisionTarget.Clash))).Throws<InvalidCastException>();
    }

    /// <summary>Gets the process-wide WPF schema instance through its internal type.</summary>
    /// <returns>The shared schema context.</returns>
    private static XamlSchemaContext GetSharedSchema()
    {
        Type contextType = typeof(Application).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", throwOnError: true)!;
        object instance = contextType.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        return (XamlSchemaContext)instance;
    }
}
