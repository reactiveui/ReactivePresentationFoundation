// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks writer state left by a failing GetObject operation.</summary>
public sealed class XamlGetObjectDeclaredTypeParityStateTests
{
    /// <summary>EndMember sees the retrieved frame rather than the parent's open member.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndMemberAfterFailedGetObjectRequiresMemberOnRetrievedFrame(bool throws)
    {
        using var writer = await StartFailedRetrieval(throws);
        var failure = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        var type = writer.SchemaContext.GetXamlType(typeof(object));
        await Assert.That(failure!.Message).IsEqualTo($"XAML Node Stream: Missing StartMember on Type '{type}' before EndMember.");
        writer.Clear();
    }

    /// <summary>GetObject sees no member on the retrieved frame after the first failure.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetObjectAfterFailedGetObjectRequiresMemberOnRetrievedFrame(bool throws)
    {
        using var writer = await StartFailedRetrieval(throws);
        var failure = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        var type = writer.SchemaContext.GetXamlType(typeof(object));
        await Assert.That(failure!.Message).IsEqualTo($"XAML Node Stream: GetObject requires a StartMember after StartObject '{type}'.");
        await Assert.That(failure.InnerException).IsNull();
        writer.Clear();
    }

    /// <summary>An ordinary member cannot construct the missing retrieved instance.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryMemberAfterFailedGetObjectCannotConstructRetrievedInstance(bool throws)
    {
        using var writer = await StartFailedRetrieval(throws);
        var member = writer.SchemaContext.GetXamlType(typeof(GetObjectFailureBase)).GetMember(nameof(GetObjectFailureBase.Failure));
        await Assert.That(() => writer.WriteStartMember(member)).Throws<XamlInternalException>();
        writer.Clear();
    }

    /// <summary>The key directive can start and end without creating a retrieved instance.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task KeyMemberAfterFailedGetObjectRemainsOnRetrievedFrame(bool throws)
    {
        using var writer = await StartFailedRetrieval(throws);
        writer.WriteStartMember(XamlLanguage.Key);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsNull();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsTypeOf<GetObjectFailureDerived>();
    }

    /// <summary>Closing the empty retrieved frame does not call object callbacks for it.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndObjectAfterFailedGetObjectPopsFrameAndCompletesRoot(bool throws)
    {
        var holder = new GetObjectFailureDerived { Failure = throws ? new InvalidOperationException("getter failure") : null };
        var afterProperties = new List<object>();
        using var writer = StartFailureMember(holder, afterProperties);
        await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        await Assert.That(writer.Result).IsNull();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsNull();
        await Assert.That(afterProperties.Count).IsEqualTo(0);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
        await Assert.That(afterProperties.Count).IsEqualTo(1);
        await Assert.That(afterProperties[0]).IsSameReferenceAs(holder);
    }

    /// <summary>Clear discards both failed and parent frames and allows a fresh stream.</summary>
    /// <param name="throws">Whether the getter throws instead of returning null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAfterFailedGetObjectAllowsFreshRoot(bool throws)
    {
        using var writer = await StartFailedRetrieval(throws);
        writer.Clear();
        await Assert.That(writer.Result).IsNull();
        var type = writer.SchemaContext.GetXamlType(typeof(GetObjectFailureBase));
        writer.WriteStartObject(type);
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsTypeOf<GetObjectFailureDerived>();
    }

    /// <summary>The null diagnostic retains the original member when its getter reenters the writer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantGetterNullDiagnosticUsesCapturedMember()
    {
        var holder = new XamlGetObjectDeclaredTypeParityReentrantHolder();
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = holder });
        var type = schema.GetXamlType(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder));
        var member = new XamlMember(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder).GetProperty(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.Value))!, schema);
        var calls = 0;
        holder.OnGet = () =>
        {
            calls++;
            writer.WriteEndObject();
            writer.WriteEndMember();
        };
        writer.WriteStartObject(type);
        writer.WriteStartMember(member);

        // WPF's source captures the parent member and instance before invoking the getter.
        var failure = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(failure!.Message).IsEqualTo($"Collection property '{holder.GetType()}'.'{nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.Value)}' is null.");
        await Assert.That(failure.InnerException).IsNull();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>A successful reentrant getter replaces the instance in the frame active on return.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantGetterSuccessUpdatesCurrentFrame()
    {
        var replacement = new XamlGetObjectDeclaredTypeParityReentrantHolder();
        var holder = new XamlGetObjectDeclaredTypeParityReentrantHolder { ReturnedValue = replacement };
        var schema = new XamlSchemaContext();
        var afterProperties = new List<object>();
        var settings = new XamlObjectWriterSettings
        {
            RootObjectInstance = holder,
            AfterPropertiesHandler = (_, args) => afterProperties.Add(args.Instance),
        };
        using var writer = new XamlObjectWriter(schema, settings);
        var type = schema.GetXamlType(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder));
        var member = new XamlMember(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder).GetProperty(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.Value))!, schema);
        var calls = 0;
        holder.OnGet = () =>
        {
            calls++;
            writer.WriteEndObject();
            writer.WriteEndMember();
        };
        writer.WriteStartObject(type);
        writer.WriteStartMember(member);

        // WPF's source assigns the getter result to the frame current after the getter returns.
        writer.WriteGetObject();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(writer.Result).IsNull();
        await Assert.That(afterProperties.Count).IsEqualTo(0);
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(replacement);
        await Assert.That(afterProperties.Count).IsEqualTo(1);
        await Assert.That(afterProperties[0]).IsSameReferenceAs(replacement);
    }

    /// <summary>Positions the writer at the failed retrieval for either failure mode.</summary>
    /// <param name="throws">Whether the getter throws.</param>
    /// <returns>The active writer.</returns>
    private static async Task<XamlObjectWriter> StartFailedRetrieval(bool throws)
    {
        var holder = new GetObjectFailureDerived { Failure = throws ? new InvalidOperationException("getter failure") : null };
        var writer = StartFailureMember(holder, []);
        await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
        return writer;
    }

    /// <summary>Opens an explicit read-only member on the supplied root.</summary>
    /// <param name="holder">The supplied root instance.</param>
    /// <param name="afterProperties">Collected callback instances.</param>
    /// <returns>The active writer.</returns>
    private static XamlObjectWriter StartFailureMember(GetObjectFailureDerived holder, List<object> afterProperties)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings
        {
            RootObjectInstance = holder,
            AfterPropertiesHandler = (_, args) => afterProperties.Add(args.Instance),
        };
        var writer = new XamlObjectWriter(schema, settings);
        writer.WriteStartObject(schema.GetXamlType(typeof(GetObjectFailureBase)));
        var member = new XamlMember(typeof(GetObjectFailureBase).GetProperty(nameof(GetObjectFailureBase.Value))!, schema);
        writer.WriteStartMember(member);
        return writer;
    }
}
