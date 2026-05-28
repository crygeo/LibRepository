namespace LibNavegation.Interfaces;

/// <summary>
/// Contrato de historial de navegación tipo browser.
///
/// Permite a cualquier host de navegación exponer pila de atrás/adelante sin
/// acoplarse a una implementación concreta. LibNavegation no depende de WPF,
/// por lo que las propiedades son simples booleans — el host las vinculará a
/// <c>CanExecute</c> de sus comandos.
/// </summary>
public interface INavHistory
{
    /// <summary>Hay al menos una entrada a la que retroceder.</summary>
    bool CanGoBack    { get; }

    /// <summary>Hay al menos una entrada a la que avanzar.</summary>
    bool CanGoForward { get; }

    /// <summary>Navega a la entrada anterior en el historial.</summary>
    void GoBack();

    /// <summary>Navega a la siguiente entrada en el historial.</summary>
    void GoForward();
}
