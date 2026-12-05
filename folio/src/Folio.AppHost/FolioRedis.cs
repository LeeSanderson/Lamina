namespace Folio.AppHost;

internal static class FolioRedis
{
    // Pinned so start-up time and behaviour can't change without a code change.
    private const string ImageTag = "8.6.7";

    internal static IResourceBuilder<RedisResource> AddFolioRedis(this IDistributedApplicationBuilder builder, string name) =>
        builder.AddRedis(name).WithImageTag(ImageTag);
}
