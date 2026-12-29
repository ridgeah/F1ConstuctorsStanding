namespace F1Constructors.Core;

public sealed class F1ApiException : Exception
{
    public F1ApiException(string message)
        : base(message)
    {
    }

    public F1ApiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
