namespace Aipkgm.Packaging;

public sealed class AipkgPackagingException : Exception
{
    public AipkgPackagingException(string message)
        : base(message)
    {
    }

    public AipkgPackagingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
