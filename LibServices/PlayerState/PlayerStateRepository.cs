using System.Text.Json;

namespace LibServices.PlayerState;

public sealed class PlayerStateRepository : IPlayerStateRepository
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AlbionApp",
        "player_state.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented        = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public PlayerState Load()
    {
        if (!File.Exists(FilePath))
            return new PlayerState();

        try
        {
            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<PlayerState>(json, JsonOptions)
                   ?? new PlayerState();
        }
        catch
        {
            return new PlayerState();
        }
    }

    public void Save(PlayerState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(FilePath, json);
    }
}
