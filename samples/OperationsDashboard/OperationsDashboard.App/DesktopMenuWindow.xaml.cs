using System.Windows.Input;

namespace OperationsDashboard.App;

public partial class DesktopMenuWindow : System.Windows.Window
{
    private readonly DashboardCommand _openDashboardCommand;

    private bool _dashboardCommandEnabled = true;

    private int _dashboardCommandExecutions;

    public DesktopMenuWindow()
    {
        _openDashboardCommand = new DashboardCommand(ExecuteDashboardCommand, CanExecuteDashboardCommand);
        InitializeComponent();
        DataContext = this;
        Loaded += (_, _) => UpdateCommandDiagnostics();
    }

    public ICommand OpenDashboardCommand => _openDashboardCommand;

    private void OnNewDashboard(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "New dashboard";

    private void OnOpenEnergy(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "Energy trends";

    private bool CanExecuteDashboardCommand(object? parameter) =>
        _dashboardCommandEnabled && parameter is string route && (route.StartsWith("menu:", StringComparison.Ordinal) || route.StartsWith("button:", StringComparison.Ordinal));

    private void ExecuteDashboardCommand(object? parameter)
    {
        _dashboardCommandExecutions++;
        Status.Text = $"Command executed: {parameter}";
        UpdateCommandDiagnostics();
    }

    private void OnToggleDashboardCommand(object sender, System.Windows.RoutedEventArgs e)
    {
        _dashboardCommandEnabled = AllowDashboardCommand.IsChecked == true;
        _openDashboardCommand.RaiseCanExecuteChanged();
        Status.Text = _dashboardCommandEnabled ? "Shared command enabled" : "Shared command disabled";
        UpdateCommandDiagnostics();
    }

    private void OnToggleStatus(object sender, System.Windows.RoutedEventArgs e) => Status.Visibility =
        ((System.Windows.Controls.MenuItem)sender).IsChecked ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;

    private void OnResetStatus(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "Ready";

    private void OnLightTheme(object sender, System.Windows.RoutedEventArgs e) => SelectTheme(dark: false);

    private void OnDarkTheme(object sender, System.Windows.RoutedEventArgs e) => SelectTheme(dark: true);

    private void SelectTheme(bool dark)
    {
        LightTheme.IsChecked = !dark;
        DarkTheme.IsChecked = dark;
        Status.Text = dark ? "Dark theme" : "Light theme";
    }

    private void UpdateCommandDiagnostics() => CommandDiagnostics.Text =
        $"Shared instance: {ReferenceEquals(OpenSensorsCommandItem.Command, OpenDashboardButton.Command)} | " +
        $"Menu context: {ReferenceEquals(OpenSensorsCommandItem.DataContext, this)} | " +
        $"Menu enabled: {OpenSensorsCommandItem.IsEnabled} | Button enabled: {OpenDashboardButton.IsEnabled} | " +
        $"Executions: {_dashboardCommandExecutions}";

    private sealed class DashboardCommand(Action<object?> execute, Func<object?, bool> canExecute) : ICommand
    {
        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => canExecute(parameter);

        public void Execute(object? parameter) => execute(parameter);

        internal void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

}
