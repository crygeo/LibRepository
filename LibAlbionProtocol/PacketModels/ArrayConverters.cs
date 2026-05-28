using LibAlbionProtocol.Interfaces;

namespace LibAlbionProtocol.PacketModels;

/// <summary>
/// Converters de arrays para usar con <c>[Parse(key, typeof(XxxConverter))]</c>.
///
/// Protocol18Deserializer ya entrega arrays tipados desde el wire format;
/// estos converters simplemente castean el boxed <c>object</c> al tipo correcto.
/// Son stateless (requerimiento de PropertyAccessorCache — una instancia por tipo).
/// </summary>

public sealed class ShortArrayConverter : IValueConverter<short[]>
{
    public short[]? Convert(object rawValue)
    {
        if (rawValue is short[] s) return s;
        // Albion a veces manda int[] en lugar de short[] para IDs
        if (rawValue is int[] ints) return ints.Select(x => (short)x).ToArray();
        return null;
    }
}

public sealed class ByteArrayConverter : IValueConverter<byte[]>
{
    public byte[]? Convert(object rawValue) => rawValue as byte[];
}

public sealed class BoolArrayConverter : IValueConverter<bool[]>
{
    public bool[]? Convert(object rawValue) => rawValue as bool[];
}

public sealed class IntArrayConverter : IValueConverter<int[]>
{
    public int[]? Convert(object rawValue)
    {
        if (rawValue is int[] i) return i;
        if (rawValue is short[] s) return s.Select(x => (int)x).ToArray();
        return null;
    }
}

/// <summary>
/// Converter para Key 2 del evento 151 (FullAchievementInfo).
///
/// Toma el <c>short[]</c> de IDs y crea un <c>PlayerAchievementEntry[]</c> con
/// <see cref="PlayerAchievementEntry.Index"/> y <see cref="PlayerAchievementEntry.Id"/>
/// pre-populados.
///
/// Los campos restantes (<c>Level</c>, <c>LearningPointsEnabled</c>,
/// <c>TrackingEnabled</c>)
/// se completan en <see cref="FullAchievementInfoModel"/>'s constructor a partir
/// de los otros keys del evento, una vez que el sistema <c>[Parse]</c> los procesó todos.
/// </summary>
public sealed class PlayerAchievementEntryConverter : IValueConverter<PlayerAchievementEntry[]>
{
    public PlayerAchievementEntry[]? Convert(object rawValue)
    {
        short[]? ids = rawValue switch
        {
            short[] s => s,
            int[]   i => i.Select(x => (short)x).ToArray(),
            _         => null
        };

        if (ids is null) return null;

        var result = new PlayerAchievementEntry[ids.Length];
        for (int i = 0; i < ids.Length; i++)
            result[i] = new PlayerAchievementEntry { Index = i, Id = ids[i] };

        return result;
    }
}
