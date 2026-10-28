// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native run designer-serialization convention independently of text content.</summary>
public sealed class RunSerializationTests
{
    /// <summary>Gets the native content, designer-manager and writer-mode observations.</summary>
    /// <returns>The fixed native manager outcomes across text assignment states.</returns>
    public static IEnumerable<(string Content, string Manager, XamlWriterMode Mode, bool Expected)> Cases()
    {
        foreach (var content in new[] { "untouched", "empty", "content" })
        {
            foreach (var mode in new[] { XamlWriterMode.Expression, XamlWriterMode.Value })
            {
                yield return (content, "missing", mode, false);
                yield return (content, "object", mode, true);
                yield return (content, "xml", mode, false);
            }
        }
    }

    /// <summary>Matches native writer selection for cold, empty and populated runs.</summary>
    /// <param name="content">The inline initialization state.</param>
    /// <param name="manager">The designer manager and XML-writer presence.</param>
    /// <param name="mode">The designer's expression or value mode.</param>
    /// <param name="expected">The fixed native selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task SelectsNativeSerializationContext(string content, string manager, XamlWriterMode mode, bool expected)
    {
        var run = new Run();
        if (content == "empty")
        {
            run.Text = string.Empty;
        }
        else if (content == "content")
        {
            run.Text = "text";
        }

        await using var text = new StringWriter(CultureInfo.InvariantCulture);
        await using var writer = XmlWriter.Create(text, new() { Async = true });
        XamlDesignerSerializationManager? context = manager switch
        {
            "missing" => null,
            "object" => new(null),
            _ => new(writer),
        };
        if (context is not null)
        {
            context.XamlWriterMode = mode;
        }

        await Assert.That(run.ShouldSerializeText(context)).IsEqualTo(expected);
    }

    /// <summary>Matches native declared method shape, designer visibility and oblivious parameter metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaresNativeDesignerMethod()
    {
        var method = typeof(Run).GetMethod(nameof(Run.ShouldSerializeText), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(method.IsVirtual).IsFalse();
        await Assert.That(method.IsStatic).IsFalse();
        var parameters = method.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(XamlDesignerSerializationManager));
        await Assert.That(parameters[0].Name).IsEqualTo("manager");
        await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()!.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>Matches native context-only evaluation without accessing run thread-affine state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllowsContextSelectionFromAnotherThread()
    {
        var run = new Run();
        XamlDesignerSerializationManager manager = new(null);
        TaskCompletionSource<(bool HasAccess, bool Serialize)> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread worker = new(() =>
        {
            try
            {
                completion.SetResult((run.CheckAccess(), run.ShouldSerializeText(manager)));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        })
        {
            IsBackground = true,
        };
        worker.Start();
        var actual = await completion.Task;
        await Assert.That(actual.HasAccess).IsFalse();
        await Assert.That(actual.Serialize).IsTrue();
    }
}
