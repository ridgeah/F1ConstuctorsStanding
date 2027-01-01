namespace F1Constructors.Core;

public interface IOpenF1Client
{
    Task<IReadOnlyDictionary<string, string>> GetHeadshotsByAcronymAsync(
        int season,
        CancellationToken cancellationToken = default);

    Task<string?> FindHeadshotAsync(
        int season,
        string? shortName,
        string? fullName,
        CancellationToken cancellationToken = default);
}
