// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks that XAML event handlers are bound by name only while reflection discovery is enabled.</summary>
[NotInParallel]
public sealed class XamlEventConverterReflectionTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The handler method name written into the event member.</summary>
    private const string HandlerName = "HandleEvent";

    /// <summary>With reflection discovery on, the handler name is bound to the method of the document root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerIsBoundByNameWhenReflectionIsOn()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            using var writer = new XamlObjectWriter(new());
            WriteRootWithTarget(writer);
            var root = (XamlEventRootParityTests.EventRoot)writer.Result;
            root.Target!.Raise();

            await Assert.That(root.InvocationCount).IsEqualTo(1);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, binding the handler by name reports that it is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerBindingIsNotSupportedWhenReflectionIsOff()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        XamlSchemaMemberRegistry.Register(typeof(XamlEventRootParityTests.EventRoot));
        XamlSchemaMemberRegistry.Register(typeof(XamlEventRootParityTests.EventTarget));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var writer = new XamlObjectWriter(new());
            var exception = await Assert.That(() => WriteRootWithTarget(writer)).Throws<Exception>();
            writer.Clear();

            await Assert.That(DescribeChain(exception)).Contains(nameof(NotSupportedException));
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Lists the exception type names from an exception to its innermost cause.</summary>
    /// <param name="exception">The outermost exception.</param>
    /// <returns>The type names, outermost first, with their messages.</returns>
    private static string DescribeChain(Exception? exception)
    {
        var chain = new System.Text.StringBuilder();
        for (var current = exception; current is not null; current = current.InnerException)
        {
            _ = chain.Append(current.GetType().Name).Append(": ").AppendLine(current.Message);
        }

        return chain.ToString();
    }

    /// <summary>Writes a root whose target event is given a handler name.</summary>
    /// <param name="writer">The XAML writer.</param>
    private static void WriteRootWithTarget(XamlObjectWriter writer)
    {
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(XamlEventRootParityTests.EventRoot));
        var targetType = schema.GetXamlType(typeof(XamlEventRootParityTests.EventTarget));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(XamlEventRootParityTests.EventRoot.Target)));
        writer.WriteStartObject(targetType);
        writer.WriteStartMember(targetType.GetMember(nameof(XamlEventRootParityTests.EventTarget.Triggered)));
        writer.WriteValue(HandlerName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }
}
