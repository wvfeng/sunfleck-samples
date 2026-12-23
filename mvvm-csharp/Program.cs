using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sunfleck;
using Sunfleck.Generated;

namespace Inventory;

public sealed partial class Row(string name) : ObservableObject
{
    public string Name { get; } = name;
    [ObservableProperty] private string status = "Stopped";

    [RelayCommand]
    private void Toggle() => Status = Status == "Running" ? "Stopped" : "Running";
}

public sealed partial class Desktop : ObservableObject
{
    [ObservableProperty] private string title = "Service";
    public ObservableCollection<Row> Rows { get; } = [new("Database")];
    public ObservableCollection<Row> Chosen { get; } = [];
}

internal static class Program
{
    private static int Main(string[] args)
    {
        bool test = args.Contains("--test");
        var model = new Desktop();
        string xml = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MainWindow.fleck"));
        using (var app = new App(Renderer.Software, test))
        {
            app.RegisterFleckBindings();
            using (var page = app.LoadFleck(xml, model))
            {
                model.Rows.Add(new("API"));
                model.Chosen.Add(model.Rows[0]);
                app.OpenWindow();
                if (test)
                {
                    return Verify(app, model);
                }
                app.Run();
                return 0;
            }
        }
    }

    private static int Verify(App app, Desktop model)
    {
        app.Poll();
        var grid = app.FindFleckNode("grid");
        var title = app.FindFleckNode("title");
        title.Focus();
        var host = new HostedSurface(app);
        host.Resize(580, 360);
        host.Focus(true);
        app.Poll();
        var edit = host.ReadText();
        if (edit is null || host.UpdateText(edit.Session, edit.Revision, "Name", 4, 4) != Result.Ok)
        {
            return 3;
        }
        var database = model.Rows[0];
        database.ToggleCommand.Execute(null);
        model.Rows.Move(1, 0);
        app.Poll();
        if (model.Title != "Name" || database.Status != "Running" ||
            grid.SelectedItems().Length != 1 || model.Chosen.Single() != database)
        {
            return 1;
        }
        grid.SetSelectedItems();
        model.Title = "Service";
        app.Poll();
        return model.Chosen.Count == 0 && title.Text == model.Title ? 0 : 2;
    }
}
