using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

public static class CurrentChangingCalls
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Control() => new DependencyObject().Dispatcher.CheckAccess() ? 31 : 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Defaults()
    {
        var value = new CurrentChangingEventArgs();
        return value.IsCancelable && !value.Cancel && !typeof(CurrentChangingEventArgs).IsSealed ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Cancelable()
    {
        var value = new CurrentChangingEventArgs(isCancelable: true);
        value.Cancel = true;
        if (!value.Cancel) return 0;
        value.Cancel = false;
        return !value.Cancel && value.IsCancelable ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int NonCancelableTrue()
    {
        var value = new CurrentChangingEventArgs(isCancelable: false);
        try { value.Cancel = true; return 0; }
        catch (InvalidOperationException) { return !value.Cancel && !value.IsCancelable ? 31 : 0; }
    }

    // Observation only: 31 means accepted false; 17 means InvalidOperationException.
    // Public XML does not distinguish these cases; no native outcome is certified.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int NonCancelableFalseProbe()
    {
        var value = new CurrentChangingEventArgs(isCancelable: false);
        try { value.Cancel = false; return !value.Cancel && !value.IsCancelable ? 31 : 0; }
        catch (InvalidOperationException) { return !value.Cancel && !value.IsCancelable ? 17 : 0; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int DelegateContract()
    {
        object? forwardedSender = null;
        CurrentChangingEventArgs? forwardedArgs = null;
        var observedNull = false;
        CurrentChangingEventHandler handler = (sender, e) => observedNull = sender is null && e is null;
        handler(sender: forwardedSender, e: forwardedArgs);
        var value = new CurrentChangingEventArgs();
        var source = new object();
        var observedIdentity = false;
        handler = (sender, e) => { observedIdentity = ReferenceEquals(sender, source) && ReferenceEquals(e, value); e.Cancel = true; };
        handler(sender: source, e: value);
        return observedNull && observedIdentity && value.Cancel ? 31 : 0;
    }
}
