namespace LibAlbionProtocol.Interfaces;

/// <summary>
/// Wraps a typed <see cref="IValueConverter{T}"/> behind <see cref="IValueConverterUntyped"/>.
/// One instance is created per converter type at cache-build time and reused forever.
/// Implementations of <see cref="IValueConverter{T}"/> must therefore be stateless.
/// </summary>
internal sealed class ValueConverterAdapter<T> : IValueConverterUntyped
{
    private readonly IValueConverter<T> _inner;

    public ValueConverterAdapter(IValueConverter<T> inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public object? Convert(object rawValue) => _inner.Convert(rawValue);
}