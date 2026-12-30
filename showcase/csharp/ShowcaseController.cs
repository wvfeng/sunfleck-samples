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
                ShowTool(dock.Find("dock_explorer"));
                ShowTool(dock.Find("dock_output"));
                break;
            case "save":
                savedDockLayout = dock.Save();
                find("dock_restore").IsEnabled = true;
                break;
            case "restore":
                if (savedDockLayout is not null)
                {
                    dock.Restore(savedDockLayout);
                }
                break;
        }
    }

    private static void ShowTool(DockItem item)
    {
        // Showing a hidden tool can restore its previous auto-hidden state.
        item.Show();
        if (item.State == DockState.AutoHidden)
        {
            item.Pin();
        }
    }

    [RelayCommand]
    private void SubmitSearch()
    {
        var text = find("search").Text;
        find("notice").Text = text.Length == 0 ? "Type a search term and press Enter." : text;
    }

    [RelayCommand]
    private void SelectMenu()
    {
        CloseOverlays();
        find(find("menu").Value == 0 ? "dialog" : "popup").Value = 1;
    }

    [RelayCommand]
    private void CloseOverlays()
    {
        find("popup").Value = 0;
        find("context").Value = 0;
        find("dialog").Value = 0;
    }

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
        bool open = node.Value == 0;
        CloseOverlays();
        if (open)
        {
            node.Value = 1;
        }
    }

    [RelayCommand]
    private void ShowNotice() => find("notice").Text = "Action received from the toolbar.";

    private void InitializeResources()
    {
        find("editor").SetKeyHandler(EventPhase.Direct, (editor, _, key) =>
        {
            if (!key.Is(FunctionKey.F8))
            {
                return false;
            }
            editor.SelectAll();
            return true;
        });
        find("dock_restore").IsEnabled = false;
        find("theme").Value = (uint)BuiltinTheme.SunfleckLite;
        find("items").SetItems("One", "Two", "Three");
        byte[] rgb = [36, 107, 206, 255, 211, 105, 28, 125, 81, 36, 107, 206];
        find("sample_image").SetImage(rgb, 2, 2);
    }

    public static int Run(string[] args, Func<App, Func<string, Node>> layout,
        Func<App, ShowcaseController, PropertyModel> bind)
    {
        bool includeScroll = args.Length == 3 && args[2] == "--include-scroll";
        bool snapshot = (args.Length == 2 || includeScroll) && args[0] == "--snapshot";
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
                        model.Snapshot(args[1], includeScroll);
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
