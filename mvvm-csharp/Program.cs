using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sunfleck;
using Sunfleck.Generated;

namespace Inventory;

public sealed partial class Row(string name) : ObservableObject
{
    public string Name { get; } = name;
    [ObservableProperty] private decimal price = 10m;
    [ObservableProperty] private string status = "Stopped";

    [RelayCommand]
    private void Toggle() => Status = Status == "Running" ? "Stopped" : "Running";
}

public sealed partial class Desktop : ObservableObject
{
    [ObservableProperty] private string title = "Service";
    [ObservableProperty] private string currentName = "Database";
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
                model.Rows.Add(new("API") { Price = 2m });
                for (int i = 1; i <= 60; ++i)
                {
                    model.Rows.Add(new($"Worker {i}") { Price = 10m + i });
                }
                var grid = app.FindFleckNode("grid");
                app.FindFleckNode("sort").SetAction(_ => grid.SortColumn(3));
                app.FindFleckNode("locate").SetAction(_ => Locate(app, grid));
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

    private static void Locate(App app, Node grid)
    {
        var selected = grid.SelectedItems();
        if (selected.Length > 0)
        {
            grid.RevealItem(selected[0], 3);
        }
        app.FindFleckNode("status").Text = selected.Length == 0 ? "Select a service first." : "Located selected service.";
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
        app.FindFleckNode("current").Focus();
        host.KeyDown(InputKey.Down);
        app.Poll();
        if (model.CurrentName != "API" || grid.SelectedItems().Single() != selectedId)
        {
            return 10;
        }
        ClickCell(1, 2);
        if (api.Status != "Running" || Cell(1, 1).Text != api.Status ||
            app.FindFleckNode("currentStatus").Text != api.Status ||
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
        if (model.Chosen.Count != 0 || title.Text != model.Title)
        {
            return 2;
        }
        var price = Cell(0, 3);
        price.Focus();
        app.Poll();
        var draft = host.ReadText();
        if (draft is null || host.UpdateText(draft.Session, draft.Revision, "3", 1, 1) != Result.Ok)
        {
            return 8;
        }
        price.FinishCellEdit(true);
        if (api.Price != 3m)
        {
            return 9;
        }
        model.Chosen.Add(model.Rows[^1]);
        app.Poll();
        grid.SortColumn(3);
        app.Poll();
        if (Cell(0, 0).Text != "API" || Cell(1, 0).Text != "Database")
        {
            return 6;
        }
        Locate(app, grid);
        app.Poll();
        return grid.RevealStatus == RevealStatus.Completed && grid.GetRealizedItem(grid.SelectedItems().Single(), 3) != null ? 0 : 7;
    }
}
