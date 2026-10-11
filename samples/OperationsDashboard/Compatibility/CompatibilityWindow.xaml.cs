namespace CompatibilityApp;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private int _modelRevision;
    private int _editorWrites;
    private int _actionRequests;
    private int _reparentCount;
    private bool _actionInLeft = true;
    private bool _routedSenderMatched;
    private string _primaryValue = "42";
    private string _secondaryValue = "7";
    private string _operatorName = "Ada Lovelace";

    public MainWindow()
    {
        InitializeComponent();
        CardsRegion.AddHandler(
            CompatibilityControls.ActionCard.ActionRequestedEvent,
            new System.Windows.RoutedEventHandler(OnActionRequested));
        DataContext = this;
        Loaded += OnLoaded;
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public string PrimaryTitle => "Portable throughput";

    public string PrimaryValue
    {
        get => _primaryValue;
        private set
        {
            _primaryValue = value;
            OnPropertyChanged(nameof(PrimaryValue));
        }
    }

    public string PrimaryUnit => "ops/s";

    public string SecondaryTitle => "Queued work";

    public string SecondaryValue
    {
        get => _secondaryValue;
        private set
        {
            _secondaryValue = value;
            OnPropertyChanged(nameof(SecondaryValue));
        }
    }

    public string SecondaryUnit => "items";

    public string OperatorName
    {
        get => _operatorName;
        set
        {
            _operatorName = value;
            OnPropertyChanged(nameof(OperatorName));
        }
    }

    public string ActionTitle => "Portable command";

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        ActionProbe.RequestAction();
        ReportSettled("Initial composition");
    }

    private void OnUpdateModel(object sender, System.Windows.RoutedEventArgs e)
    {
        _modelRevision++;
        PrimaryValue = (42 + _modelRevision).ToString(System.Globalization.CultureInfo.InvariantCulture);
        SecondaryValue = (7 + (_modelRevision * 2)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        OperatorName = $"Model revision {_modelRevision}";
        ReportSettled("Public property update");
    }

    private void OnEditThroughControl(object sender, System.Windows.RoutedEventArgs e)
    {
        _editorWrites++;
        OperatorEditor.ReplaceEditorText($"Inner edit {_editorWrites}");
        ReportSettled("Two-way inner edit");
    }

    private void OnRaiseAction(object sender, System.Windows.RoutedEventArgs e) => ActionProbe.RequestAction();

    private void OnReparentAction(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_actionInLeft)
        {
            LeftActionHost.Child = null;
            RightActionHost.Child = ActionProbe;
        }
        else
        {
            RightActionHost.Child = null;
            LeftActionHost.Child = ActionProbe;
        }

        _actionInLeft = !_actionInLeft;
        _reparentCount++;
        ReportSettled("Live reparent");
    }

    private void OnActionRequested(object sender, System.Windows.RoutedEventArgs e)
    {
        _actionRequests++;
        _routedSenderMatched |= ReferenceEquals(sender, CardsRegion) && ReferenceEquals(e.OriginalSource, ActionProbe);
        UpdateParityStatus("Bubbling routed action");
    }

    private void ReportSettled(string operation) =>
        _ = Dispatcher.BeginInvoke(
            (System.Action)(() => UpdateParityStatus(operation)),
            System.Windows.Threading.DispatcherPriority.ContextIdle);

    private void UpdateParityStatus(string operation)
    {
        var expectedHost = _actionInLeft ? LeftActionHost : RightActionHost;
        var contractsPass =
            PrimaryMetric.VerifyContract(PrimaryTitle, PrimaryValue, PrimaryUnit) &&
            SecondaryMetric.VerifyContract(SecondaryTitle, SecondaryValue, SecondaryUnit) &&
            OperatorEditor.VerifyContract("Operator", OperatorName) &&
            ActionProbe.VerifyContract(ActionTitle, "Request action");
        var scopesPass = FindName("MetricValue") is null && FindName("EditorBox") is null && FindName("ActionButton") is null;
        var parentPass = ReferenceEquals(ActionProbe.Parent, expectedHost);
        var routePass = _actionRequests > 0 && _routedSenderMatched;
        var lifecyclePass = _reparentCount == 0
            ? ActionProbe.LoadedCount >= 1
            : ActionProbe.LoadedCount >= 2 && ActionProbe.UnloadedCount >= 1;
        var pass = contractsPass && scopesPass && parentPass && routePass && lifecyclePass;

        ParityStatus.Text =
            $"{operation}: {(pass ? "PASS" : "FAIL")} | public DP changes=" +
            $"{PrimaryMetric.PublicPropertyChanges}/{SecondaryMetric.PublicPropertyChanges}/{OperatorEditor.PublicPropertyChanges}; " +
            $"operator={OperatorName}; routed={_actionRequests}; loaded/unloaded={ActionProbe.LoadedCount}/{ActionProbe.UnloadedCount}; " +
            $"slot={(_actionInLeft ? "left" : "right")}; namescopes={(scopesPass ? "isolated" : "leaked")}";
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
}
