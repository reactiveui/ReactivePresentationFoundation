// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks services exposed by WPF schema members during markup extension evaluation.</summary>
public sealed class WpfSchemaServicesTests
{
    /// <summary>The fully qualified type name of WPF's shared XAML schema context.</summary>
    private const string SharedSchemaContextTypeName = "System.Windows.Baml2006.WpfSharedXamlSchemaContext";

    /// <summary>The CLR namespace declaration used by the XML fixture.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The presentation XAML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XML markup that assigns the result of a target-property probe.</summary>
    private const string Markup = $"<local:ServiceTarget xmlns=\"{PresentationNamespace}\" xmlns:local=\"{FixtureNamespace}\" ServiceValue=\"{{local:SchemaTargetProbe}}\" />";

    /// <summary>The shared WPF XAML schema context used by the reader and writer.</summary>
    private static readonly XamlSchemaContext SchemaContext = GetSharedSchemaContext();

    /// <summary>Returns the exact dependency-property identity from the markup extension's target service.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProvideValueTargetReturnsDependencyPropertyIdentity()
    {
        using var reader = new XamlXmlReader(new StringReader(Markup), SchemaContext);
        using var writer = new XamlObjectWriter(SchemaContext);
        XamlServices.Transform(reader, writer);

        var result = writer.Result as ServiceTarget
            ?? throw new InvalidOperationException("The XAML object writer did not create a ServiceTarget.");
        await Assert.That(result.GetValue(ServiceTarget.ServiceValueIdentity)).IsSameReferenceAs(ServiceTarget.ServiceValueIdentity);
    }

    /// <summary>Finds the shared context through its internal singleton surface.</summary>
    /// <returns>The WPF schema context.</returns>
    private static XamlSchemaContext GetSharedSchemaContext()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType(SharedSchemaContextTypeName, throwOnError: true)!;
        PropertyInfo? instanceProperty = contextType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        MethodInfo? getter = instanceProperty?.GetGetMethod(nonPublic: true);
        object? instance = getter is null ? null : InvokeUnwrapped(getter, null);
        if (instance is null)
        {
            FieldInfo instanceField = contextType.GetField("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("The shared WPF schema context singleton was not found.");
            instance = instanceField.GetValue(null);
        }

        return instance as XamlSchemaContext
            ?? throw new InvalidOperationException("The shared WPF schema context singleton did not contain a schema context.");
    }

    /// <summary>Invokes a reflected singleton accessor while preserving its original exception.</summary>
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
