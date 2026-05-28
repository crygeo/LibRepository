namespace LibAlbionData.Interfaces;

public interface IPathResolver
{
    bool TryResolve(out string gameRootPath, string dataPath);
}