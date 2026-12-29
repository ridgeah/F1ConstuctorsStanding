using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class FavouritesStoreTests
{
    [Fact]
    public async Task Toggle_persists_across_store_instances_that_share_backing()
    {
        var backing = new MemoryFavouritesBacking();
        var first = new MemoryFavouritesStore(backing);

        await first.ToggleDriverAsync("antonelli");
        await first.ToggleTeamAsync("mercedes");

        var second = new MemoryFavouritesStore(backing);
        var snapshot = await second.GetAsync();

        Assert.Contains("antonelli", snapshot.DriverIds);
        Assert.Contains("mercedes", snapshot.TeamIds);

        await second.ToggleDriverAsync("antonelli");
        var after = await first.GetAsync();
        Assert.DoesNotContain("antonelli", after.DriverIds);
        Assert.Contains("mercedes", after.TeamIds);
    }
}
