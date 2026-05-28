namespace LibServices.PlayerState;

public sealed record SavedAchievement
{
    public required string Id    { get; init; }
    public          int    Level { get; init; }
}
