// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies actual content name-service calls without introducing another registration table.</summary>
[NotInParallel]
public sealed partial class FrameworkContentElementNameServiceTests
{
    /// <summary>The ordinary registration name.</summary>
    private const string ValueName = "value";

    /// <summary>The nested registration used to distinguish old and new scope authority.</summary>
    private const string NestedName = "nested";

    /// <summary>The public lookup operation identifier used by shared fixtures.</summary>
    private const int FindOperation = 0;

    /// <summary>The public registration operation identifier used by shared fixtures.</summary>
    private const int RegisterOperation = 1;

    /// <summary>The public removal operation identifier used by shared fixtures.</summary>
    private const int UnregisterOperation = 2;

    /// <summary>Base and ordinary derived content use the actual attached scope for all three methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseAndDerivedCallsUseOneExplicitScope()
    {
        FrameworkContentElement target = new Paragraph();
        var derived = new InheritedContent();
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(target, scope);
        NameScope.SetNameScope(derived, scope);
        target.RegisterName(ValueName, expected);
        var found = target.FindName(ValueName);
        var inherited = derived.Resolve(ValueName);
        derived.UnregisterName(ValueName);
        var removed = target.FindName(ValueName);
        await Assert.That(ReferenceEquals(found, expected)).IsTrue();
        await Assert.That(ReferenceEquals(inherited, expected)).IsTrue();
        await Assert.That(removed).IsNull();
    }

    /// <summary>A nearer nonnull scope is authoritative even when its name is missing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearestScopeMissAndMutationsDoNotLeakIntoOuterScope()
    {
        var target = new Run();
        var paragraph = new Paragraph(target);
        var host = new ContentControl { Content = paragraph };
        var outer = new NameScope();
        var inner = new NameScope();
        var outerValue = new object();
        var innerValue = new object();
        NameScope.SetNameScope(host, outer);
        NameScope.SetNameScope(paragraph, inner);
        outer.RegisterName(ValueName, outerValue);
        var missed = target.FindName(ValueName);
        target.RegisterName(ValueName, innerValue);
        var found = target.FindName(ValueName);
        target.UnregisterName(ValueName);
        var innerAfter = inner.FindName(ValueName);
        var outerAfter = outer.FindName(ValueName);
        await Assert.That(missed).IsNull();
        await Assert.That(ReferenceEquals(found, innerValue)).IsTrue();
        await Assert.That(innerAfter).IsNull();
        await Assert.That(ReferenceEquals(outerAfter, outerValue)).IsTrue();
    }

    /// <summary>Each public lookup observes current attachment and document ownership without cached parents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReparentDetachAndAttachmentReplacementUseCurrentScope()
    {
        var target = new Run();
        var paragraph = new Paragraph(target);
        var first = new FlowDocument(paragraph);
        var second = new FlowDocument();
        var firstScope = new NameScope();
        var secondScope = new NameScope();
        var replacement = new NameScope();
        var firstValue = new object();
        var secondValue = new object();
        var replacementValue = new object();
        firstScope.RegisterName(ValueName, firstValue);
        secondScope.RegisterName(ValueName, secondValue);
        replacement.RegisterName(ValueName, replacementValue);
        NameScope.SetNameScope(first, firstScope);
        NameScope.SetNameScope(second, secondScope);
        var before = target.FindName(ValueName);
        _ = first.Blocks.Remove(paragraph);
        var detached = target.FindName(ValueName);
        var detachedWrite = Capture(() => target.RegisterName(ValueName, firstValue));
        second.Blocks.Add(paragraph);
        var reparented = target.FindName(ValueName);
        NameScope.SetNameScope(second, replacement);
        var replaced = target.FindName(ValueName);
        target.UnregisterName(ValueName);
        var replacementRemoved = replacement.FindName(ValueName);
        var oldScopeUnchanged = secondScope.FindName(ValueName);
        await Assert.That(ReferenceEquals(before, firstValue)).IsTrue();
        await Assert.That(detached).IsNull();
        await Assert.That(detachedWrite is InvalidOperationException).IsTrue();
        await Assert.That(ReferenceEquals(reparented, secondValue)).IsTrue();
        await Assert.That(ReferenceEquals(replaced, replacementValue)).IsTrue();
        await Assert.That(replacementRemoved).IsNull();
        await Assert.That(ReferenceEquals(oldScopeUnchanged, secondValue)).IsTrue();
    }

    /// <summary>The editor supplies the logical name-scope ancestry until a nearer document scope is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorLogicalParentSuppliesNameScope()
    {
        var target = new Paragraph();
        var document = new FlowDocument(target);
        var editor = new RichTextBox { Document = document };
        var editorScope = new NameScope();
        var expected = new object();
        editorScope.RegisterName(ValueName, expected);
        NameScope.SetNameScope(editor, editorScope);
        var inherited = target.FindName(ValueName);
        var documentScope = new NameScope();
        documentScope.RegisterName(ValueName, expected);
        NameScope.SetNameScope(document, documentScope);
        var explicitResult = target.FindName(ValueName);
        await Assert.That(inherited).IsSameReferenceAs(expected);
        await Assert.That(ReferenceEquals(explicitResult, expected)).IsTrue();
    }

    /// <summary>Names on content or visual owners do not replace explicit registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamePropertiesDoNotCreateAnImplicitScopeOrRegistration()
    {
        var target = new Run { Name = ValueName };
        var paragraph = new Paragraph(target) { Name = ValueName };
        var host = new ContentControl { Name = ValueName, Content = paragraph };
        var withoutScope = target.FindName(ValueName);
        var scope = new NameScope();
        NameScope.SetNameScope(host, scope);
        var withoutRegistration = target.FindName(ValueName);
        var expected = new object();
        target.RegisterName(ValueName, expected);
        target.Name = string.Empty;
        var explicitResult = target.FindName(ValueName);
        await Assert.That(withoutScope).IsNull();
        await Assert.That(withoutRegistration).IsNull();
        await Assert.That(ReferenceEquals(explicitResult, expected)).IsTrue();
    }

    /// <summary>Absent scopes follow the explicit read/mutation policy before a scope can validate arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoScopeReturnsNullForReadAndRejectsBothMutations()
    {
        var target = new Paragraph();
        var found = target.FindName(null);
        var register = Capture(() => target.RegisterName(null, null));
        var remove = Capture(() => target.UnregisterName(null));
        await Assert.That(found).IsNull();
        await Assert.That(register is InvalidOperationException).IsTrue();
        await Assert.That(remove is InvalidOperationException).IsTrue();
    }

    /// <summary>A custom scope receives the exact nullable inputs rather than wrapper validation or substitution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomScopeReceivesNullableArgumentsUnchanged()
    {
        var target = new Paragraph();
        var expected = new object();
        var foundNullName = false;
        var registeredNulls = false;
        var removedNullName = false;
        var scope = new ControlledScope
        {
            Find = name =>
            {
                foundNullName = name is null;
                return expected;
            },
            Register = (name, value) => registeredNulls = name is null && value is null,
            Unregister = name => removedNullName = name is null,
        };
        NameScope.SetNameScope(target, scope);
        object found = target.FindName(null);
        target.RegisterName(null, null);
        target.UnregisterName(null);
        await Assert.That(ReferenceEquals(found, expected)).IsTrue();
        await Assert.That(foundNullName && registeredNulls && removedNullName).IsTrue();
    }

    /// <summary>Each operation preserves the chosen custom scope's original exception identity.</summary>
    /// <param name="operation">The public operation to invoke.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FindOperation)]
    [Arguments(RegisterOperation)]
    [Arguments(UnregisterOperation)]
    public async Task ScopeErrorIsNotConvertedOrRetried(int operation)
    {
        var target = new Paragraph();
        var expected = new InvalidOperationException("Original name-scope callback failure.");
        var calls = 0;
        var scope = new ControlledScope
        {
            Find = _ =>
            {
                calls++;
                throw expected;
            },
            Register = (_, _) =>
            {
                calls++;
                throw expected;
            },
            Unregister = _ =>
            {
                calls++;
                throw expected;
            },
        };
        NameScope.SetNameScope(target, scope);
        var failure = Capture(() => InvokeNameOperation(target, operation));
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }
}
