// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies direct scalar node handling for collection and construction directives.</summary>
public sealed class XamlCollectionValueTests
{
    /// <summary>The number of scalar values before and after the child object.</summary>
    private const int ScalarItemCount = 2;

    /// <summary>The number of scalar values in a consecutive item sequence.</summary>
    private const int ConsecutiveItemCount = 2;

    /// <summary>The first integer inserted into a typed list.</summary>
    private const int FirstItemValue = 17;

    /// <summary>The second integer inserted into a typed list.</summary>
    private const int SecondItemValue = 29;

    /// <summary>The first constructor argument.</summary>
    private const string FirstArgument = "left";

    /// <summary>The second constructor argument.</summary>
    private const string SecondArgument = "right";

    /// <summary>The value assigned to an ordinary property.</summary>
    private const string RegularPropertyValue = "assigned";

    /// <summary>The text preceding an object item.</summary>
    private const string BeforeObject = "before";

    /// <summary>Writes mixed scalar and object items directly to an existing list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsAcceptScalarValuesAroundObjectValues()
    {
        IList<object> items = [];
        using var writer = CreateWriter(items);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(items.GetType()));
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteValue(BeforeObject);

        await Assert.That(items.Count).IsEqualTo(1);
        await Assert.That(items[0]).IsEqualTo(BeforeObject);
        await Assert.That(writer.Result).IsNull();

        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(object)));
        writer.WriteEndObject();
        writer.WriteValue("after");
        await Assert.That(items.Count).IsEqualTo(ScalarItemCount + 1);
        await Assert.That(items[ScalarItemCount]).IsEqualTo("after");
        await Assert.That(writer.Result).IsNull();

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(items);
        await Assert.That(items[1].GetType()).IsEqualTo(typeof(object));
    }

    /// <summary>Writes consecutive scalar values to a typed collection directive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsAcceptConsecutiveScalarValues()
    {
        IList<int> items = [];
        using var writer = CreateWriter(items);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(items.GetType()));
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteValue(FirstItemValue);
        writer.WriteValue(SecondItemValue);

        await Assert.That(items.Count).IsEqualTo(ConsecutiveItemCount);
        await Assert.That(items[0]).IsEqualTo(FirstItemValue);
        await Assert.That(items[1]).IsEqualTo(SecondItemValue);
        await Assert.That(writer.Result).IsNull();

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(items);
    }

    /// <summary>Appends multiple constructor arguments without requiring individual member endings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArgumentsAcceptConsecutiveScalarValues()
    {
        using var writer = CreateWriter();
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(CollectionValueConstructor)));
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(FirstArgument);
        writer.WriteValue(SecondArgument);
        await Assert.That(writer.Result).IsNull();

        writer.WriteEndMember();
        writer.WriteEndObject();

        var result = writer.Result as CollectionValueConstructor
            ?? throw new InvalidOperationException("The constructor arguments did not create a CollectionValueConstructor.");
        await Assert.That(result.First).IsEqualTo(FirstArgument);
        await Assert.That(result.Second).IsEqualTo(SecondArgument);
    }

    /// <summary>Retains the EndMember boundary for an ordinary scalar property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryScalarPropertyStillRequiresEndMember()
    {
        var instance = new VisibilityPublicFixture();
        using var writer = CreateWriter(instance);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(instance.GetType()));
        writer.WriteStartMember(writer.SchemaContext.GetXamlType(instance.GetType()).GetMember(nameof(VisibilityPublicFixture.Value)));
        writer.WriteValue(RegularPropertyValue);

        await Assert.That(() => writer.WriteStartMember(XamlLanguage.Name)).Throws<XamlObjectWriterException>();
        await Assert.That(instance.Value).IsEqualTo(string.Empty);

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(instance.Value).IsEqualTo(RegularPropertyValue);
    }

    /// <summary>Creates a writer that uses the supplied object as its root.</summary>
    /// <param name="root">The root collection or object.</param>
    /// <returns>The configured object writer.</returns>
    private static XamlObjectWriter CreateWriter(object root) => new(new(), new XamlObjectWriterSettings { RootObjectInstance = root });

    /// <summary>Creates an object writer for a constructed root.</summary>
    /// <returns>The object writer.</returns>
    private static XamlObjectWriter CreateWriter() => new(new());
}
