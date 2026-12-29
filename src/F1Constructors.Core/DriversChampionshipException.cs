namespace F1Constructors.Core;

public sealed class DriversChampionshipException : Exception
{
    public DriversChampionshipException(string message)
        : base(message)
    {
    }

    public DriversChampionshipException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
