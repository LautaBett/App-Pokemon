using System.IO;
using System.Text.Json;
using PokemonAnilTracker.Services;

namespace PokemonAnilTracker.Models;

public sealed class AppSettings
{
    public string ApiBaseUrl { get; set; } = "http://localhost:8080";
    public string ApiKey { get; set; } = "";
    public string GroupId { get; set; } = "grupo-amigos-001";
    public string PlayerId { get; set; } = "jugador-001";
    public string DisplayName { get; set; } = "Jugador";
    public string SavePath { get; set; } = @"C:\Games\Pokemon Anil\Game.rxdata";
    public string RubyExecutablePath { get; set; } = "ruby";
    public int PollIntervalSeconds { get; set; } = 10;

    public static AppSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions.Default) ?? new AppSettings();
    }
}
