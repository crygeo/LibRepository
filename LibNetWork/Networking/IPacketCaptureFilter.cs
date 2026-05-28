namespace LibNetWork.Networking;

/// <summary>
/// Proveedor de filtro BPF (Berkeley Packet Filter) para captura de paquetes.
///
/// BPF es el estándar de filtrado a nivel de driver que usan Wireshark,
/// SharpPcap y tcpdump. La expresión se evalúa en el kernel antes de
/// que el paquete llegue a user-space — es extremadamente eficiente.
///
/// Implementaciones disponibles:
///   <see cref="AlbionServerFilter"/> — filtra por IP de servidores de Albion Online.
///
/// Sintaxis de referencia rápida:
///   "udp"                           → solo UDP
///   "host 1.2.3.4"                  → IP origen o destino
///   "net 5.188.125.0/24"            → subred completa
///   "port 5056"                     → puerto específico
///   "net X or net Y"                → múltiples condiciones
/// </summary>
public interface IPacketCaptureFilter
{
    /// <summary>Expresión BPF que se pasa directamente a SharpPcap.</summary>
    string BpfFilter { get; }
}
