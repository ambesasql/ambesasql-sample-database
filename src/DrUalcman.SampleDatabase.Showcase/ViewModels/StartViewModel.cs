using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Engines;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class StartViewModel : ObservableObject
{
    public const string DATABASE_PLACEHOLDER = "Only dominus enters without one";

    private readonly Func<EmbeddedEngineStorage, OpenedEngine> StartEmbeddedEngine;
    private readonly Func<OpenedEngine, Task> EngineOpened;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeepsDatabasesOnDisk))]
    private bool keepsDatabasesInMemory;

    public StartViewModel(Func<EmbeddedEngineStorage, OpenedEngine> startEmbeddedEngine, Func<OpenedEngine, Task> engineOpened)
    {
        StartEmbeddedEngine = startEmbeddedEngine;
        EngineOpened = engineOpened;
        Server = new ServerConnectionFormViewModel(engineOpened, ServerConnectionSettings.DEFAULT_PORT.ToString(CultureInfo.InvariantCulture),
            DATABASE_PLACEHOLDER);
    }

    public ServerConnectionFormViewModel Server { get; }

    public bool KeepsDatabasesOnDisk
    {
        get => !KeepsDatabasesInMemory;
        set => KeepsDatabasesInMemory = !value;
    }

    [RelayCommand]
    private async Task UseTheEngineInThisProgramAsync()
    {
        Server.FailureMessage = null;
        EmbeddedEngineStorage storage = KeepsDatabasesInMemory ? EmbeddedEngineStorage.Memory : EmbeddedEngineStorage.Disk;
        await EngineOpened(StartEmbeddedEngine(storage));
    }
}
