namespace TaskBoard;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private string _newTitle = "Write portable tests";
    private bool _hideCompleted;
    public MainWindow()
    {
        InitializeComponent();
        Projects.Add(new("Runtime", [new("Verify nested bindings", false), new("Render themed cards", true)]));
        Projects.Add(new("Input", [new("Edit Unicode text", false)]));
        foreach (var project in Projects) project.Changed += ProjectChanged;
        DataContext = this;
    }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public System.Collections.ObjectModel.ObservableCollection<ProjectModel> Projects { get; } = [];
    public string NewTitle { get => _newTitle; set { _newTitle = value; Changed(nameof(NewTitle)); } }
    public bool HideCompleted { get => _hideCompleted; set { _hideCompleted = value; foreach (var project in Projects) project.Refresh(value); Changed(nameof(HideCompleted)); Changed(nameof(Summary)); } }
    public string Summary => $"Projects: {Projects.Count}; tasks: {Projects.Sum(p => p.Tasks.Count)}; open: {Projects.Sum(p => p.Tasks.Count(t => !t.Done))}";
    private void AddTaskClicked(object sender, System.Windows.RoutedEventArgs e) { Projects[0].Add(new(NewTitle, false), HideCompleted); Changed(nameof(Summary)); }
    private void ProjectChanged(object? sender, System.EventArgs e) { foreach (var project in Projects) project.Refresh(HideCompleted); Changed(nameof(Summary)); }
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}

public sealed class ProjectModel
{
    public ProjectModel(string name, TaskModel[] tasks)
    {
        Name = name;
        foreach (var task in tasks) Add(task, false);
    }
    public event System.EventHandler? Changed;
    public string Name { get; }
    public System.Collections.ObjectModel.ObservableCollection<TaskModel> Tasks { get; } = [];
    public System.Collections.ObjectModel.ObservableCollection<TaskModel> VisibleTasks { get; } = [];
    public void Add(TaskModel task, bool hideCompleted) { Tasks.Add(task); task.PropertyChanged += TaskChanged; Refresh(hideCompleted); }
    public void Refresh(bool hideCompleted) { VisibleTasks.Clear(); foreach (var task in Tasks) if (!hideCompleted || !task.Done) VisibleTasks.Add(task); }
    private void TaskChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == nameof(TaskModel.Done)) Changed?.Invoke(this, System.EventArgs.Empty); }
}

public sealed class TaskModel(string title, bool done) : System.ComponentModel.INotifyPropertyChanged
{
    private string _title = title;
    private bool _done = done;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public string Title { get => _title; set { _title = value; PropertyChanged?.Invoke(this, new(nameof(Title))); } }
    public bool Done { get => _done; set { _done = value; PropertyChanged?.Invoke(this, new(nameof(Done))); } }
}

public sealed class CompletionConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object? value, System.Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value is true ? "Completed" : "Open";
    public object ConvertBack(object? value, System.Type targetType, object? parameter, System.Globalization.CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}

