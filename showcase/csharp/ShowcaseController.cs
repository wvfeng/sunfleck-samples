using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sunfleck;

internal sealed partial class ShowcaseController(App app, Func<string, Node> find) : ObservableObject
{
    [ObservableProperty] private int count;
    [ObservableProperty] private int progress = 35;
    [ObservableProperty] private string sharedText = "Shared text";
    private string? savedDockLayout;

    [RelayCommand]
    private void Increment() => Count++;

    [RelayCommand]
    private void Reset() => Count = 0;

    [RelayCommand]
    internal void DockAction(string action)
    {
        var dock = app.CreateDock(find("dock"));
        switch (action)
        {
            case "reset":
                dock.Reset();
                break;
            case "float":
                dock.Find("dock_editor_a").Float(new DockRectangle(160, 140, 480, 320));
                break;
            case "hide":
                dock.Find("dock_explorer").AutoHide();
                break;
            case "show":
                var explorer = dock.Find("dock_explorer");
                if (explorer.State == DockState.AutoHidden)
                {
                    explorer.Pin();
                }
                else
                {
                    explorer.Show();
                }
                dock.Find("dock_output").Show();
                break;
            case "save":
                savedDockLayout = dock.Save();
                break;
            case "restore":
                if (savedDockLayout is not null)
                {
                    dock.Restore(savedDockLayout);
                }
                break;
        }
    }

    [RelayCommand]
    private void SubmitSearch() => find("notice").Text = find("search").Text;

    [RelayCommand]
    private void SelectMenu() => find(find("menu").Value == 0 ? "dialog" : "popup").Value = 1;

    [RelayCommand]
    private void ApplyTheme()
    {
        var theme = (BuiltinTheme)find("theme").Value;
        app.SetTheme(theme, find("dark").Value != 0, find("compact").Value != 0);
    }

    [RelayCommand]
    internal void Toggle(string id)
    {
        var node = find(id);
        node.Value = node.Value == 0 ? 1u : 0u;
    }

    [RelayCommand]
    private void ShowNotice() => find("notice").Text = "Action received from the toolbar.";

    private void InitializeResources()
    {
        find("theme").Value = (uint)BuiltinTheme.SunfleckLite;
        find("items").SetItems("One", "Two", "Three");
        byte[] rgb = [36, 107, 206, 255, 211, 105, 28, 125, 81, 36, 107, 206];
        foreach (var id in new[] { "sample_image", "sample_icon" })
        {
            find(id).SetImage(rgb, 2, 2);
        }
    }

    public static int Run(string[] args, Func<App, Func<string, Node>> layout,
        Func<App, ShowcaseController, PropertyModel> bind)
    {
        bool snapshot = args.Length == 2 && args[0] == "--snapshot";
        bool test = args.Length == 1 && args[0] == "--test";
        if (args.Length != 0 && !test && !snapshot)
        {
            return 1;
        }
        try
        {
            bool headless = test || snapshot;
            using (var app = new App(headless ? Renderer.Software : Renderer.Auto, headless, showRenderer: true))
            {
                var model = new ShowcaseController(app, layout(app));
                using (var page = bind(app, model))
                {
                    model.InitializeResources();
                    app.OpenWindow();
                    if (test)
                    {
                        return model.Verify() ? 0 : 1;
                    }
                    if (snapshot)
                    {
                        model.Snapshot(args[1]);
                        return 0;
                    }
                    app.Run();
                    return 0;
                }
            }
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
