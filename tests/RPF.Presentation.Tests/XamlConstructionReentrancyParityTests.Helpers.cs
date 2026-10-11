// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Provides shared assertions and writer setup for construction reentrancy checks.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Checks the event-argument constructor's null rejection only when a handler is configured.</summary>
    /// <param name="writer">The writer whose custom invoker returns null on this attempt.</param>
    /// <param name="member">The ordinary member or name directive triggering construction.</param>
    /// <param name="hooks">Whether initialization callbacks are configured.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNullInvokerMemberStart(XamlObjectWriter writer, XamlMember member, bool hooks)
    {
        if (!hooks)
        {
            writer.WriteStartMember(member);
            return;
        }

        var exception = await Assert.That(() => writer.WriteStartMember(member)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("instance");
    }

    /// <summary>Checks callback counts and identities after a null-returning invoker succeeds on retry.</summary>
    /// <param name="afterBegin">The completed after-begin callbacks.</param>
    /// <param name="before">The completed before-properties callbacks.</param>
    /// <param name="after">The completed after-properties callbacks.</param>
    /// <param name="afterEnd">The completed after-end callbacks.</param>
    /// <param name="instance">The nonnull value returned on the second attempt.</param>
    /// <param name="hooks">Whether callbacks were configured.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertCompletedInvokerHooks(List<object?> afterBegin, List<object?> before, List<object?> after, List<object?> afterEnd, object instance, bool hooks)
    {
        var expectedCount = hooks ? 1 : 0;
        await Assert.That(afterBegin.Count).IsEqualTo(expectedCount);
        await Assert.That(before.Count).IsEqualTo(expectedCount);
        await Assert.That(after.Count).IsEqualTo(expectedCount);
        await Assert.That(afterEnd.Count).IsEqualTo(expectedCount);
        if (!hooks)
        {
            return;
        }

        await Assert.That(afterBegin[0]).IsSameReferenceAs(instance);
        await Assert.That(before[0]).IsSameReferenceAs(instance);
        await Assert.That(after[0]).IsSameReferenceAs(instance);
        await Assert.That(afterEnd[0]).IsSameReferenceAs(instance);
    }

    /// <summary>Configures the callback that runs before a rejected factory result is returned.</summary>
    /// <param name="context">The scenario containing the factory.</param>
    /// <param name="clear">Whether to clear the writer.</param>
    /// <param name="replacement">Whether to start a replacement matching the rejected return type.</param>
    /// <param name="onCall">The observation of each factory invocation.</param>
    private static void ConfigureInvalidFactoryReentry(ConstructionContext context, bool clear, bool replacement, Action onCall)
    {
        var replacementType = context.Writer.SchemaContext.GetXamlType(typeof(RejectedFactoryResult));
        context.OnFactoryReturn = () =>
        {
            onCall();
            if (clear)
            {
                context.Writer.Clear();
            }

            if (!replacement)
            {
                return;
            }

            context.Writer.WriteStartObject(replacementType);
        };
    }

    /// <summary>Checks the source-defined errors thrown before qualified factory invocation.</summary>
    /// <param name="exception">The resolution error.</param>
    /// <param name="hidden">Whether the owner exists but is inaccessible.</param>
    /// <param name="prefix">The requested namespace prefix.</param>
    /// <param name="ownerName">The requested owner type name.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertQualifiedOwnerResolutionDiagnostic(XamlException exception, bool hidden, string prefix, string ownerName)
    {
        if (!hidden)
        {
            await Assert.That(exception).IsTypeOf<XamlParseException>();
            await Assert.That(exception.Message).IsEqualTo($"Prefix '{prefix}' does not map to a namespace.");
            return;
        }

        await Assert.That(exception).IsTypeOf<XamlObjectWriterException>();
        await Assert.That(exception.Message).Contains("Cannot resolve type");
        await Assert.That(exception.Message).Contains(ownerName);
        await Assert.That(exception.Message).Contains($"for method '{FactoryName}'.");
    }

    /// <summary>Uses the settings contract's runtime property type to configure the official permission asset.</summary>
    /// <returns>The settings configuration granting access to the internal owner's assembly.</returns>
    private static async Task<Action<XamlObjectWriterSettings>> CreateAssemblyAccessConfiguration()
    {
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var permissionType = property!.PropertyType;
        await Assert.That(permissionType.FullName).IsEqualTo("System.Xaml.Permissions.XamlAccessLevel");
        var method = permissionType.GetMethod("AssemblyAccessTo", [typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(XamlConstructionReentrancyParityHiddenFactoryOwner).Assembly]);
        await Assert.That(permission).IsNotNull();
        await Assert.That(permission!.GetType()).IsSameReferenceAs(permissionType);
        return settings => property.SetValue(settings, permission);
    }

    /// <summary>Checks source-defined factory-return errors without an invocation wrapper.</summary>
    /// <param name="context">The scenario containing the rejected result.</param>
    /// <param name="exception">The writer error emitted before initialization.</param>
    /// <param name="returnsNull">Whether the factory returned null.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRejectedFactoryDiagnostic(ConstructionContext context, XamlObjectWriterException exception, bool returnsNull)
    {
        if (returnsNull)
        {
            await Assert.That(exception.Message).Contains($"The factory method '{typeof(ConstructionRoot)}.{context.FactoryMethod}'");
            await Assert.That(exception.Message).Contains("returned null.");
            await Assert.That(context.RejectedResult).IsNull();
            return;
        }

        await Assert.That(exception.Message).Contains("is not assignable from the type");
        await Assert.That(exception.Message).Contains(context.RootType.Name);
        await Assert.That(exception.Message).Contains(nameof(RejectedFactoryResult));
        await Assert.That(context.RejectedResult).IsNotNull();
        await Assert.That(string.Join(",", context.RejectedResult!.Events)).IsEqualTo(ConstructorEvent);
    }

    /// <summary>Checks the partially opened member and duplicate bookkeeping left by a late directive.</summary>
    /// <param name="context">The writer containing the rejected directive.</param>
    /// <param name="directive">The rejected text construction directive.</param>
    /// <returns>Whether value-less EndMember can close the member and complete the original instance.</returns>
    private static async Task<bool> AssertLateDirectiveEndMemberState(ConstructionContext context, XamlDirective directive)
    {
        if (directive == XamlLanguage.Arguments)
        {
            await Assert.That(() => context.Writer.WriteEndMember()).Throws<NullReferenceException>();
            return false;
        }

        if (directive == XamlLanguage.PositionalParameters)
        {
            await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlInternalException>();
            return false;
        }

        context.Writer.WriteEndMember();
        await Assert.That(() => context.Writer.WriteStartMember(directive)).Throws<XamlDuplicateMemberException>();
        context.Writer.WriteEndMember();
        context.Writer.WriteEndObject();
        return true;
    }

    /// <summary>Checks that validation against the original type left the live replacement unassigned.</summary>
    /// <param name="context">The scenario whose factory started a replacement scope.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertReplacementWasNotAssignedRejectedReturn(ConstructionContext context)
    {
        context.Writer.WriteEndObject();
        var freshReplacement = (RejectedFactoryResult)context.Writer.Result;
        await Assert.That(freshReplacement).IsNotSameReferenceAs(context.RejectedResult);
        await Assert.That(string.Join(",", freshReplacement.Events)).IsEqualTo(InitializedRootEvents);
    }

    /// <summary>Checks that each ordinary construction hook received the original object.</summary>
    /// <param name="context">The captured construction callbacks.</param>
    /// <param name="root">The object returned by construction.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHooksHaveIdentity(ConstructionContext context, ConstructionRoot root)
    {
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.Before.Count).IsEqualTo(1);
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before[0]).IsSameReferenceAs(root);
        await Assert.That(context.After[0]).IsSameReferenceAs(root);
        await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(root);
    }

    /// <summary>Clears the node stream once or twice.</summary>
    /// <param name="writer">The writer being reentered.</param>
    /// <param name="twice">Whether to clear the replacement scope again.</param>
    private static void Clear(XamlObjectWriter writer, bool twice)
    {
        writer.Clear();
        if (!twice)
        {
            return;
        }

        writer.Clear();
    }

    /// <summary>Assigns the label member after construction.</summary>
    /// <param name="writer">The writer being exercised.</param>
    /// <param name="type">The current root type.</param>
    private static void WriteLabel(XamlObjectWriter writer, XamlType type)
    {
        writer.WriteStartMember(type.GetMember(nameof(ConstructionRoot.Label)));
        writer.WriteValue(AssignedLabel);
        writer.WriteEndMember();
    }
}
