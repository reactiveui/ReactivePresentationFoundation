// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
namespace System.Windows.Diagnostics;
#nullable disable annotations
[DebuggerDisplay("{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}")]
public class XamlSourceInfo
{
 public System.Uri SourceUri { get; private set; }
 public int LineNumber { get; private set; }
 public int LinePosition { get; private set; }
 public XamlSourceInfo(System.Uri sourceUri, int lineNumber, int linePosition) { SourceUri=sourceUri; LineNumber=lineNumber; LinePosition=linePosition; }
}
#nullable restore annotations
