// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Presents the content of the templated control from the first measure.</content>
public partial class ContentPresenter
{
    /// <summary>
    /// Measures the presented content. A presenter nested in a template part, such as the border of a button template, takes the content
    /// of its templated control here when the template application has not given it yet, so that the first measure includes the content.
    /// </summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (!_ownerInitialized && RawTemplatedParent is Control owner)
        {
            SetTemplateOwner(owner);
        }

        return base.MeasureOverride(constraint);
    }
}
