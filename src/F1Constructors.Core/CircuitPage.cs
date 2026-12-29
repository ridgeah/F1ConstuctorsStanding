namespace F1Constructors.Core;

public sealed record CircuitPage(
    string CircuitId,
    string CircuitName,
    string? Country,
    string? City,
    int? LengthMetres,
    int? Corners,
    string? LapRecord,
    int? FirstParticipationYear)
{
    public bool IsMissing => string.IsNullOrWhiteSpace(CircuitName);

    public static CircuitPage Missing(string circuitId) =>
        new(circuitId, string.Empty, null, null, null, null, null, null);
}
