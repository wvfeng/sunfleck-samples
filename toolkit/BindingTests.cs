using Sunfleck;

namespace Services;

internal static partial class Program
{
    private sealed class RefreshProbe
    {
        internal TaskCompletionSource Gate { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int Runs { get; private set; }
        internal int CompletedOn { get; private set; }

        internal async Task LoadAsync(CancellationToken token)
        {
            ++Runs;
            await Gate.Task.WaitAsync(token);
            CompletedOn = Environment.CurrentManagedThreadId;
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void Verify(App app, Desktop model, RefreshProbe probe)
    {
        var view = model.View;
        var database = model.Editor;
        var api = model.Rows[1];
        var host = new HostedSurface(app);
        host.Focus(true);
        void Click(Node target)
        {
            var point = target.ToWindow(new Point(18, 18));
            host.Pointer(PointerAction.Down, (int)point.X, (int)point.Y);
            host.Pointer(PointerAction.Up, (int)point.X, (int)point.Y);
            app.Poll();
        }

        app.Poll();
        var list = app.FindFleckNode("list");
        var run = app.FindFleckNode("run");
        var refresh = app.FindFleckNode("refresh");
        var grid = app.FindFleckNode("grid");
        var id = grid.SelectedItems().Single();
        Check(!run.IsEnabled && list.SelectedItems().Length == 0, "Null parameter");
        // Exercise the visible names in the default window, including both second rows.
        var candidate = app.FindFleckNode("candidate");
        Check(candidate.Text == database.Name, "Fallback to editor");
        Click(list.GetChild(TreeKind.Visual, 1));
        Check(candidate.Text == api.Name, "Selected name takes priority");
        Check(model.Selected == api && run.IsEnabled && model.Editor == database, "Select service by name");
        Click(run);
        Check(model.Editor == api, "Edit selected service");
        Click(grid.GetChild(TreeKind.Visual, 1));
        Check(model.Selected == api && model.Chosen.Count == 2 && model.Chosen.Contains(api), "Independent multi-selection");
        list.SetSelectedItems();
        Check(!run.IsEnabled && model.Selected is null && model.Chosen.Count == 2, "Clear only the upper selection");
        grid.SetSelectedItems();
        Check(model.Chosen.Count == 0, "Clear selection");
        grid.SetSelectedItems(id);
        model.Rows.Move(0, 1);
        app.Poll();
        Check(model.Chosen.Single() == database && grid.SelectedItems().Single() == id, "Move retained identity");
        database.Name = "SQL";
        var name = app.FindFleckNode("name");
        Check(name.Text == "API", "Replace intermediate object");
        api.Name = "Gateway";
        Check(name.Text == "Gateway", "Nested notification");
        name.Focus();
        app.Poll();
        var state = host.ReadText() ?? throw new InvalidOperationException("No focused editor");
        Check(host.UpdateText(state.Session, state.Revision, "Web", 3, 3) == Result.Ok, "Hosted edit");
        Check(api.Name == "Web" && app.FindFleckNode("preview").Text == "Web", "Two-way generated property");
        app.Poll();
        foreach (var table in new[] { list, grid })
        {
            var cells = table.GetChild(TreeKind.Visual, 0).GetChild(TreeKind.Visual, 0);
            Check(cells.GetChild(TreeKind.Visual, 0).Text == api.Name, "Edited name visible in both tables");
        }
        api.Name = "";
        Check(name.GetValidation(PropertyTarget.Text).Message == "Name required", "Nested validation");
        api.Name = "Web";
        Check(name.GetValidation(PropertyTarget.Text).Status == Result.Ok, "Clear validation");
        model.Selected = database;
        app.Poll();
        var singleId = list.SelectedItems().Single();
        Check(run.IsEnabled, "Selected row parameter");
        using (view.DeferRefresh())
        {
            view.Sort = (a, b) => string.CompareOrdinal(a.Name, b.Name);
            view.GroupBy = service => service.Name[..1];
            Check(view[0] == api, "Deferred refresh");
        }
        app.Poll();
        Check(view[0] == database && model.Rows[0] == api && view.Groups.Count == 2, "Independent views");
        Check(list.SelectedItems().Single() == singleId, "Stable view row");
        view.Filter = service => service == database;
        app.Poll();
        Check(view.Count == 1 && list.SelectedItems().Single() == singleId, "Filter preserves selection");
        model.Editable = false;
        Check(!run.IsEnabled, "Dependent command");
        model.Editable = true;
        app.Poll();
        Click(run);
        Check(model.Editor == database, "Command execution");
        list.SetSelectedItems();
        Check(!run.IsEnabled && model.Selected is null, "Single selection clear");
        list.SetSelectedItems(singleId);
        Check(run.IsEnabled && model.Selected == database, "Single selection writeback");

        Click(refresh);
        Click(refresh);
        Check(!refresh.IsEnabled && probe.Runs == 1, "Async single flight");
        model.RefreshCommand.Cancel();
        Pump(app, () => !model.RefreshCommand.IsRunning && refresh.IsEnabled);
        Click(refresh);
        probe.Gate.SetResult();
        Pump(app, () => !model.RefreshCommand.IsRunning && refresh.IsEnabled);
        Check(probe.Runs == 2 && probe.CompletedOn == Environment.CurrentManagedThreadId, "UI continuation");
        probe.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Click(refresh);
        probe.Gate.SetException(new InvalidOperationException("Expected task failure"));
        try
        {
            Pump(app, () => false);
        }
        catch (InvalidOperationException error) when (error.Message == "Expected task failure")
        {
            Check(!model.RefreshCommand.IsRunning, "Fault observed");
        }
        model.Action = null;
        Check(!run.IsEnabled, "Null command");
        model.Rows.Remove(database);
        app.Poll();
        Check(model.Selected is null && model.Chosen.Count == 0, "Removed selected item");
        var min = app.FindFleckNode("min");
        var max = app.FindFleckNode("max");
        void EditLimit(Node field, string text)
        {
            field.Focus();
            app.Poll();
            var edit = host.ReadText() ?? throw new InvalidOperationException("Missing numeric field");
            Check(host.UpdateText(edit.Session, edit.Revision, text, (uint)text.Length, (uint)text.Length) == Result.Ok, "Limit draft");
        }
        EditLimit(min, "20");
        Click(app.FindFleckNode("save"));
        Check(model.Minimum == 1 && min.Text == "20", "Invalid pair remains a draft");
        app.RequestClose();
        Check(app.FindFleckNode("message").Text.StartsWith("Close cancelled"), "Protect unsaved limits");
        EditLimit(max, "30");
        Click(app.FindFleckNode("save"));
        Check(model.Minimum == 20 && model.Maximum == 30, "Commit both limits");
        EditLimit(max, "40");
        Click(app.FindFleckNode("revert"));
        Check(max.Text == "30" && model.Maximum == 30, "Revert explicit edit");
        var stats = app.GetBindingStatistics();
        Check(stats.CompiledModels >= 3 && stats.ReflectedModels == 0 && stats.Writes > 0 && stats.Reads > 0,
            "All page models must use compiled bindings");
        Console.WriteLine(stats);
        Console.WriteLine("Toolkit properties, nested editing, selection and commands passed");
    }

    private static void Pump(App app, Func<bool> done)
    {
        for (int i = 0; i < 500 && !done(); ++i)
        {
            app.Poll(10);
        }
        Check(done(), "Timed out waiting for command");
    }
}
