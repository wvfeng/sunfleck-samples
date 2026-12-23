using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Sunfleck;
using Sunfleck.Generated;

namespace Services;

internal static partial class Program
{
    private sealed class Probe : ICommand
    {
        public event EventHandler? CanExecuteChanged;
        public bool Attached => CanExecuteChanged is not null;
        public bool Allowed { get; set; } = true;
        public object? Last { get; private set; }
        public bool CanExecute(object? parameter) => Allowed;
        public void Execute(object? parameter) => Last = parameter;
        public void Notify() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void TestCommandLifetime()
    {
        const string markup = """
            <Window xmlns="urn:sunfleck:v1">
              <Button Id="run" Command="{Binding Action}" CommandParameter="{Binding Editor}"/>
            </Window>
            """;
        var probe = new Probe();
        var model = new Desktop { Action = probe, LoadAsync = new RefreshProbe().LoadAsync };
        Task closing;
        using (model.View)
        {
            using (var app = new App(Renderer.Software, true))
            {
                app.RegisterFleckBindings();
                app.RegisterAsyncCommandAdapter<IAsyncRelayCommand>((c, p) => c.ExecuteAsync(p), c => c.Cancel());
                using (var page = app.LoadFleck(markup, model))
                {
                    app.OpenWindow();
                    app.Poll();
                    var button = app.FindFleckNode("run");
                    Check(probe.Attached && button.IsEnabled, "Standard command attached");
                    probe.Allowed = false;
                    app.ActivateButton();
                    Check(probe.Last is null, "Recheck before execute");
                    Task.Run(probe.Notify).GetAwaiter().GetResult();
                    Pump(app, () => !button.IsEnabled);
                    probe.Allowed = true;
                    Task.Run(probe.Notify).GetAwaiter().GetResult();
                    Pump(app, () => button.IsEnabled);
                    model.Editor = new Service();
                    app.ActivateButton();
                    Check(probe.Last == model.Editor, "Updated parameter identity");

                    int calls = 0;
                    var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    var parallel = new AsyncRelayCommand<Service>(_ =>
                    {
                        ++calls;
                        return gate.Task;
                    }, AsyncRelayCommandOptions.AllowConcurrentExecutions);
                    model.Action = parallel;
                    Check(!probe.Attached, "Previous command released");
                    app.ActivateButton();
                    app.ActivateButton();
                    Check(calls == 2, "Respect Toolkit concurrent policy");
                    gate.SetResult();
                    Pump(app, () => !parallel.IsRunning);
                    model.Action = model.RefreshCommand;
                    app.ActivateButton();
                    var previous = model.RefreshCommand.ExecutionTask!;
                    model.Action = probe;
                    Pump(app, () => previous.IsCanceled);
                    Check(button.IsEnabled && probe.Attached, "Replace running command");
                    model.Action = model.RefreshCommand;
                    app.ActivateButton();
                    closing = model.RefreshCommand.ExecutionTask!;
                    Check(!closing.IsCompleted, "Closing with outstanding work");
                    model.RefreshCommand.Cancel();
                }
            }
        }
        Check(SpinWait.SpinUntil(() => closing.IsCanceled, 5000), "Pending cancellation unwound on shutdown");
        Check(!probe.Attached, "Released handlers");
        Console.WriteLine("Standard command lifetime and Toolkit concurrency passed");
    }
}
