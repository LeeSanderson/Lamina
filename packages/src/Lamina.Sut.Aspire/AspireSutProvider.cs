using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Lamina.Sut.Aspire;

internal sealed class AspireSutProvider<TAppHost>(string[] args, TimeSpan readyTimeout) : ISutProvider
    where TAppHost : class
{
    public async Task<ISystemUnderTest> StartAsync(CancellationToken ct)
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<TAppHost>(args, ct).ConfigureAwait(false);
        try
        {
            var app = await builder.BuildAsync(ct).ConfigureAwait(false);
            IReadOnlyDictionary<string, string> connectionStrings;
            try
            {
                await app.StartAsync(ct).ConfigureAwait(false);
                connectionStrings = await ResolveConnectionStringsAsync(builder, ct).ConfigureAwait(false);
            }
            catch
            {
                await app.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            return new AspireSut(app, builder, args, connectionStrings, readyTimeout);
        }
        catch
        {
            await builder.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    // Resolved once, after start, when every endpoint has its port; a connection string can't change during the run.
    private static async Task<IReadOnlyDictionary<string, string>> ResolveConnectionStringsAsync(IDistributedApplicationTestingBuilder builder, CancellationToken ct)
    {
        var connectionStrings = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var resource in builder.Resources.OfType<IResourceWithConnectionString>())
        {
            if (await resource.GetConnectionStringAsync(ct).ConfigureAwait(false) is { } connectionString)
            {
                connectionStrings[resource.Name] = connectionString;
            }
        }

        return connectionStrings;
    }
}
