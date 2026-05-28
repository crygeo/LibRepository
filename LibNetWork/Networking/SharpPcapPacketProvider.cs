using PacketDotNet;
using SharpPcap;
using LibNetWork.Interfaces;
using LibNetWork.Models;

namespace LibNetWork.Networking;

/// <summary>
/// Proveedor de paquetes basado en SharpPcap + NpCap.
///
/// Ventajas sobre <see cref="SocketsPacketProvider"/> (raw sockets):
/// <list type="bullet">
///   <item>Captura a nivel de driver — ve el primer paquete del burst de login
///         sin race condition.</item>
///   <item>Filtra por IP de servidor Albion vía BPF, no por puertos de proceso.
///         No pierde paquetes mientras el resolver cachea puertos.</item>
///   <item>Auto-selección de interfaz: abre todas al inicio y, al recibir el
///         primer paquete Albion, cierra el resto. Funciona igual con WiFi,
///         Ethernet o VPN sin configuración extra.</item>
///   <item>No requiere "Ejecutar como administrador" — solo necesita NpCap
///         instalado (https://npcap.com, gratuito).</item>
/// </list>
///
/// Prerrequisito: NpCap debe estar instalado en el sistema.
/// Verificar con <see cref="IsNpCapInstalled"/> antes de usar.
/// </summary>
public sealed class SharpPcapPacketProvider : PacketProvider, IDisposable
{
    private readonly IPhotonParser     _parser;
    private readonly string            _bpfFilter;

    private CaptureDeviceList?  _devices;
    private ICaptureDevice?        _activeDevice;      // interfaz que recibió el primer paquete
    private bool                _isRunning;
    private bool                _cleanedUpDevices;
    private readonly object     _cleanupLock = new();

    public override bool IsRunning => _isRunning;

    // ── Constructor ───────────────────────────────────────────────────────────

    public SharpPcapPacketProvider(IPhotonParser parser, IPacketCaptureFilter filter)
        : this(parser, filter.BpfFilter) { }

    public SharpPcapPacketProvider(IPhotonParser parser, string bpfFilter)
    {
        _parser    = parser    ?? throw new ArgumentNullException(nameof(parser));
        _bpfFilter = bpfFilter ?? throw new ArgumentNullException(nameof(bpfFilter));
    }

    // ── Ciclo de vida ─────────────────────────────────────────────────────────

    public override void Start()
    {
        if (_isRunning) return;

        if (!IsNpCapInstalled())
        {
            Console.WriteLine("[SharpPcap] NpCap no está instalado. " +
                              "Descargalo en https://npcap.com (gratuito).");
            return;
        }

        _devices           = CaptureDeviceList.New();
        _cleanedUpDevices  = false;
        _activeDevice      = null;

        if (_devices.Count == 0)
        {
            Console.WriteLine("[SharpPcap] No se encontraron interfaces de red.");
            return;
        }

        // Abre todas las interfaces — al llegar el primer paquete Albion,
        // cerramos las que no lo recibieron (auto-selección de interfaz activa).
        foreach (var device in _devices)
        {
            try
            {
                device.OnPacketArrival += PacketHandler;
                device.Open(new DeviceConfiguration
                {
                    Mode        = DeviceModes.None,
                    ReadTimeout = 5000
                });
                device.Filter = _bpfFilter;
                device.StartCapture();

                Console.WriteLine($"[SharpPcap] Escuchando en: {device.Description}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SharpPcap] No se pudo abrir {device.Name}: {ex.Message}");
            }
        }

        _isRunning = true;
        Console.WriteLine($"[SharpPcap] Captura iniciada — filtro: {_bpfFilter}");
    }

    public override void Stop()
    {
        _isRunning = false;
        CloseAllDevices();
        Console.WriteLine("[SharpPcap] Captura detenida.");
    }

    // ── Handler de paquetes ───────────────────────────────────────────────────

    private void PacketHandler(object? sender, PacketCapture e)
    {
        if (!_isRunning) return;

        try
        {
            var raw    = e.GetPacket();
            var parsed = Packet.ParsePacket(raw.LinkLayerType, raw.Data);
            var udp    = parsed.Extract<UdpPacket>();

            if (udp == null) return;

            // Auto-selección: en cuanto recibimos el primer paquete Albion,
            // cerramos todas las otras interfaces para evitar duplicados.
            // (WiFi + Ethernet abiertos simultáneamente producirían paquetes dobles.)
            AutoSelectDevice(e.Device);

            _parser.ReceivePacket(udp.PayloadData);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SharpPcap] Error procesando paquete: {ex.Message}");
        }
    }

    // ── Auto-selección de interfaz ────────────────────────────────────────────

    private void AutoSelectDevice(ICaptureDevice arrivedOn)
    {
        lock (_cleanupLock)
        {
            if (_cleanedUpDevices) return;
            _cleanedUpDevices = true;
            _activeDevice     = arrivedOn;
        }

        Console.WriteLine($"[SharpPcap] Primer paquete Albion en: {arrivedOn.Description} " +
                          $"— cerrando otras interfaces.");

        if (_devices == null) return;

        foreach (var device in _devices)
        {
            if (ReferenceEquals(device, arrivedOn)) continue;

            var toClose = device;
            Task.Run(() =>
            {
                try { CloseDevice(toClose); }
                catch (Exception ex)
                {
                    Console.WriteLine($"[SharpPcap] Error cerrando {toClose.Name}: {ex.Message}");
                }
            });
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void CloseDevice(ICaptureDevice device)
    {
        try { device.StopCapture(); } catch { /* ignorar */ }
        try { device.Close();       } catch { /* ignorar */ }
    }

    private void CloseAllDevices()
    {
        if (_devices == null) return;
        foreach (var device in _devices)
        {
            device.OnPacketArrival -= PacketHandler;
            CloseDevice(device);
        }
    }

    // ── NpCap ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Verifica si NpCap está instalado buscando su DLL en el sistema.
    /// NpCap es gratuito y no requiere reinicio: https://npcap.com
    /// </summary>
    public static bool IsNpCapInstalled()
    {
        try
        {
            // Intento de enumeración — falla si NpCap no está instalado
            var devices = CaptureDeviceList.Instance;
            return true;
        }
        catch
        {
            return false;
        }
    }

    // ── IDisposable ───────────────────────────────────────────────────────────

    public void Dispose() => Stop();
}
