using CommunityToolkit.Mvvm.Input;
using Sunfleck.Generated;
using System.Globalization;
using System.Reflection.Metadata;
using System.Text.Json;
using Sunfleck;

[assembly: MetadataUpdateHandler(typeof(CounterHotReload))]

bool headless = args.Contains("--test");
bool smoke = args.Contains("--smoke");
int reloadArgument = Array.IndexOf(args, "--watch-fleck");
string? reloadPath = reloadArgument >= 0 && reloadArgument + 1 < args.Length
    ? Path.GetFullPath(args[reloadArgument + 1]) : null;
int metadataArgument = Array.IndexOf(args, "--live-model-file");
string? metadataPath = metadataArgument >= 0 && metadataArgument + 1 < args.Length
    ? Path.GetFullPath(args[metadataArgument + 1]) : null;
using (var app = new App(headless ? Renderer.Software : Renderer.Auto, headless, showRenderer: true))
{
    string? statePath = Environment.GetEnvironmentVariable("SUNFLECK_RESTART_STATE_FILE");
    int initialCount = 0;
    if (!string.IsNullOrEmpty(statePath) && File.Exists(statePath))
    {
        int.TryParse(File.ReadAllText(statePath).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out initialCount);
    }
    var model = new CounterModel(initialCount);
    if (reloadPath is null)
    {
        app.RegisterFleckBindings();
    }
    app.RegisterAsyncCommandAdapter<IAsyncRelayCommand>((command, parameter) => command.ExecuteAsync(parameter), command => command.Cancel());
    if (!string.IsNullOrEmpty(statePath))
    {
        model.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(CounterModel.Count))
            {
                string pending = statePath + ".tmp";
                File.WriteAllText(pending, model.Count.ToString(CultureInfo.InvariantCulture));
                File.Move(pending, statePath, overwrite: true);
            }
        };
    }
    using (var context = app.CreatePropertyModel(model))
    {
        PublishManagedMetadata(metadataPath);
        var resource = Path.Combine(AppContext.BaseDirectory, "counter.flkb");
        string? initialSource = null;
        if (reloadPath is null)
        {
            app.LoadFleckResource(File.ReadAllBytes(resource), context);
            string sourceMap = Path.ChangeExtension(resource, ".fleckmap");
            if (File.Exists(sourceMap)) { app.AttachFleckSourceMap(File.ReadAllText(sourceMap)); }
        }
        else
        {
            initialSource = File.ReadAllText(reloadPath);
            app.LoadFleck(initialSource, context);
            app.SetFleckSourceUri(new Uri(reloadPath).AbsoluteUri);
        }
        app.OpenWindow();
        if (args.Contains("--pick") && !headless)
        {
            app.SetDebugPicking(true);
        }
        if (smoke && args.Length == 2)
        {
            app.Poll();
            File.WriteAllText(args[1], "ready");
        }
        if (headless)
        {
            return VerifyCounter(app, model, !string.IsNullOrEmpty(statePath)) ? 0 : 1;
        }
        else if (reloadPath is not null && initialSource is not null)
        {
            WatchFleck(app, context, reloadPath, initialSource, metadataPath);
        }
        else if (smoke && args.Length == 2)
        {
            bool reportedClick = false;
            while (app.Poll(16) != Result.Exited)
            {
                if (!reportedClick && app.FindFleckNode("count").Text == $"Count: {initialCount + 1}")
                {
                    File.WriteAllText(args[1] + ".clicked", "ready");
                    reportedClick = true;
                }
            }
        }
        else
        {
            while (app.Poll(16) != Result.Exited)
            {
                RefreshManagedBindings(context, metadataPath);
            }
        }
        return !smoke || app.FindFleckNode("count").Text == $"Count: {initialCount + 1}" ? 0 : 1;
    }
}

static bool VerifyCounter(App app, CounterModel model, bool restoreState)
{
    var label = app.FindFleckNode("count");
    var button = app.FindFleckNode("increment");
    bool AtRest(int value) => model.Count == value && label.Text == $"Count: {value}" &&
        !model.IncrementCount.IsRunning && button.Text == "Increment" && button.IsEnabled == (value < 10);

    bool ClickOnce()
    {
        int expected = model.Count + 1;
        app.ActivateButton();
        if (!model.IncrementCount.IsRunning || button.IsEnabled || button.Text != "Incrementing...")
        {
            return false;
        }
        app.ActivateButton(); // A second click while busy must not queue another increment.
        long deadline = Environment.TickCount64 + 5000;
        while (!AtRest(expected) && Environment.TickCount64 < deadline)
        {
            if (app.Poll(16) == Result.Exited)
            {
                return false;
            }
        }
        return AtRest(expected);
    }

    app.Poll();
    if (!AtRest(model.Count))
    {
        return false;
    }
    // A restored counter may already be at the limit. Never write synthetic values to its state file.
    if (!button.IsEnabled)
    {
        return true;
    }
    if (!ClickOnce())
    {
        return false;
    }
    if (restoreState)
    {
        return true;
    }
    model.Count = 9;
    if (!AtRest(9) || !ClickOnce())
    {
        return false;
    }
    model.Count = 1;
    return AtRest(1);
}

static void WatchFleck(App app, PropertyModel model, string path, string initialSource, string? metadataPath)
{
    var lastAttempt = initialSource;
    var pending = initialSource;
    long stableSince = 0;
    long nextRead = 0;
    ulong reportedRefresh = app.GetFleckRefreshStatus().Sequence;
    while (app.Poll(16) != Result.Exited)
    {
        RefreshManagedBindings(model, metadataPath);
        var refresh = app.GetFleckRefreshStatus();
        if (refresh.Sequence != reportedRefresh)
        {
            reportedRefresh = refresh.Sequence;
            if (refresh.Result != Result.Ok)
            {
                Console.Error.WriteLine(refresh.Diagnostic?.Message ?? refresh.Result.ToString());
            }
        }
        long now = Environment.TickCount64;
        if (now < nextRead)
        {
            continue;
        }
        nextRead = now + 150;
        try
        {
            var source = File.ReadAllText(path);
            if (source != pending)
            {
                pending = source;
                stableSince = now;
                continue;
            }
            if (source == lastAttempt || now - stableSince < 200)
            {
                continue;
            }
            app.QueueFleckRefresh(source, model);
            lastAttempt = source;
        }
        catch (IOException)
        {
            // Editors may replace the file during save. Retry on the next scan.
        }
    }
}

static void PublishManagedMetadata(string? path)
{
    if (path is null)
    {
        return;
    }
    using (var metadata = JsonDocument.Parse(PropertyModel.DescribeType<CounterModel>()))
    {
        string pending = path + ".tmp";
        File.WriteAllText(pending, JsonSerializer.Serialize(new { version = 1, models = new[] { metadata.RootElement } }));
        File.Move(pending, path, overwrite: true);
    }
}

static void RefreshManagedBindings(PropertyModel model, string? metadataPath)
{
    if (!CounterHotReload.TakeUpdate())
    {
        return;
    }
    try
    {
        model.NotifyPropertyChanged();
        PublishManagedMetadata(metadataPath);
    }
    catch (SunfleckException error) when (error.Result == Result.InvalidState)
    {
        CounterHotReload.UpdateApplication(null);
    }
}

internal static class CounterHotReload
{
    private static int pending;
    internal static bool TakeUpdate() => Interlocked.Exchange(ref pending, 0) != 0;
    public static void UpdateApplication(Type[]? _) => Interlocked.Exchange(ref pending, 1);
}
