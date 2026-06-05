using System.IO;

namespace PokemonAnilTracker.Services;

public sealed class SaveFileWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly Timer _debounceTimer;
    private readonly string _savePath;
    private readonly TimeSpan _debounceDelay = TimeSpan.FromSeconds(2);
    private readonly SemaphoreSlim _processingLock = new(1, 1);
    private string? _lastHash;

    public event Func<string, Task>? SaveChanged;

    public SaveFileWatcher(string savePath)
    {
        _savePath = savePath;
        _watcher = new FileSystemWatcher
        {
            Path = Path.GetDirectoryName(savePath) ?? throw new ArgumentException("Invalid save path.", nameof(savePath)),
            Filter = Path.GetFileName(savePath),
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
        };

        _watcher.Changed += OnChanged;
        _watcher.Created += OnChanged;
        _watcher.Renamed += OnChanged;
        _debounceTimer = new Timer(async _ => await ProcessAsync(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Start()
    {
        _watcher.EnableRaisingEvents = true;
    }

    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        _debounceTimer.Change(_debounceDelay, Timeout.InfiniteTimeSpan);
    }

    private async Task ProcessAsync()
    {
        if (!await _processingLock.WaitAsync(0))
        {
            return;
        }

        try
        {
            await WaitUntilFileIsReadyAsync(_savePath);
            var hash = await FileHash.ComputeSha256Async(_savePath);

            if (hash == _lastHash)
            {
                return;
            }

            _lastHash = hash;

            if (SaveChanged is not null)
            {
                await SaveChanged.Invoke(_savePath);
            }
        }
        finally
        {
            _processingLock.Release();
        }
    }

    private static async Task WaitUntilFileIsReadyAsync(string path)
    {
        IOException? lastError = null;

        for (var i = 0; i < 12; i++)
        {
            try
            {
                await using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (stream.Length > 0)
                {
                    return;
                }
            }
            catch (IOException ex)
            {
                lastError = ex;
            }

            await Task.Delay(500);
        }

        throw new IOException("El archivo de guardado sigue bloqueado o vacio.", lastError);
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _debounceTimer.Dispose();
        _processingLock.Dispose();
    }
}

