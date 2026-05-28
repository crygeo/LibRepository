namespace LibNetWork.Networking;

/// <summary>
/// Filtro BPF que acepta solo tráfico UDP de/hacia los servidores de Albion Online.
///
/// Redes conocidas:
///   Americas : 5.188.125.0/24
///   Asia     : 5.45.187.0/24
///   Europe   : 193.169.238.0/24
///
/// El filtro por IP de servidor es más robusto que filtrar por puerto de proceso
/// porque no depende de cuándo el proceso abre sus sockets — captura el primer
/// paquete del burst de login (FullAchievementInfo, JoinFinished, etc.).
/// </summary>
public sealed class AlbionServerFilter : IPacketCaptureFilter
{
    private const string Americas = "net 5.188.125.0/24";
    private const string Asia     = "net 5.45.187.0/24";
    private const string Europe   = "net 193.169.238.0/24";

    /// <inheritdoc/>
    public string BpfFilter { get; } =
        $"udp and ({Americas} or {Asia} or {Europe})";
}
