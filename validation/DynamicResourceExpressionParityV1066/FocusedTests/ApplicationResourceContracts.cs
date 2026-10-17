using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using PropertyMetadata = System.Windows.PropertyMetadata;

public class ApplicationResourceContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "ApplicationResourceValue", typeof(object), typeof(ApplicationResourceContracts), new PropertyMetadata("default"));

    [Test]
    public void ActivatedApplicationProvidesElementFallbackBelowLocalAndAncestorScopes()
    {
        WithApplication(application =>
        {
            var key = new object();
            application.Resources[key] = "application";
            var parent = new System.Windows.Controls.Border();
            var target = new FrameworkElement();
            parent.Child = target;
            try
            {
                target.SetResourceReference(ValueProperty, key);
                var expression = target.ReadLocalValue(ValueProperty);
                Check(Equals(target.GetValue(ValueProperty), "application"), "An element must fall back to the activated application");
                Check(Equals(target.FindResource(key), "application"), "Public element lookup must use application fallback");
                parent.Resources[key] = "ancestor";
                Check(Equals(target.GetValue(ValueProperty), "ancestor"), "Ancestor resources must precede application resources");
                target.Resources[key] = "local";
                application.Resources[key] = "changed application";
                Check(Equals(target.GetValue(ValueProperty), "local"), "Local resources must retain precedence after application mutation");
                target.Resources.Remove(key);
                Check(Equals(target.GetValue(ValueProperty), "ancestor"), "Removing a local resource must reveal the ancestor");
                parent.Resources.Remove(key);
                Check(Equals(target.GetValue(ValueProperty), "changed application"), "Removing the ancestor resource must reveal the current application value");
                target.SetCurrentValue(ValueProperty, "current");
                application.Resources[new object()] = "unrelated";
                Check(Equals(target.GetValue(ValueProperty), "current"), "An unrelated application key must preserve the current value");
                application.Resources[key] = null!;
                Check(Equals(target.GetValue(ValueProperty), "default"), "A null application resource must use property metadata default");
                Check(target.FindResource(key) is null, "Public lookup must preserve a stored application null");
                application.Resources = new ResourceDictionary { [key] = "replacement" };
                Check(Equals(target.GetValue(ValueProperty), "replacement"), "Replacing application resources must refresh element fallback");
                Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)), "Application changes must retain expression identity");
                target.SetValue(ValueProperty, "detached");
                application.Resources[key] = "after detach";
                Check(Equals(target.GetValue(ValueProperty), "detached"), "A detached element expression must stop updating");
            }
            finally
            {
                target.ClearValue(ValueProperty);
                parent.Child = null!;
            }
        });
    }

    [Test]
    public void ActivatedApplicationUpdatesOrdinaryDependencyObjectAndReplacesItsScope()
    {
        WithApplication(application =>
        {
            var key = new object();
            var target = new DependencyObject();
            application.Resources[key] = "application";
            try
            {
                var expression = new DynamicResourceExtension(key).ProvideValue(null!);
                target.SetValue(ValueProperty, expression);
                Check(Equals(target.GetValue(ValueProperty), "application"), "An ordinary dependency object must resolve activated application resources");
                target.SetCurrentValue(ValueProperty, "current");
                application.Resources[new object()] = "unrelated";
                Check(Equals(target.GetValue(ValueProperty), "current"), "Unrelated application keys must preserve an ordinary object's current value");
                application.Resources[key] = "mutation";
                Check(Equals(target.GetValue(ValueProperty), "mutation"), "A matching application mutation must retire the current value");
                application.Resources[key] = null!;
                Check(Equals(target.GetValue(ValueProperty), "default"), "A null application value must resolve to metadata default");
                application.Resources.Remove(key);
                Check(Equals(target.GetValue(ValueProperty), "default"), "A missing application key must resolve to metadata default");
                var retired = application.Resources;
                application.Resources = new ResourceDictionary { [key] = "replacement" };
                Check(Equals(target.GetValue(ValueProperty), "replacement"), "Whole application scope replacement must refresh an ordinary object");
                Check(ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)), "Scope replacement must retain expression identity");
                target.SetCurrentValue(ValueProperty, "replacement current");
                retired[key] = "retired dictionary";
                Check(Equals(target.GetValue(ValueProperty), "replacement current"), "A retired application dictionary must no longer invalidate the expression");
                application.Resources[key] = "new scope mutation";
                Check(Equals(target.GetValue(ValueProperty), "new scope mutation"), "The replacement scope must remain subscribed");
                target.ClearValue(ValueProperty);
                application.Resources[key] = "after clear";
                application.Resources = new ResourceDictionary { [key] = "after detach replacement" };
                Check(Equals(target.GetValue(ValueProperty), "default"), "A cleared expression must ignore application updates");
                Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue), "Application notifications must not recreate a cleared expression");
            }
            finally
            {
                target.ClearValue(ValueProperty);
            }
        });
    }

    private static void WithApplication(Action<Application> action)
    {
        // Match ApplicationResourceTests' isolated-domain fixture: reflection only
        // clears/restores the singleton; actual activation uses the public runtime API.
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        try
        {
            var application = new Application();
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            Check(ReferenceEquals(Application.Current, application), "Public activation must publish the constructed application");
            action(application);
        }
        finally
        {
            current.SetValue(null, previous);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
