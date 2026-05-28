namespace LibAlbionData.Core;

public class AlbionDataException : Exception
{
    public AlbionDataException(string message) : base(message)
    {
    }

    public AlbionDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public sealed class AlbionGamePathNotFoundException : AlbionDataException
{
    public AlbionGamePathNotFoundException()
        : base("Albion Online game path could not be resolved. Configure the path explicitly.")
    {
    }
}

public sealed class AlbionGamePathInvalidException : AlbionDataException
{
    public AlbionGamePathInvalidException(string message) : base(message)
    {
    }
}
