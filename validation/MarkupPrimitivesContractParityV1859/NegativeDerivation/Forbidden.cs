using System.Windows.Markup.Primitives;
// Each implicit constructor must fail because the canonical base constructor is internal.
public abstract class ForbiddenObject : MarkupObject { }
public abstract class ForbiddenProperty : MarkupProperty { }
