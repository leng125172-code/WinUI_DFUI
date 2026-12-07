using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed class NavigationGalleryViewModel : ObservableObject
{
    private int _selectedIndex, _commands, _nextDocument = 3;
    private bool? _autoMode = false;
    private double _barWidth = 540;
    private string _lastCommand = "无";
    public NavigationGalleryViewModel()
    {
        Documents.Add(new("NavigationTabOverview", "概览", false, "工位 A"));
        Documents.Add(new("NavigationTabDevice", "设备", true, "ST-01"));
        ResetPath();
        CloseDocumentCommand = new RelayCommand<NavigationDocument>(document => { if (document is not null) CloseDocument(document); }, document => document?.CanClose == true);
        ExecuteCommand = new RelayCommand<object?>(value => { _commands++; _lastCommand = value?.ToString() ?? "无"; NotifySummary(); });
        Documents.CollectionChanged += (_, _) => NotifySummary();
        Path.CollectionChanged += (_, _) => OnPropertyChanged(nameof(PathLabel));
    }
    public ObservableCollection<NavigationDocument> Documents { get; } = [];
    public ObservableCollection<string> Path { get; } = [];
    public IRelayCommand<object?> ExecuteCommand { get; }
    public IRelayCommand<NavigationDocument> CloseDocumentCommand { get; }
    public int SelectedIndex { get => _selectedIndex; set { if (SetProperty(ref _selectedIndex, value)) NotifySummary(); } }
    public bool? AutoMode { get => _autoMode; set { if (SetProperty(ref _autoMode, value)) NotifySummary(); } }
    public double BarWidth { get => _barWidth; set => SetProperty(ref _barWidth, value); }
    public string Summary => $"标签：{(SelectedIndex >= 0 && SelectedIndex < Documents.Count ? Documents[SelectedIndex].Title : "未选择")}；文档：{Documents.Count}；命令：{_commands}；来源：{_lastCommand}；自动：{(AutoMode == true ? "开" : "关")}";
    public string PathLabel => "路径：" + string.Join(" / ", Path);
    public void AddDocument()
    {
        int id = _nextDocument++;
        Documents.Add(new("NavigationTabDocument" + id, "文档 " + id, true, "新记录"));
        SelectedIndex = Documents.Count - 1;
    }
    public void CloseDocument(NavigationDocument document)
    { if (document.CanClose) Documents.Remove(document); }
    public void NavigatePath(int index)
    { if (index >= 0 && index < Path.Count) while (Path.Count > index + 1) Path.RemoveAt(Path.Count - 1); }
    public void ResetPath()
    { Path.Clear(); Path.Add("工厂"); Path.Add("装配线 A"); Path.Add("工位 ST-01"); OnPropertyChanged(nameof(PathLabel)); }
    private void NotifySummary() => OnPropertyChanged(nameof(Summary));
}

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class NavigationDocument(string id, string title, bool canClose, string note) : ObservableObject
{
    private string _note = note;
    public string Id { get; } = id;
    public string EditorId => Id + "Editor";
    public string Title { get; } = title;
    public bool CanClose { get; } = canClose;
    public string Note { get => _note; set => SetProperty(ref _note, value); }
}
