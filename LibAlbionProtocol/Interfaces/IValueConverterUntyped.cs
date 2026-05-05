namespace LibAlbionProtocol.Interfaces;

/// <summary>
/// Non-generic bridge for <see cref="IValueConverter{T}"/> used in the hot path.
///
/// Why this exists:
/// The cache stores converters as <see cref="IValueConverterUntyped"/> so the
/// dispatch in <see cref="ModelHandler"/> requires zero generics, no DynamicInvoke,
/// and no boxing beyond the unavoidable object boundaries of the packet dictionary.
/// </summary>
public interface IValueConverterUntyped
{
    /// <summary>
    /// Converts <paramref name="rawValue"/> to the converter's output type, boxed as object.
    /// Returns <c>null</c> on failure; the caller decides whether to skip or throw.
    /// </summary>
    object? Convert(object rawValue);
}