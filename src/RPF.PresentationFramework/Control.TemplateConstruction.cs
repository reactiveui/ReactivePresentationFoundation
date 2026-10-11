// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Admits canonical template roots while their initialization phases are active.</summary>
public partial class Control
{
    /// <summary>Constructs a root while retaining only the original failure if provisional admission is abandoned.</summary>
    /// <param name="template">The definition being constructed.</param>
    /// <param name="contentVersion">Its captured definition revision.</param>
    /// <param name="version">The owner's captured request revision.</param>
    /// <param name="initializedNodes">The nodes assigned by this construction.</param>
    /// <returns>The fresh definition root.</returns>
    private FrameworkElement? ConstructTemplateRoot(ControlTemplate template, ulong contentVersion, ulong version, List<FrameworkElement> initializedNodes)
    {
        try
        {
            var root = template.CreateContent(this, instance =>
                InitializeTemplateNode(instance, template, contentVersion, version, initializedNodes));
            if (initializedNodes.Count > 0 && IsCurrentTemplateRoot(initializedNodes[0], version) && !ReferenceEquals(root, initializedNodes[0]))
            {
                throw new InvalidOperationException("A compiled template factory must return the root it initialized.");
            }

            return root;
        }
        catch (Exception exception)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            ReleaseFailedTemplateConstruction(version, initializedNodes, ref failure);
            failure?.Throw();
            throw;
        }
    }

    /// <summary>Attaches a fresh root before properties or initialized callbacks can observe it.</summary>
    /// <param name="root">The pending template root.</param>
    /// <param name="version">The captured request revision.</param>
    /// <returns>Whether this request still owns the attached root.</returns>
    private bool AdmitTemplateRoot(FrameworkElement root, ulong version)
    {
        if (IsCurrentTemplateRoot(root, version) && ReferenceEquals(root.ParentVisual, this))
        {
            return true;
        }

        ValidateTemplateRoot(root);
        _templateRootVersion = version;
        _templateRoot = root;
        if (!TryCommitTemplateRoot(root, version, out var notification))
        {
            return false;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        CaptureInitializationFailure(notification, ref failure);
        failure?.Throw();
        return IsCurrentTemplateRoot(root, version);
    }

    /// <summary>Retires only this failed construction without detaching a callback's newer replacement.</summary>
    /// <param name="version">The failed request revision.</param>
    /// <param name="initializedNodes">The nodes constructed by that request.</param>
    /// <param name="failure">The first original construction error.</param>
    private void ReleaseFailedTemplateConstruction(
        ulong version,
        List<FrameworkElement> initializedNodes,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (initializedNodes.Count == 0 || !IsCurrentTemplateRoot(initializedNodes[0], version))
        {
            return;
        }

        try
        {
            RetireTemplateRoot();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
