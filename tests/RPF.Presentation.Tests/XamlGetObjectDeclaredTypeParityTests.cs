// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the schema type of an existing object retrieved from a member.</summary>
public sealed class XamlGetObjectDeclaredTypeParityTests
{
    /// <summary>The original numeric text supplied to the converter.</summary>
    private const string NumberText = "17";

    /// <summary>The numeric value produced by the converter.</summary>
    private const int NumberValue = 17;

    /// <summary>The source line supplied to the writer.</summary>
    private const int SourceLine = 19;

    /// <summary>The source position supplied to the writer.</summary>
    private const int SourcePosition = 7;

    /// <summary>Converter callbacks use the declared member type while targeting the retrieved instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterReceiverUsesDeclaredTypeAndRetrievedInstance()
    {
        var holder = new GetObjectDeclaredTypeHolder();
        using var writer = StartRetrievedObject(holder);
        var member = writer.SchemaContext.GetXamlType(typeof(GetObjectDeclaredTypeBase)).GetMember(nameof(GetObjectDeclaredTypeBase.Number));
        writer.WriteStartMember(member);
        writer.WriteValue(NumberText);
        writer.WriteEndMember();
        EndRetrievedObject(writer);

        await Assert.That(holder.Value.BaseConverterCalls).IsEqualTo(1);
        await Assert.That(holder.Value.DerivedConverterCalls).IsEqualTo(0);
        await Assert.That(holder.Value.ConverterSender).IsSameReferenceAs(holder.Value);
        await Assert.That(holder.Value.ConverterTarget).IsSameReferenceAs(holder.Value);
        await Assert.That(holder.Value.Number).IsEqualTo(NumberValue);
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Markup callbacks use the declared member type while targeting the retrieved instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupReceiverUsesDeclaredTypeAndRetrievedInstance()
    {
        var holder = new GetObjectDeclaredTypeHolder();
        using var writer = StartRetrievedObject(holder);
        var member = writer.SchemaContext.GetXamlType(typeof(GetObjectDeclaredTypeBase)).GetMember(nameof(GetObjectDeclaredTypeBase.Text));
        writer.WriteStartMember(member);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(GetObjectDeclaredTypeExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        EndRetrievedObject(writer);

        await Assert.That(holder.Value.BaseMarkupCalls).IsEqualTo(1);
        await Assert.That(holder.Value.DerivedMarkupCalls).IsEqualTo(0);
        await Assert.That(holder.Value.MarkupSender).IsSameReferenceAs(holder.Value);
        await Assert.That(holder.Value.MarkupTarget).IsSameReferenceAs(holder.Value);
        await Assert.That(holder.Value.Text).IsEqualTo("provided");
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Reports the original getter failure and the current source coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterFailureIsWrappedWithLineInformation()
    {
        var cause = new InvalidOperationException("getter failure");
        var holder = new GetObjectFailureDerived { Failure = cause };
        using var writer = StartFailureMember(holder);
        writer.SetLineInfo(SourceLine, SourcePosition);
        var failure = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        writer.Clear();

        await Assert.That(failure!.InnerException).IsSameReferenceAs(cause);
        await Assert.That(failure.LineNumber).IsEqualTo(SourceLine);
        await Assert.That(failure.LinePosition).IsEqualTo(SourcePosition);
        var member = FailureMember(writer.SchemaContext);
        var message = $"Get property '{member}' threw an exception.";
        await Assert.That(failure.Message).Contains(message);
    }

    /// <summary>Preserves a critical exception raised through reflection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalGetterFailureIsNotWrappedByWriter()
    {
        var cause = new System.Security.SecurityException("critical getter failure");
        var holder = new GetObjectFailureDerived { Failure = cause };
        using var writer = StartFailureMember(holder);
        var failure = await Assert.That(() => writer.WriteGetObject()).Throws<TargetInvocationException>();
        writer.Clear();

        await Assert.That(failure!.InnerException).IsSameReferenceAs(cause);
    }

    /// <summary>A null getter diagnostic identifies the actual root type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullGetterReportsRuntimeOwnerType()
    {
        var holder = new GetObjectFailureDerived();
        using var writer = StartFailureMember(holder);
        var failure = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        writer.Clear();

        await Assert.That(failure!.Message).IsEqualTo($"Collection property '{holder.GetType()}'.'{nameof(GetObjectFailureBase.Value)}' is null.");
        await Assert.That(failure.InnerException).IsNull();
    }

    /// <summary>Opens the failing member on a root declared as its base type.</summary>
    /// <param name="holder">The supplied derived root.</param>
    /// <returns>The writer positioned before the GetObject node.</returns>
    private static XamlObjectWriter StartFailureMember(GetObjectFailureDerived holder)
    {
        var schema = new XamlSchemaContext();
        var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = holder });
        var type = schema.GetXamlType(typeof(GetObjectFailureBase));
        writer.WriteStartObject(type);
        writer.WriteStartMember(FailureMember(schema));
        return writer;
    }

    /// <summary>Creates explicit metadata for a read-only noncollection member.</summary>
    /// <param name="schema">The writer schema.</param>
    /// <returns>The member supplied directly to the object writer.</returns>
    private static XamlMember FailureMember(XamlSchemaContext schema) =>
        new(typeof(GetObjectFailureBase).GetProperty(nameof(GetObjectFailureBase.Value))!, schema);

    /// <summary>Opens a retrieved object whose declared and runtime types differ.</summary>
    /// <param name="holder">The supplied root.</param>
    /// <returns>The writer positioned inside the retrieved object.</returns>
    private static XamlObjectWriter StartRetrievedObject(GetObjectDeclaredTypeHolder holder)
    {
        var schema = new XamlSchemaContext();
        var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = holder });
        var type = schema.GetXamlType(typeof(GetObjectDeclaredTypeHolder));
        writer.WriteStartObject(type);
        XamlMember member = new(typeof(GetObjectDeclaredTypeHolder).GetProperty(nameof(GetObjectDeclaredTypeHolder.Value))!, schema);
        writer.WriteStartMember(member);
        writer.WriteGetObject();
        return writer;
    }

    /// <summary>Closes the retrieved object, its member, and the root.</summary>
    /// <param name="writer">The active writer.</param>
    private static void EndRetrievedObject(XamlObjectWriter writer)
    {
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }
}
