using System.Xml.Linq;

namespace LibAlbionData.Interfaces;

public interface IFileReader
{
    Task<string> ReadEncryptedTextAsync(string filePath, CancellationToken cancellationToken = default);
    Task<XDocument> ReadEncryptedXmlAsync(string filePath, CancellationToken cancellationToken = default);
}