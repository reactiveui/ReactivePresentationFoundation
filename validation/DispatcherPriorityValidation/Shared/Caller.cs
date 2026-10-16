using System.ComponentModel;
using System.Windows.Threading;

namespace DispatcherNextFoundationPlan;

public static class Caller
{
    public static int Control()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var control = new System.Windows.Controls.Border();
        return dispatcher.CheckAccess() && dispatcher.Thread == Thread.CurrentThread && control.Dispatcher == dispatcher ? 31 : 0;
    }

    public static int Validate()
    {
        for (var value = 0; value <= 10; value++)
        {
            Dispatcher.ValidatePriority(priority: (DispatcherPriority)value, parameterName: "requestedPriority");
        }

        Dispatcher.ValidatePriority(priority: DispatcherPriority.Normal, parameterName: null);
        foreach (var value in new[] { int.MinValue, -2, -1, 11, int.MaxValue })
        {
            try
            {
                Dispatcher.ValidatePriority(priority: (DispatcherPriority)value, parameterName: "requestedPriority");
                return 0;
            }
            catch (InvalidEnumArgumentException error)
            {
                if (error.ParamName != "requestedPriority") return 0;
            }
        }

        return 31;
    }
}
