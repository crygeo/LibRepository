using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using LibAlbionData.Interfaces;

namespace LibAlbionData.Core;

public sealed class AlbionGameFileReader : IFileReader
{
    private static readonly byte[] Key = [48, 239, 114, 71, 66, 242, 4, 50];
    private static readonly byte[] Iv = [14, 166, 220, 137, 219, 237, 220, 79];

    public async Task<XDocument> ReadEncryptedXmlAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var xml = await ReadEncryptedTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        return XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
    }

    public async Task<string> ReadEncryptedTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var encrypted = await File.ReadAllBytesAsync(filePath, cancellationToken).ConfigureAwait(false);

        using var des = DES.Create();
        des.Mode = CipherMode.CBC;
        des.Key = Key;
        des.IV = Iv;

        var decrypted = des.CreateDecryptor().TransformFinalBlock(encrypted, 0, encrypted.Length);

        await using var decryptedStream = new MemoryStream(decrypted);
        await using var gzipStream = new GZipStream(decryptedStream, CompressionMode.Decompress);
        await using var output = new MemoryStream();
        await gzipStream.CopyToAsync(output, cancellationToken).ConfigureAwait(false);

        var bytes = RemoveUtf8Bom(output.ToArray());
        return RemoveInvalidControlCharacters(Encoding.UTF8.GetString(bytes));
    }

    private static byte[] RemoveUtf8Bom(byte[] bytes)
    {
        return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
            ? bytes[3..]
            : bytes;
    }

    private static string RemoveInvalidControlCharacters(string input)
    {
        return new string(input.Where(c => !char.IsControl(c) || char.IsWhiteSpace(c)).ToArray());
    }
}
