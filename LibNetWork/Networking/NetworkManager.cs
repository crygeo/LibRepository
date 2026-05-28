using LibNetWork.Interfaces;
using LibNetWork.Models;

namespace LibNetWork.Networking;

public class NetworkManager : INetworkManager
{
    private readonly PacketProvider _packetProvider;

    // ── Constructores ─────────────────────────────────────────────────────────

    /// <summary>
    /// Constructor principal: inyecta directamente un <see cref="PacketProvider"/>.
    /// Permite cambiar entre <see cref="SharpPcapPacketProvider"/> (recomendado)
    /// y <see cref="SocketsPacketProvider"/> (raw sockets, legacy) sin tocar
    /// el resto del código.
    /// </summary>
    public NetworkManager(PacketProvider packetProvider)
    {
        _packetProvider = packetProvider ?? throw new ArgumentNullException(nameof(packetProvider));
    }

    /// <summary>
    /// Constructor de compatibilidad con raw sockets.
    /// Preferí <see cref="NetworkManager(PacketProvider)"/> con
    /// <see cref="SharpPcapPacketProvider"/> para captura más confiable.
    /// </summary>
    public NetworkManager(IPhotonParser parser, IPacketHandler[] handlers, IPortFilter portFilter)
        : this(new SocketsPacketProvider(BuildParser(parser, handlers), portFilter))
    {
    }

    private static IPhotonParser BuildParser(IPhotonParser parser, IPacketHandler[] handlers)
    {
        var builder = new ReceiverBuilder(parser);
        foreach (var handler in handlers)
            builder.AddHandler(handler);
        return builder.Build();
    }

    public void Start()
    {
        Console.WriteLine("Start Capture");

        _packetProvider.Start();

    }

    public void Stop()
    {
        Console.WriteLine("Stop Capture");

        _packetProvider.Stop();

    }

    public bool IsAnySocketActive()
    {
        return _packetProvider.IsRunning;
    }
}