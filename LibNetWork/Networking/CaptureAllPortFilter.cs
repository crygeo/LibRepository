using LibNetWork.Interfaces;

namespace LibNetWork.Networking;

/// <summary>
/// Filtro de puertos que acepta TODO el tráfico UDP.
///
/// Solo usar durante debugging para diagnosticar si el problema está en el
/// filtro de puertos. Captura todo el tráfico de todas las aplicaciones de
/// la máquina — puede generar mucho volumen.
///
/// Para activar en App.xaml.cs:
/// <code>
///     var portFilter = new CaptureAllPortFilter();
/// </code>
/// Para volver al filtro normal:
/// <code>
///     var portFilter = new ResolvedPortFilter(portResolver);
/// </code>
/// </summary>
public sealed class CaptureAllPortFilter : IPortFilter
{
    public bool Matches(int sourcePort, int destinationPort) => true;
}
