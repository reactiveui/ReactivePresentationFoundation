// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Windows.Baml2006;
using System.Windows.Data;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Contains journaled-property handling for a WPF XAML loader session.</summary>
internal sealed partial class WpfXamlLoaderState
{
    /// <summary>Whether journaled dependency properties should be skipped.</summary>
    private readonly bool _skipJournaledProperties;

    /// <summary>Starts skipping a journaled property when the active member qualifies.</summary>
    private void TrySkipJournaledProperty()
    {
        if (!ShouldSkipJournaledProperty())
        {
            return;
        }

        SkipJournaledPropertySubtree();
    }

    /// <summary>Determines whether the active dependency property is journaled on its actual target type.</summary>
    /// <returns>True when the active property has journal metadata and skipping is enabled.</returns>
    private bool ShouldSkipJournaledProperty()
    {
        if (!_skipJournaledProperties || CurrentFrame.Property.IsDirective || CurrentFrame.Property is not WpfXamlMember member)
        {
            return false;
        }

        DependencyProperty dependencyProperty = member.DependencyProperty;
        if (dependencyProperty is null)
        {
            return false;
        }

        FrameworkPropertyMetadata metadata = dependencyProperty.GetMetadata(CurrentFrame.Type.UnderlyingType) as FrameworkPropertyMetadata;
        return metadata is { Journal: true };
    }

    /// <summary>Consumes the active journaled member until its matching end or a preserved resource value.</summary>
    private void SkipJournaledPropertySubtree()
    {
        int memberDepth = 1;
        while (Reader.Read())
        {
            if (ProcessSkippedJournalNode(ref memberDepth))
            {
                return;
            }
        }

        System.Diagnostics.Debug.Assert(memberDepth == 0, "Mismatch StartMember/EndMember");
    }

    /// <summary>Processes one node while consuming a journaled property subtree.</summary>
    /// <param name="memberDepth">The current nested member depth.</param>
    /// <returns>True when the subtree is complete or its preserved object should resume normal reading.</returns>
    private bool ProcessSkippedJournalNode(ref int memberDepth)
    {
        if (Reader.NodeType == XamlNodeType.StartMember)
        {
            memberDepth++;
            return false;
        }

        if (Reader.NodeType == XamlNodeType.StartObject)
        {
            return TryResumeJournalObject(memberDepth);
        }

        if (Reader.NodeType == XamlNodeType.EndMember)
        {
            memberDepth--;
            return TryEndJournalMember(memberDepth);
        }

        if (Reader.NodeType != XamlNodeType.Value || Reader.Value is not DynamicResourceExtension)
        {
            return false;
        }

        WriteValue();
        return false;
    }

    /// <summary>Resumes ordinary object processing for a preserved journal expression.</summary>
    /// <param name="memberDepth">The current nested member depth.</param>
    /// <returns>Whether the current object was forwarded to the writer.</returns>
    private bool TryResumeJournalObject(int memberDepth)
    {
        if (memberDepth != 1 || !IsPreservedJournalObject())
        {
            return false;
        }

        WriteStartObject();
        return true;
    }

    /// <summary>Completes an ignored journal member without assigning its value.</summary>
    /// <param name="memberDepth">The remaining nested member depth.</param>
    /// <returns>Whether the ignored member has ended.</returns>
    private bool TryEndJournalMember(int memberDepth)
    {
        if (memberDepth != 0)
        {
            return false;
        }

        Writer.WriteNode(Reader);
        CurrentFrame.Property = null;
        return true;
    }

    /// <summary>Determines whether the current object represents a binding or dynamic resource value.</summary>
    /// <returns>True when the object can be assigned to either preserved value type.</returns>
    private bool IsPreservedJournalObject()
    {
        XamlType xamlType = Reader.Type;
        XamlType bindingBaseType = xamlType.SchemaContext.GetXamlType(typeof(BindingBase));
        XamlType dynamicResourceType = xamlType.SchemaContext.GetXamlType(typeof(DynamicResourceExtension));
        return xamlType.CanAssignTo(bindingBaseType) || xamlType.CanAssignTo(dynamicResourceType);
    }
}
