using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LibAlbionProtocol.Models;
using LibNetWork.Interfaces;
using LibNetWork.Models;

namespace LibAlbionDebug;

/// <summary>
/// Handler especializado para el evento 151 (FullAchievementInfo).
///
/// Escribe el payload crudo del packet en un archivo separado:
///   %APPDATA%\AlbionApp\Logs\achievement_raw_HH-mm-ss-fff.json
///
/// Solo loguea cuando llega el evento 151 — ignora todos los demás.
/// Registrarlo ADEMÁS de los debug loggers normales:
/// <code>
///   albionParser.AddHandler(new FullAchievementInfoDetailLogger());
/// </code>
/// </summary>
public sealed class FullAchievementInfoDetailLogger : PacketHandler<EventPacket>
{
    private const short TargetCode = 151;

    private readonly string _logDir;

    public FullAchievementInfoDetailLogger()
    {
        _logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlbionApp", "Logs");
        Directory.CreateDirectory(_logDir);
    }

    protected override Task OnHandleAsync(EventPacket packet)
    {
        if (packet.EventCode != TargetCode)
            return NextAsync(packet);

        try
        {
            WriteDetailLog(packet);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AchievementDetailLogger] Error: {ex.Message}");
        }

        return NextAsync(packet);
    }

    // ── Escritura JSON ────────────────────────────────────────────────────────

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented         = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private void WriteDetailLog(EventPacket packet)
    {
        var timestamp = DateTime.Now;
        var path = Path.Combine(_logDir, $"achievement_raw_{timestamp:HH-mm-ss-fff}.json");

        var doc = new
        {
            capturedAt = timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
            eventCode  = packet.EventCode,
            parameters = packet.Parameters
                .OrderBy(pair => pair.Key)
                .Select(pair => new
                {
                    key = pair.Key,
                    valueType = pair.Value.GetType().FullName,
                    value = NormalizeValue(pair.Value)
                })
                .ToArray()
        };

        var json = JsonSerializer.Serialize(doc, JsonOpts);
        File.WriteAllText(path, json, Encoding.UTF8);

        Console.WriteLine($"[AchievementInfo] raw event 151 → {path}");
    }

    private static object? NormalizeValue(object? value)
    {
        if (value is null) return null;

        if (value is Array array)
        {
            var items = new object?[array.Length];
            for (var i = 0; i < array.Length; i++)
                items[i] = NormalizeValue(array.GetValue(i));
            return items;
        }

        return value;
    }
}
