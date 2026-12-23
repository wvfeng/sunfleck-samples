using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sunfleck;

internal sealed partial class CounterModel : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanIncrement))]
    [NotifyCanExecuteChangedFor(nameof(IncrementCount))]
    private int count;
    [ObservableProperty] private string buttonText = "Increment";
    public string Caption => "Current count";
    public bool CanIncrement => Count < 10;

    [CommandModes(CommandExecutionModes.Async)]
    public IAsyncRelayCommand IncrementCount { get; }

    public CounterModel(int initialCount)
    {
        count = initialCount;
        IncrementCount = new AsyncRelayCommand(IncrementAsync, () => CanIncrement);
    }

    private async Task IncrementAsync(CancellationToken token)
    {
        ButtonText = "Incrementing...";
        try
        {
            await Task.Delay(80, token);
            Count++;
        }
        finally
        {
            ButtonText = "Increment";
        }
    }
}
