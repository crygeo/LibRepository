namespace LibServices.PlayerState;

/// <summary>
/// Mantiene el estado del jugador en memoria y persiste los cambios automáticamente.
///
/// Uso:
///   var service = new PlayerStateService();        // carga desde disco
///   var all     = service.Achievements;            // leer lista
///   service.Apply(entries);                        // reemplazar y guardar
///
/// La app es responsable de resolver OrdinalId → string Id antes de llamar Apply.
/// </summary>
public sealed class PlayerStateService
{
    private readonly IPlayerStateRepository _repo;
    private PlayerState _current;

    public PlayerStateService() : this(new PlayerStateRepository()) { }

    public PlayerStateService(IPlayerStateRepository repo)
    {
        _repo    = repo;
        _current = repo.Load();
    }

    public IReadOnlyList<SavedAchievement> Achievements => _current.Achievements;

    /// <summary>
    /// Reemplaza la lista completa de achievements y guarda en disco.
    /// Llamar cuando llega el evento FullAchievementInfo (código 151)
    /// con las entradas ya resueltas a string Id.
    /// </summary>
    public void Apply(IEnumerable<SavedAchievement> achievements)
    {
        _current.Achievements = achievements.ToList();
        _repo.Save(_current);
    }
}
