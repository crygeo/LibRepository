using System.Collections;
using System.IO;
using System.Text;
using LibNetWork.Models;

namespace LibAlbionDebug;

/// <summary>
/// Escribe paquetes capturados de Albion Online a un archivo de texto legible.
///
/// Formato de cada entrada:
/// ──────────────────────────────────────────────────────────
/// [HH:mm:ss.fff] EVENT   149  CharacterStats
///   [  0] int        = 12345
///   [  1] string     = "TuPersonaje"
///   [  2] float[]    = [1.5, 0.8, 2.0, ...]
///   [252] short      = 149
///
/// Archivo: %APPDATA%\AlbionApp\Logs\packets_YYYY-MM-DD_HH-mm-ss.log
/// Thread-safe: las escrituras están protegidas con lock.
/// </summary>
public sealed class PacketLogWriter : IDisposable
{
    private readonly StreamWriter _writer;
    private readonly object _lock = new();
    private bool _disposed;

    /// <summary>Ruta completa del archivo de log activo.</summary>
    public string LogPath { get; }

    public PacketLogWriter()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlbionApp", "Logs");

        Directory.CreateDirectory(dir);

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        LogPath = Path.Combine(dir, $"packets_{timestamp}.log");

        _writer = new StreamWriter(LogPath, append: false, Encoding.UTF8)
        {
            AutoFlush = false
        };

        _writer.WriteLine($"# AlbionApp packet log — sesión {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        _writer.WriteLine($"# Log: {LogPath}");
        _writer.WriteLine();
        _writer.Flush();
    }

    // ── Puntos de entrada ─────────────────────────────────────────────────────

    public void WriteEvent(short code, string codeName, Dictionary<byte, object> parameters)
        => Write("EVENT  ", code, codeName, parameters);

    public void WriteRequest(short code, string codeName, Dictionary<byte, object> parameters)
        => Write("REQUEST", code, codeName, parameters);

    public void WriteResponse(short code, string codeName, Dictionary<byte, object> parameters)
        => Write("RESP   ", code, codeName, parameters);

    // ── Escritura ─────────────────────────────────────────────────────────────

    private void Write(string type, short code, string codeName,
                       Dictionary<byte, object> parameters)
    {
        Console.WriteLine($"{type} - {code} - {codeName} ");
        if (_disposed) return;

        var sb = new StringBuilder(256);
        sb.AppendLine("──────────────────────────────────────────────────────────");
        sb.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] {type} {code,5}  {codeName}");

        foreach (var (key, value) in parameters.OrderBy(p => p.Key))
        {
            var typeName  = GetTypeName(value);
            var formatted = FormatValue(value);
            sb.AppendLine($"  [{key,3}] {typeName,-10} = {formatted}");
        }

        lock (_lock)
        {
            if (_disposed) return;
            _writer.Write(sb.ToString());
            _writer.Flush();
        }
    }

    // ── Formateadores ─────────────────────────────────────────────────────────

    private static string GetTypeName(object? value) => value switch
    {
        null             => "null",
        bool             => "bool",
        byte             => "byte",
        short            => "short",
        int              => "int",
        long             => "long",
        float            => "float",
        double           => "double",
        string           => "string",
        byte[]           => "byte[]",
        bool[]           => "bool[]",
        short[]          => "short[]",
        int[]            => "int[]",
        long[]           => "long[]",
        float[]          => "float[]",
        double[]         => "double[]",
        string[]         => "string[]",
        object[]         => "object[]",
        Hashtable        => "Hashtable",
        IDictionary      => "Dictionary",
        OperationRequest => "OpRequest",
        OperationResponse=> "OpResponse",
        EventData        => "EventData",
        Array            => "Array",
        _                => value.GetType().Name
    };

    private static string FormatValue(object? value) => value switch
    {
        null             => "null",
        bool b           => b ? "true" : "false",
        float f          => f.ToString("G6"),
        double d         => d.ToString("G10"),
        string s         => $"\"{Truncate(s, 120)}\"",
        byte[] bytes     => FormatBytes(bytes),
        bool[] bools     => FormatArray(bools.Select(b => b ? "T" : "F"), bools.Length),
        short[] arr      => FormatArray(arr.Select(x => x.ToString()), arr.Length),
        int[] arr        => FormatArray(arr.Select(x => x.ToString()), arr.Length),
        long[] arr       => FormatArray(arr.Select(x => x.ToString()), arr.Length),
        float[] arr      => FormatArray(arr.Select(x => x.ToString("G6")), arr.Length),
        double[] arr     => FormatArray(arr.Select(x => x.ToString("G10")), arr.Length),
        string[] arr     => FormatArray(arr.Select(x => $"\"{Truncate(x, 40)}\""), arr.Length),
        object[] arr     => FormatArray(arr.Select(FormatValue), arr.Length),
        Array arr        => $"[Array rank={arr.Rank} len={arr.Length}]",
        Hashtable ht     => FormatHashtable(ht),
        IDictionary dict => FormatDict(dict),
        OperationRequest r  => $"OpRequest[code={r.OperationCode}]",
        OperationResponse r => $"OpResponse[code={r.OperationCode} ret={r.ReturnCode}]",
        EventData ev        => $"EventData[code={ev.Code}]",
        // Protocol18CustomType es internal en LibNetWork — acceso mínimo por reflexión
        _ when value.GetType().Name == "Protocol18CustomType"
                         => FormatCustomType(value),
        _                => value.ToString() ?? "?"
    };

    private static string FormatCustomType(object ct)
    {
        var t    = ct.GetType();
        var code = t.GetProperty("TypeCode")?.GetValue(ct);
        var data = t.GetProperty("Data")?.GetValue(ct) as byte[];
        return $"Custom[type={code} {data?.Length ?? 0}bytes]";
    }

    private static string FormatBytes(byte[] bytes)
    {
        const int maxShow = 20;
        var hex = string.Join(" ", bytes.Take(maxShow).Select(b => b.ToString("X2")));
        return bytes.Length <= maxShow
            ? $"[{hex}]"
            : $"[{hex}... ({bytes.Length}bytes)]";
    }

    private static string FormatArray(IEnumerable<string?> items, int total)
    {
        const int maxShow = 12;
        var shown = items.Take(maxShow).ToArray();
        var inner = string.Join(", ", shown);
        return total <= maxShow
            ? $"[{inner}]"
            : $"[{inner}, ...({total})]";
    }

    private static string FormatDict(IDictionary dict)
    {
        const int maxEntries = 8;
        var entries = new List<string>();
        var count = 0;
        foreach (DictionaryEntry entry in dict)
        {
            if (count++ >= maxEntries) { entries.Add("..."); break; }
            entries.Add($"{FormatValue(entry.Key)}: {FormatValue(entry.Value)}");
        }
        return $"{{{string.Join(", ", entries)}}}";
    }

    private static string FormatHashtable(Hashtable ht)
    {
        const int maxEntries = 8;
        var entries = new List<string>();
        var count = 0;
        foreach (DictionaryEntry entry in ht)
        {
            if (count++ >= maxEntries) { entries.Add("..."); break; }
            entries.Add($"{FormatValue(entry.Key)}: {FormatValue(entry.Value)}");
        }
        return $"{{{string.Join(", ", entries)}}}";
    }

    private static string Truncate(string s, int maxLen)
        => s.Length <= maxLen ? s : s[..maxLen] + $"…(+{s.Length - maxLen})";

    // ── IDisposable ───────────────────────────────────────────────────────────

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            _writer.Flush();
            _writer.Dispose();
        }
    }
}
