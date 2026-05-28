using System.Runtime.InteropServices;
using LibNetWork.Interfaces;

namespace LibAlbionDebug;

/// <summary>
/// Facade que agrupa el <see cref="PacketLogWriter"/> y los tres handlers de
/// debug en un único objeto de ciclo de vida.
///
/// Abre automáticamente una ventana de consola para WPF/WinExe donde
/// Console.WriteLine es visible en tiempo real.
///
/// Orden correcto en NetworkManager (real handlers ANTES = chain los llama DESPUÉS):
/// <code>
///     var networkManager = new NetworkManager(
///         albionParser,
///         [eventHandler, requestHandler, responseHandler, ..debugger.Handlers],
///         portFilter);
/// </code>
/// </summary>
public sealed class PacketDebugger : IDisposable
{
    [DllImport("kernel32.dll")] private static extern bool AllocConsole();
    [DllImport("kernel32.dll")] private static extern bool FreeConsole();

    /// <summary>Ruta completa del archivo de log activo.</summary>
    public string LogPath => _writer.LogPath;

    /// <summary>
    /// Los tres handlers para inyectar en el array de NetworkManager.
    /// Deben ir AL FINAL del array (= primeros en el chain de HandlersCollection).
    /// </summary>
    public IPacketHandler[] Handlers { get; }

    private readonly PacketLogWriter _writer;
    private readonly bool _consoleAllocated;

    public PacketDebugger()
    {
        // Abre una consola real para apps WPF (WinExe no tiene consola por defecto).
        // Sin esto, Console.WriteLine va al vacío.
        _consoleAllocated = AllocConsole();

        _writer = new PacketLogWriter();

        Console.WriteLine("══════════════════════════════════════════");
        Console.WriteLine("  AlbionApp — Packet Debug Console");
        Console.WriteLine($"  Log → {_writer.LogPath}");
        Console.WriteLine("══════════════════════════════════════════");
        Console.WriteLine();

        Handlers = [
            new DebugEventLogger(_writer),
            new DebugRequestLogger(_writer),
            new DebugResponseLogger(_writer)
        ];
    }

    public void Dispose()
    {
        _writer.Dispose();
        if (_consoleAllocated) FreeConsole();
    }
}
