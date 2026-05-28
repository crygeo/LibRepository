using System.Collections.Concurrent;
using System.Xml.Linq;
using LibAlbionData.Core;
using LibAlbionData.Interfaces;
using LibServiceLifecycle;

namespace LibAlbionData;

/// <summary>
/// Servicio raíz del ecosistema Albion.
///
/// Responsabilidad única: cargar los archivos cifrados del juego y entregarlos
/// como <see cref="XDocument"/> en memoria. No parsea ni transforma datos —
/// eso es responsabilidad exclusiva de los servicios hoja.
///
/// Ciclo de vida:
///   <c>OnStartAsync</c>  — valida la ruta del juego y carga TODOS los archivos
///     definidos en <see cPaths.Path.All"/> en el cache en memoria.
///   <c>OnStopAsync</c>   — limpia el cache.
///   <c>OnRelogAsync</c>  — limpia el cache y recarga todos los archivos (override
///     del comportamiento por defecto Stop+Start para ser más explícito).
///
/// Uso:
///   Después de <c>StartAsync</c>, los servicios hoja llaman a
///   <see cref="GetXDocument"/> — operación síncrona O(1) desde el cache.
///   No hay IO después del startup.
///
/// Thread-safety:
///   <see cref="ConcurrentDictionary"/> permite lecturas simultáneas desde
///   múltiples servicios sin contención.
/// </summary>
public sealed class AlbionData : ServiceBase
{
    private readonly IPathResolver _pathResolver;
    private readonly IFileReader   _fileReader;

    private readonly ConcurrentDictionary<GameDataPath, XDocument> _cache = new();

    // ── IAlbionService ────────────────────────────────────────────────────────

    public override string ServiceName => "AlbionData";

    // ── Constructores ─────────────────────────────────────────────────────────

    public AlbionData()
        : this(new AlbionGamePathResolver(), new AlbionGameFileReader())
    {
    }

    internal AlbionData(
        IPathResolver pathResolver,
        IFileReader   fileReader
        )
    {
        _pathResolver = pathResolver;
        _fileReader   = fileReader;

    }


    // ── API pública ───────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna el <see cref="XDocument"/> del archivo especificado desde el cache.
    /// Operación síncrona O(1) — el archivo ya fue cargado en <c>OnStartAsync</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si el servicio no está en estado On.</exception>
    /// <exception cref="KeyNotFoundException">Si el path no está en <Pathscref="Path.All"/>
    /// (no debería ocurrir en uso normal).</exception>
    public XDocument GetXDocument(GameDataPath gameDataPath)
    {
        EnsureOn();

        if (_cache.TryGetValue(gameDataPath, out var doc))
            return doc;

        throw new KeyNotFoundException(
            $"[{ServiceName}] XDocument no encontrado en cache para '{gameDataPath}'. " +
            $"Asegúrate de que '{gameDataPath}' está en Paths.All.");
    }

    // ── AlbionServiceBase: ciclo de vida ──────────────────────────────────────

    protected override async Task OnStartAsync(CancellationToken ct)
    {
        SetProgress(0);

        var paths = new List<(GameDataPath Path, string FullPath)>();

        // ── Validación previa (fail-fast) ─────────────────────────

        foreach (var entry in GameDataPath.All.Values)
        {
            if (!_pathResolver.TryResolve(out var fullPath, entry.RelativePath))
                throw new AlbionGamePathInvalidException(
                    $"El archivo '{entry.RelativePath}' no se encontró en ninguna ruta de instalación conocida. " +
                    $"Asegúrate de que Albion Online está instalado o configura la ruta manualmente.");

            paths.Add((entry, fullPath));
        }

        SetProgress(10);

        // ── Carga ─────────────────────────────────────────────────

        var total = paths.Count;

        for (var i = 0; i < total; i++)
        {
            ct.ThrowIfCancellationRequested();

            var (path, fullPath) = paths[i];

            await LoadAndCacheAsync(path, fullPath, ct)
                .ConfigureAwait(false);

            var progress = 10 + ((i + 1) * 90 / total);

            SetProgress(progress);
        }

        SetProgress(100);
    }

    protected override Task OnStopAsync(CancellationToken ct)
    {
        _cache.Clear();
        return Task.CompletedTask;
    }

    /// <summary>
    /// En Relog: limpiar cache y recargar todos los archivos.
    /// Sobreescribe el comportamiento por defecto (Stop+Start) para
    /// ser explícito en el log y el progreso.
    /// </summary>
    protected override async Task OnRelogAsync(CancellationToken ct)
    {
        SetProgress(0);
        _cache.Clear();
        SetProgress(5);
        await OnStartAsync(ct).ConfigureAwait(false);
    }

    // ── Helpers privados ──────────────────────────────────────────────────────

    private async Task LoadAndCacheAsync(
        GameDataPath path,
        string fullPath,
        CancellationToken ct)
    {
        var doc = await _fileReader
            .ReadEncryptedXmlAsync(fullPath, ct)
            .ConfigureAwait(false);

        _cache[path] = doc;
    }
    
    private void EnsureOn()
    {
        if (State is not ServiceState.On)
            throw new InvalidOperationException(
                $"[{ServiceName}] no está activo (estado: {State}). Llama StartAsync primero.");
    }
    

    
}
