using LibAlbionData.Interfaces;

namespace LibAlbionData.Core;

public sealed class AlbionGamePathResolver : IPathResolver
{
    // El launcher de Sandbox Interactive crea un subdirectorio "game" dentro del
    // directorio de instalación. Se incluyen variantes con y sin espacio, y en
    // Program Files (x86) y Program Files, para cubrir las instalaciones más comunes.
    // LocalApplicationData cubre el caso de instalación sin permisos de admin.
    private static readonly string[] CommonGameRoots =
    [
        // Variantes con "Albion Online" (con espacio) — instalación estándar del launcher
        @"C:\Program Files (x86)\Albion Online\game",
        @"C:\Program Files\Albion Online\game",

        // Variantes con "AlbionOnline" (sin espacio) — algunas instalaciones antiguas
        @"C:\Program Files (x86)\AlbionOnline\game",
        @"C:\Program Files\AlbionOnline\game",

        // Variantes con subfolder "Sandbox Interactive"
        @"C:\Program Files (x86)\Sandbox Interactive\Albion Online\game",
        @"C:\Program Files\Sandbox Interactive\Albion Online\game",

        // Variantes en LocalApplicationData (instalación sin permisos de administrador)
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Albion Online", "game"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlbionOnline", "game"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sandbox Interactive", "Albion Online", "game"),
    ];

    public bool TryResolve(out string gameRootPath, string dataPath)
    {
        foreach (var candidate in CommonGameRoots)
        {
            try
            {
                gameRootPath = ValidateGameRoot(Path.Combine(candidate, dataPath) );
                return true;
            }
            catch (AlbionGamePathInvalidException)
            {
            }
        }

        gameRootPath = string.Empty;
        return false;
    }
    
    private static string ValidateGameRoot(string gameRootPath)
    {
        if (string.IsNullOrWhiteSpace(gameRootPath))
        {
            throw new AlbionGamePathInvalidException("Albion Online game path is empty.");
        }
        
        if (!File.Exists(gameRootPath))
        {
            throw new AlbionGamePathInvalidException($"Required Albion data file was not found: {gameRootPath}");
        }

        return gameRootPath;
    }

    
}
