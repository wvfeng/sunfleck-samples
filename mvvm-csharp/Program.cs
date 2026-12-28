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
        host.Focus(true);
        Node Cell(uint row, uint column) => grid.GetChild(TreeKind.Visual, row)
            .GetChild(TreeKind.Visual, 0).GetChild(TreeKind.Visual, column);

        void ClickCell(uint row, uint column)
        {
            var point = Cell(row, column).ToWindow(new Point(18, 18));
            host.Pointer(PointerAction.Down, (int)point.X, (int)point.Y);
            host.Pointer(PointerAction.Up, (int)point.X, (int)point.Y);
            app.Poll();
        }

        app.Poll();
        var edit = host.ReadText();
        if (edit is null || host.UpdateText(edit.Session, edit.Revision, "Name", 4, 4) != Result.Ok || model.Title != "Name")
        {
            return 3;
        }
        var database = model.Rows[0];
        var api = model.Rows[1];
        var selectedId = grid.SelectedItems().Single();
        ClickCell(1, 2);
        if (api.Status != "Running" || Cell(1, 1).Text != api.Status ||
            database.Status != "Stopped" || model.Chosen.Single() != database)
        {
            return 4;
        }
        ClickCell(1, 0);
        if (model.Chosen.Count != 2 || !model.Chosen.Contains(api))
        {
            return 5;
        }
        ClickCell(1, 0);
        model.Rows.Move(1, 0);
        app.Poll();
        ClickCell(0, 2);
        if (api.Status != "Stopped" || Cell(0, 1).Text != api.Status || database.Status != "Stopped" ||
            grid.SelectedItems().Single() != selectedId || model.Chosen.Single() != database)
        {
            return 1;
        }
        grid.SetSelectedItems();
        model.Title = "Service";
        app.Poll();
        return model.Chosen.Count == 0 && title.Text == model.Title ? 0 : 2;
    }
}
