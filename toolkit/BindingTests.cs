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
        app.Poll();
        var grid = app.FindFleckNode("grid");
        var id = grid.SelectedItems().Single();
        grid.SetSelectedItems();
        Check(model.Chosen.Count == 0, "Clear selection");
        grid.SetSelectedItems(id);
        model.Rows.Move(0, 1);
        app.Poll();
        Check(model.Chosen.Single() == database && grid.SelectedItems().Single() == id, "Move retained identity");
        model.Editor = api;
        database.Name = "SQL";
        var name = app.FindFleckNode("name");
        Check(name.Text == "API", "Replace intermediate object");
        api.Name = "Gateway";
        Check(name.Text == "Gateway", "Nested notification");
        name.Focus();
        var host = new HostedSurface(app);
        host.Resize(540, 380);
        host.Focus(true);
        app.Poll();
        var state = host.ReadText() ?? throw new InvalidOperationException("No focused editor");
        Check(host.UpdateText(state.Session, state.Revision, "Web", 3, 3) == Result.Ok, "Hosted edit");
        Check(api.Name == "Web" && app.FindFleckNode("preview").Text == "Web", "Two-way generated property");
        var list = app.FindFleckNode("list");
        var run = app.FindFleckNode("run");
        api.Name = "";
        Check(name.GetValidation(PropertyTarget.Text).Message == "Name required", "Nested validation");
        api.Name = "Web";
        Check(name.GetValidation(PropertyTarget.Text).Status == Result.Ok, "Clear validation");
        Check(!run.IsEnabled && list.SelectedItems().Length == 0, "Null parameter");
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
        app.ActivateButton();
        Check(model.Editor == database, "Command execution");
        list.SetSelectedItems();
        Check(!run.IsEnabled && model.Selected is null, "Single selection clear");
        list.SetSelectedItems(singleId);
        Check(run.IsEnabled && model.Selected == database, "Single selection writeback");

        model.Action = model.RefreshCommand;
        model.Editable = false;
        app.Poll();
        app.ActivateButton();
        Check(!run.IsEnabled && probe.Runs == 1, "Async single flight");
        model.RefreshCommand.Cancel();
        Pump(app, () => !model.RefreshCommand.IsRunning && run.IsEnabled);
        app.ActivateButton();
        probe.Gate.SetResult();
        Pump(app, () => !model.RefreshCommand.IsRunning && run.IsEnabled);
        Check(probe.Runs == 2 && probe.CompletedOn == Environment.CurrentManagedThreadId, "UI continuation");
        probe.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        app.ActivateButton();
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
