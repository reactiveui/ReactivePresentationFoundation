// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises selected conversion type versus current diagnostic type with one-shot public callbacks.</summary>
public sealed partial class ArrayExtensionTests
{
    /// <summary>The observed underlying replacement case.</summary>
    private const string UnderlyingReplace = "underlying-replace";

    /// <summary>The eight supplemental callback cases retain their observed state and error boundaries.</summary>
    /// <param name="kind">The finite observed callback case.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("name")]
    [Arguments("name-mutate")]
    [Arguments("name-throw")]
    [Arguments(UnderlyingReplace)]
    [Arguments("underlying-clear")]
    [Arguments("cold-add")]
    [Arguments("cold-read")]
    [Arguments("cold-replace")]
    public Task PublicTypeCallbacks(string kind)
    {
        var cold = kind.StartsWith("cold-", StringComparison.Ordinal);
        var extension = new ArrayExtension();
        var selected = new CallbackType(cold ? typeof(object) : typeof(int));
        extension.Type = selected;
        var sentinel = new object();
        var marker = new InvalidOperationException("array-name-marker");
        System.Collections.IList? captured = null;
        if (!cold)
        {
            extension.AddChild("sample");
        }

        ConfigureCallback(kind, selected, extension, sentinel, marker, () => captured = extension.Items);

        object? result = null;
        var error = Capture(() => result = extension.ProvideValue(null!));
        Require(
            selected.UnderlyingCalls == 1,
            "Exactly one underlying-type callback runs during conversion.");
        if (cold)
        {
            VerifyColdCallback(kind, extension, selected, captured, sentinel, result, error);
        }
        else
        {
            VerifyMismatchCallback(kind, extension, selected, marker, error);
        }

        if (kind is UnderlyingReplace or "name-mutate" or "cold-replace")
        {
            Require(
            extension.Type == typeof(string),
            "Callback Type replacement persists without rollback.");
        }

        return Task.CompletedTask;
    }

    /// <summary>The original nonempty-list callback mutates the actual copying list and does not retry.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExistingItemsMutationIsNotRetried()
    {
        var first = new object();
        var second = new object();
        var extension = new ArrayExtension();
        extension.AddChild(first);
        var selected = new CallbackType(typeof(object)) { UnderlyingCallback = () => extension.Items.Add(second) };
        extension.Type = selected;
        var error = Capture(() => extension.ProvideValue(null!));
        Require(
            error is ArgumentException { ParamName: "destinationArray" },
            "Original capacity failure is preserved.");
        Require(
            selected.UnderlyingCalls == 1 && extension.Items.Count == 2
            && ReferenceEquals(extension.Items[0], first) && ReferenceEquals(extension.Items[1], second),
            "Accepted items persist and no conversion retry occurs.");
        return Task.CompletedTask;
    }

    /// <summary>The original successful callback changes current Type without replacing the in-flight selection.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExistingItemsKeepSelectedType()
    {
        var item = new object();
        var extension = new ArrayExtension();
        extension.AddChild(item);
        var selected = new CallbackType(typeof(object)) { UnderlyingCallback = () => extension.Type = typeof(string) };
        extension.Type = selected;
        Require(
            extension.ProvideValue(null!) is object[] values && ReferenceEquals(values[0], item),
            "Captured Object type produces current in-flight array.");
        Require(
            extension.Type == typeof(string) && selected.UnderlyingCalls == 1,
            "New current Type remains installed.");
        return Task.CompletedTask;
    }

    /// <summary>Installs the same one-shot callback for the selected case.</summary>
    /// <param name="kind">The case.</param>
    /// <param name="selected">The public delegator.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="sentinel">The retained item.</param>
    /// <param name="marker">The original error.</param>
    /// <param name="capture">The stable-list observation.</param>
    private static void ConfigureCallback(string kind, CallbackType selected, ArrayExtension extension, object sentinel, Exception marker, Action capture)
    {
        Action? callback = kind switch
        {
            "name" => null,
            "name-mutate" or UnderlyingReplace or "cold-replace" => () => extension.Type = typeof(string),
            "name-throw" => () => throw marker,
            "underlying-clear" => () => extension.Type = null!,
            "cold-add" => () => extension.AddChild(sentinel),
            "cold-read" => capture,
            _ => throw new InvalidOperationException("Unreviewed callback case."),
        };
        if (kind.StartsWith("name", StringComparison.Ordinal))
        {
            selected.NameCallback = callback;
        }
        else
        {
            selected.UnderlyingCallback = callback;
        }
    }

    /// <summary>Checks the cold-list callback results without changing any assertions.</summary>
    /// <param name="kind">The case.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="selected">The public delegator.</param>
    /// <param name="captured">The observed list.</param>
    /// <param name="sentinel">The accepted item.</param>
    /// <param name="result">The actual result.</param>
    /// <param name="error">The original error.</param>
    private static void VerifyColdCallback(string kind, ArrayExtension extension, CallbackType selected, System.Collections.IList? captured, object sentinel, object? result, Exception? error)
    {
        if (kind is "cold-read" or "cold-replace")
        {
            Require(
            error is null && result is object[] { Length: 0 },
            "Selected Object type wins despite a callback changing current Type.");
            Require(
            selected.NameCalls == 0,
            "Success never formats a mismatch name.");
            Require(
            kind != "cold-read" || ReferenceEquals(captured, extension.Items),
            "Callback sees the retained stable list.");
        }
        else if (kind == "cold-add")
        {
            Require(
            error is ArgumentException { ParamName: "destinationArray", InnerException: null },
            "Copy capacity error is not a cast-error wrapper.");
            Require(
            extension.Items.Count == 1 && ReferenceEquals(extension.Items[0], sentinel),
            "Accepted callback item persists after failure.");
            Require(
            selected.NameCalls == 0,
            "Capacity error does not read Name.");
        }
    }

    /// <summary>Checks mismatch diagnostics and original exception identity.</summary>
    /// <param name="kind">The case.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="selected">The public delegator.</param>
    /// <param name="marker">The original marker.</param>
    /// <param name="error">The actual error.</param>
    private static void VerifyMismatchCallback(string kind, ArrayExtension extension, CallbackType selected, Exception marker, Exception? error)
    {
        if (kind == "underlying-clear")
        {
            Require(
            error is NullReferenceException && extension.Type is null && selected.NameCalls == 0,
            "Diagnostic uses current null Type without repair.");
        }
        else if (kind == "name-throw")
        {
            Require(
            ReferenceEquals(error, marker) && selected.NameCalls == 1,
            "Original Name exception escapes directly.");
        }
        else
        {
            var name = kind == UnderlyingReplace ? "String" : "WrappedInt32";
            Require(
            error is InvalidOperationException { InnerException: null } && error.Message ==
                $"Items in the array must be type '{name}'. One or more items cannot be cast to this type.",
            "Mismatch formats the observed current type.");
            Require(
            selected.NameCalls == (kind == UnderlyingReplace ? 0 : 1),
            "Only the selected current Name getter executes.");
        }
    }

    /// <summary>A public TypeDelegator override witnesses actual conversion and error-formatting callouts.</summary>
    /// <param name="type">The CLR element type to delegate.</param>
    private sealed class CallbackType(Type type) : TypeDelegator(type)
    {
        /// <summary>Gets or sets the one-shot public Name callback.</summary>
        public Action? NameCallback { get; set; }

        /// <summary>Gets or sets the one-shot public underlying-type callback.</summary>
        public Action? UnderlyingCallback { get; set; }

        /// <summary>Gets the actual Name getter count.</summary>
        public int NameCalls { get; private set; }

        /// <summary>Gets the actual underlying-type getter count.</summary>
        public int UnderlyingCalls { get; private set; }

        /// <inheritdoc/>
        public override string Name
        {
            get
            {
                NameCalls++;
                var callback = NameCallback;
                NameCallback = null;
                callback?.Invoke();
                return "WrappedInt32";
            }
        }

        /// <inheritdoc/>
        public override Type UnderlyingSystemType
        {
            get
            {
                UnderlyingCalls++;
                var callback = UnderlyingCallback;
                UnderlyingCallback = null;
                callback?.Invoke();
                return base.UnderlyingSystemType;
            }
        }
    }
}
