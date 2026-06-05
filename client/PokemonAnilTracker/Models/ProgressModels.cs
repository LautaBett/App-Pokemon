namespace PokemonAnilTracker.Models;

public sealed class ProgressPayload
{
    public string GroupId { get; set; } = "";
    public string PlayerId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string SaveFileHash { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public GameState Game { get; set; } = new();
}

public sealed class GameState
{
    public string Version { get; set; } = "pokemon-anil";
    public int PlayTimeSeconds { get; set; }
    public int Badges { get; set; }
    public int PokedexSeen { get; set; }
    public int PokedexOwned { get; set; }
    public string MapName { get; set; } = "Desconocido";
    public int Money { get; set; }
    public List<PartyEntry> Party { get; set; } = [];
    public List<string> ExtractedNotes { get; set; } = [];
}

public sealed class PartyEntry
{
    public string Species { get; set; } = "???";
    public int Level { get; set; }
    public string Gender { get; set; } = "";
    public bool Shiny { get; set; }
}

public sealed class GroupProgressResponse
{
    public string GroupId { get; set; } = "";
    public List<ProgressPayload> Players { get; set; } = [];
}

public sealed class PlayerProgressViewModel
{
    public PlayerProgressViewModel(ProgressPayload payload)
    {
        DisplayName = payload.DisplayName;
        LastSeenAt = payload.LastSeenAt;
        Game = payload.Game;
    }

    public string DisplayName { get; }
    public DateTimeOffset LastSeenAt { get; }
    public GameState Game { get; }

    public string PlayTimeLabel
    {
        get
        {
            var time = TimeSpan.FromSeconds(Game.PlayTimeSeconds);
            return $"{(int)time.TotalHours:00}:{time.Minutes:00}";
        }
    }

    public string PokedexLabel => $"{Game.PokedexOwned}/{Game.PokedexSeen}";

    public string PartyLabel
    {
        get
        {
            if (Game.Party.Count == 0)
            {
                return "-";
            }

            return string.Join(", ", Game.Party.Select(p => $"{p.Species} Lv.{p.Level}"));
        }
    }

    public string LastSeenLabel
    {
        get
        {
            if (LastSeenAt == default)
            {
                return "-";
            }

            return LastSeenAt.ToLocalTime().ToString("dd/MM HH:mm");
        }
    }
}

