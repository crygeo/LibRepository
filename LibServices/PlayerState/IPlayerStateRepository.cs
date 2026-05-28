namespace LibServices.PlayerState;

public interface IPlayerStateRepository
{
    PlayerState Load();
    void Save(PlayerState state);
}
