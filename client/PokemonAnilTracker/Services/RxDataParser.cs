using System.Diagnostics;
using System.IO;
using System.Text.Json;
using PokemonAnilTracker.Models;

namespace PokemonAnilTracker.Services;

public sealed class RxDataParser
{
    private readonly string _rubyExecutablePath;

    public RxDataParser(string rubyExecutablePath)
    {
        _rubyExecutablePath = rubyExecutablePath;
    }

    public async Task<GameState> ParseAsync(string savePath)
    {
        var parserPath = Path.Combine(AppContext.BaseDirectory, "Parser", "parse_save.rb");
        if (!File.Exists(parserPath))
        {
            parserPath = Path.Combine(AppContext.BaseDirectory, "parse_save.rb");
        }

        if (!File.Exists(parserPath))
        {
            throw new FileNotFoundException("No encuentro parse_save.rb.", parserPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _rubyExecutablePath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add(parserPath);
        startInfo.ArgumentList.Add(savePath);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("No se pudo iniciar Ruby.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();
        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Ruby parser fallo: {stderr}");
        }

        return JsonSerializer.Deserialize<GameState>(stdout, JsonOptions.Default)
               ?? throw new InvalidOperationException("El parser no devolvio un GameState valido.");
    }
}

