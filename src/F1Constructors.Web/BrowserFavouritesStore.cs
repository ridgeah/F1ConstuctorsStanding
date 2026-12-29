using System.Text.Json;
using F1Constructors.Core;
using Microsoft.JSInterop;

namespace F1Constructors.Web;

public sealed class BrowserFavouritesStore : IFavouritesStore
{
    private const string Key = "gridline.favourites";
    private readonly IJSRuntime _js;
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public BrowserFavouritesStore(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<FavouritesSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("gridlineStorage.get", Key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return FavouritesSnapshot.Empty;
            }

            return JsonSerializer.Deserialize<FavouritesSnapshot>(json, _json) ?? FavouritesSnapshot.Empty;
        }
        catch (Exception)
        {
            return FavouritesSnapshot.Empty;
        }
    }

    public async Task<FavouritesSnapshot> ToggleDriverAsync(
        string driverId,
        CancellationToken cancellationToken = default)
    {
        var current = await GetAsync(cancellationToken);
        var drivers = current.DriverIds.ToList();
        Toggle(drivers, driverId);
        var next = current with { DriverIds = drivers };
        await SaveAsync(next);
        return next;
    }

    public async Task<FavouritesSnapshot> ToggleTeamAsync(
        string teamId,
        CancellationToken cancellationToken = default)
    {
        var current = await GetAsync(cancellationToken);
        var teams = current.TeamIds.ToList();
        Toggle(teams, teamId);
        var next = current with { TeamIds = teams };
        await SaveAsync(next);
        return next;
    }

    private async Task SaveAsync(FavouritesSnapshot snapshot)
    {
        var json = JsonSerializer.Serialize(snapshot, _json);
        try
        {
            await _js.InvokeVoidAsync("gridlineStorage.set", Key, json);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static void Toggle(List<string> ids, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        if (!ids.Remove(id))
        {
            ids.Add(id);
        }
    }
}
