using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace DispatcherObjectContracts;

public static class Caller
{
    public static int Run()
    {
        var derived = new Derived();
        var application = new Application();
        var element = new FrameworkElement();
        derived.DemandOwner();
        application.VerifyAccess();
        element.VerifyAccess();
        return derived.HasOwnerAccess() && application.CheckAccess() && element.CheckAccess() &&
            ReferenceEquals(derived.Owner, ForwardApplication(application).Dispatcher) &&
            ReferenceEquals(derived.Owner, RequireOwner(element).Dispatcher) ? 31 : 0;
    }

    public static DispatcherObject ForwardApplication(Application application) => application;

    public static DispatcherObject RequireOwner<T>(T value) where T : DispatcherObject => value;

    public static int CanonicalMetadata()
    {
        if (Run() != 31) return 0;
        var type = typeof(DispatcherObject);
        var property = type.GetProperty(nameof(DispatcherObject.Dispatcher));
        var check = type.GetMethod(nameof(DispatcherObject.CheckAccess), Type.EmptyTypes);
        var verify = type.GetMethod(nameof(DispatcherObject.VerifyAccess), Type.EmptyTypes);
        if (property is null || check is null || verify is null) return 0;
        return property.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Advanced &&
            check.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never &&
            verify.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never &&
            new NullabilityInfoContext().Create(property).ReadState == NullabilityState.Unknown ? 31 : 0;
    }

    private sealed class Derived : DispatcherObject
    {
        public Derived() : base() { }

        public Dispatcher Owner => Dispatcher;

        public bool HasOwnerAccess() => CheckAccess();

        public void DemandOwner() => VerifyAccess();
    }
}
