using System;
using System.Windows.Markup;

namespace StaticAdmission;

public static class Caller
{
    public static object Control() => new ExistingExtension().ProvideValue(serviceProvider: new Services());

    public static object Missing()
    {
        var extension = new StaticExtension(member: nameof(Members.Marker)) { MemberType = typeof(Members) };
        extension.Member = extension.Member;
        extension.MemberType = extension.MemberType;
        MarkupExtension upcast = extension;
        return ReferenceEquals(upcast.ProvideValue(serviceProvider: new Services()), Members.Marker) ? 31 : -1;
    }

    public static class Members
    {
        public static readonly object Marker = new object();
    }

    private sealed class ExistingExtension : MarkupExtension
    {
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var resolver = (IXamlTypeResolver)serviceProvider.GetService(typeof(IXamlTypeResolver))!;
            return resolver.Resolve("probe:Members") == typeof(Members) ? 31 : -1;
        }
    }

    private sealed class Services : IServiceProvider, IXamlTypeResolver
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        public Type Resolve(string qualifiedTypeName) => typeof(Members);
    }
}
