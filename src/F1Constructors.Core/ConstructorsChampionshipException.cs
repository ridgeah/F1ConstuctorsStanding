namespace F1Constructors.Core;

public sealed class ConstructorsChampionshipException : Exception
{
    public ConstructorsChampionshipException(string message)
        : base(message)
    {
    }

    public ConstructorsChampionshipException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
