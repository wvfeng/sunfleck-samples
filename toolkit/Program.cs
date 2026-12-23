using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Sunfleck;
using Sunfleck.Generated;

namespace Services;

public sealed partial class Service : ObservableValidator
{
    private const string ValidationMetadata = "Service is sealed. Name is its only validated property and is rooted on the constructor.";

    [DynamicDependency(nameof(Name), typeof(Service))]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = ValidationMetadata)]
    public Service() { }

    [ObservableProperty, Required(ErrorMessage = "Name required")] private string name = "Database";

    // Keep the reflection boundary local to this validator, including generated binding writes.
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = ValidationMetadata)]
    partial void OnNameChanged(string value)
    {
        ValidateProperty(value, nameof(Name));
    }
}

public sealed partial class Desktop : ObservableObject
{
    [ObservableProperty] private Service? selected;
    [ObservableProperty] private ICommand? action;
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(EditCommand))]
    private bool editable = true;

    private bool CanEdit(Service? service) => Editable && service is not null;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Edit(Service? service) => Editor = service!;

    // Simulate a cancellable data source. The tests supply a deterministic one.
    internal Func<CancellationToken, Task> LoadAsync { get; init; } = token => Task.Delay(250, token);

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken token)
    {
        await LoadAsync(token);
        View.Refresh();
    }

    [ObservableProperty] private Service editor = new();
    public Desktop() { View = new CollectionView<Service>(Rows); }
    public ObservableCollection<Service> Rows { get; } = [];
    public CollectionView<Service> View { get; }
    public ObservableCollection<Service> Chosen { get; } = [];
}

internal static partial class Program
{
    private static void Main(string[] args)
    {
        bool test = args.Contains("--test");
        if (test)
        {
            TestCommandLifetime();
        }
        var probe = test ? new RefreshProbe() : null;
        var model = probe is null ? new Desktop() : new Desktop { LoadAsync = probe.LoadAsync };
        model.Action = model.EditCommand;
        model.Rows.Add(model.Editor);
        using (model.View)
        {
            using (var app = new App(Renderer.Software, test))
            {
                app.RegisterFleckBindings();
                app.RegisterAsyncCommandAdapter<IAsyncRelayCommand>((command, parameter) => command.ExecuteAsync(parameter), command => command.Cancel());
                var xml = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MainWindow.fleck"));
                using (var page = app.LoadFleck(xml, model))
                {
                    model.Rows.Add(new Service { Name = "API" });
                    model.Chosen.Add(model.Editor);
                    app.OpenWindow();
                    if (probe is not null)
                    {
                        Verify(app, model, probe);
                    }
                    else
                    {
                        app.Run();
                    }
                }
            }
        }
    }
}
