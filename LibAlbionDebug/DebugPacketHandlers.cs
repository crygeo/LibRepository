using LibAlbionProtocol.Models;
using LibNetWork.Interfaces;
using LibNetWork.Models;

namespace LibAlbionDebug;

/// <summary>
/// Tres handlers transparentes (log + chain-through) para interceptar todo el
/// tráfico Albion antes de que llegue a los handlers reales.
///
/// Cada uno loguea su tipo de paquete y delega al siguiente via NextAsync —
/// no rompen el pipeline existente.
/// </summary>

public sealed class DebugEventLogger : PacketHandler<EventPacket>
{
    private readonly PacketLogWriter _writer;

    public DebugEventLogger(PacketLogWriter writer)
        => _writer = writer ?? throw new ArgumentNullException(nameof(writer));

    protected override Task OnHandleAsync(EventPacket packet)
    {
        var name = Enum.IsDefined(typeof(EventCodes), (int)packet.EventCode)
            ? ((EventCodes)packet.EventCode).ToString()
            : "Unknown";

        _writer.WriteEvent(packet.EventCode, name, packet.Parameters);
        return NextAsync(packet);
    }
}

public sealed class DebugRequestLogger : PacketHandler<RequestPacket>
{
    private readonly PacketLogWriter _writer;

    public DebugRequestLogger(PacketLogWriter writer)
        => _writer = writer ?? throw new ArgumentNullException(nameof(writer));

    protected override Task OnHandleAsync(RequestPacket packet)
    {
        var name = Enum.IsDefined(typeof(OperationCodes), (int)packet.OperationCode)
            ? ((OperationCodes)packet.OperationCode).ToString()
            : "Unknown";

        _writer.WriteRequest(packet.OperationCode, name, packet.Parameters);
        return NextAsync(packet);
    }
}

public sealed class DebugResponseLogger : PacketHandler<ResponsePacket>
{
    private readonly PacketLogWriter _writer;

    public DebugResponseLogger(PacketLogWriter writer)
        => _writer = writer ?? throw new ArgumentNullException(nameof(writer));

    protected override Task OnHandleAsync(ResponsePacket packet)
    {
        var name = Enum.IsDefined(typeof(OperationCodes), (int)packet.OperationCode)
            ? ((OperationCodes)packet.OperationCode).ToString()
            : "Unknown";

        _writer.WriteResponse(packet.OperationCode, name, packet.Parameters);
        return NextAsync(packet);
    }
}
