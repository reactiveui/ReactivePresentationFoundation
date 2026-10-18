using System.Windows.Markup;

#nullable disable annotations
#pragma warning disable CS0618 // Exercise the exact SDK's obsolete contract.

public static class ReceiveMarkupExtensionContractReferenceCallerV1857
{
    public static void VerifyAll()
    {
        var receiver = new Receiver();
        IReceiveMarkupExtension contract = receiver;
        var extension = new Extension();
        var services = new Services();
        contract.ReceiveMarkupExtension("Value", extension, services);
        Require(receiver.Calls == 1 && receiver.Property == "Value"
            && ReferenceEquals(receiver.Extension, extension) && ReferenceEquals(receiver.Services, services),
            "SDK-compiled interface dispatch must preserve all three caller arguments");
        contract.ReceiveMarkupExtension(null, null, null);
        Require(receiver.Calls == 2 && receiver.Property is null && receiver.Extension is null && receiver.Services is null,
            "Oblivious contract permits an implementation to receive null arguments");
        Require(extension.Calls == 0 && services.Calls == 0, "Consumer dispatch must not invoke markup or service-provider behavior");
        Console.WriteLine("PASS genuine SDK-compiled IReceiveMarkupExtension explicit consumer dispatch and null argument forwarding.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Receiver : IReceiveMarkupExtension
    {
        internal int Calls;
        internal string Property;
        internal MarkupExtension Extension;
        internal IServiceProvider Services;
#if !OMIT_RECEIVE_MARKUP_EXTENSION
        void IReceiveMarkupExtension.ReceiveMarkupExtension(string property, MarkupExtension markupExtension, IServiceProvider serviceProvider)
        {
            Calls++;
            Property = property;
            Extension = markupExtension;
            Services = serviceProvider;
        }
#endif
    }

    private sealed class Extension : MarkupExtension
    {
        internal int Calls;
        public override object ProvideValue(IServiceProvider serviceProvider) { Calls++; return this; }
    }

    private sealed class Services : IServiceProvider
    {
        internal int Calls;
        public object GetService(Type serviceType) { Calls++; return null; }
    }
}

#pragma warning restore CS0618
#nullable restore annotations
