using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using PokemonAnilTracker.Models;
using PokemonAnilTracker.Services;

namespace PokemonAnilTracker;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ProgressApiClient _apiClient;
    private readonly RxDataParser _parser;
    private readonly ObservableCollection<PlayerProgressViewModel> _players = [];
    private readonly DispatcherTimer _pollTimer = new();
    private SaveFileWatcher? _watcher;

    public MainWindow()
    {
        InitializeComponent();

        _settings = AppSettings.Load();
        _apiClient = new ProgressApiClient(_settings.ApiBaseUrl, _settings.ApiKey);
        _parser = new RxDataParser(_settings.RubyExecutablePath);

        PlayersGrid.ItemsSource = _players;
        SavePathText.Text = _settings.SavePath;

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!File.Exists(_settings.SavePath))
            {
                SetStatus("No encuentro el Game.rxdata configurado. Revisa appsettings.json.");
                return;
            }

            _watcher = new SaveFileWatcher(_settings.SavePath);
            _watcher.SaveChanged += SyncSaveAsync;
            _watcher.Start();

            _pollTimer.Interval = TimeSpan.FromSeconds(Math.Max(5, _settings.PollIntervalSeconds));
            _pollTimer.Tick += async (_, _) => await RefreshGroupAsync();
            _pollTimer.Start();

            SetStatus("Watcher activo. Esperando cambios del guardado.");
            await SyncSaveAsync(_settings.SavePath);
        }
        catch (Exception ex)
        {
            SetStatus($"Error inicializando: {ex.Message}");
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _pollTimer.Stop();
        _watcher?.Dispose();
        _apiClient.Dispose();
    }

    private async void SyncButton_Click(object sender, RoutedEventArgs e)
    {
        await SyncSaveAsync(_settings.SavePath);
    }

    private async Task SyncSaveAsync(string savePath)
    {
        await Dispatcher.InvokeAsync(() =>
        {
            SyncButton.IsEnabled = false;
            SetStatus("Leyendo guardado y sincronizando...");
        });

        try
        {
            var hash = await FileHash.ComputeSha256Async(savePath);
            var gameState = await _parser.ParseAsync(savePath);
            var payload = new ProgressPayload
            {
                GroupId = _settings.GroupId,
                PlayerId = _settings.PlayerId,
                DisplayName = _settings.DisplayName,
                SaveFileHash = hash,
                UpdatedAt = DateTimeOffset.UtcNow,
                Game = gameState
            };

            await _apiClient.PostProgressWithRetryAsync(payload);
            await RefreshGroupAsync();

            await Dispatcher.InvokeAsync(() =>
            {
                LastSyncText.Text = DateTime.Now.ToString("HH:mm:ss");
                SetStatus("Sincronizacion completada.");
            });
        }
        catch (Exception ex)
        {
            await Dispatcher.InvokeAsync(() => SetStatus($"No se pudo sincronizar: {ex.Message}"));
        }
        finally
        {
            await Dispatcher.InvokeAsync(() => SyncButton.IsEnabled = true);
        }
    }

    private async Task RefreshGroupAsync()
    {
        try
        {
            var group = await _apiClient.GetGroupProgressAsync(_settings.GroupId);
            await Dispatcher.InvokeAsync(() =>
            {
                _players.Clear();
                foreach (var player in group.Players)
                {
                    _players.Add(new PlayerProgressViewModel(player));
                }
            });
        }
        catch (Exception ex)
        {
            await Dispatcher.InvokeAsync(() => SetStatus($"No se pudo actualizar el grupo: {ex.Message}"));
        }
    }

    private void SetStatus(string message)
    {
        StatusText.Text = message;
        SubtitleText.Text = $"{_settings.DisplayName} en {_settings.GroupId}";
    }
}

