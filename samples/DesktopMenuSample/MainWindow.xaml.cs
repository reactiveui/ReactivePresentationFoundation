namespace DesktopMenuSample;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow() => InitializeComponent();

    private void OnNewDashboard(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "New dashboard";

    private void OnOpenSensors(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "Factory sensors";

    private void OnOpenEnergy(object sender, System.Windows.RoutedEventArgs e) => Status.Text = "Energy trends";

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

}
