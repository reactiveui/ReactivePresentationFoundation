using System.Windows.Markup;

[MarkupExtensionReturnType(typeof(string))]
public struct InvalidTarget;

[MarkupExtensionReturnType(typeof(string))]
[MarkupExtensionReturnType(typeof(int))]
public sealed class DuplicateAttribute;
