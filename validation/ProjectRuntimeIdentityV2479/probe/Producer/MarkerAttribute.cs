namespace IdentityProbe;
[AttributeUsage(AttributeTargets.Class)]
public sealed class MarkerAttribute : Attribute { public string Value => "canonical"; }
