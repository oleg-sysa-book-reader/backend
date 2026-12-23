using BookReader.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;

[TestFixture]
public class MemoryCacheServiceTests
{
    [Test]
    public async Task SetBatchAsync_ShouldStoreAllValuesAndRemoveAsync_ShouldClearValue()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var service = new MemoryCacheService(memoryCache);

        await service.SetBatchAsync(new Dictionary<string, string>
        {
            ["first"] = "one",
            ["second"] = "two"
        });

        Assert.That(await service.GetAsync<string>("first"), Is.EqualTo("one"));
        Assert.That(await service.GetAsync<string>("second"), Is.EqualTo("two"));

        await service.RemoveAsync("first");

        Assert.That(await service.GetAsync<string>("first"), Is.Null);
    }
}
