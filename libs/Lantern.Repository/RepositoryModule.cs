using Azure.Identity;
using Azure.Storage.Blobs;
using Lantern.Core.Configuration;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Lantern.Core.Storage;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using Mapster;
using MapsterMapper;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Lantern.Repository;

public static class RepositoryModule
{
    public static IServiceCollection AddLanternRepository(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<SqlOptions>()
            .Bind(configuration.GetSection(SqlOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<LanternContext>((serviceProvider, options) =>
            options.UseSqlServer(serviceProvider.GetRequiredService<IOptions<SqlOptions>>().Value.ConnectionString)
        );
        services.TryAddScoped(typeof(IUnitOfWork<>), typeof(UnitOfWork<>));
        services.TryAddSingleton(typeof(IBaseDataFilter<>), typeof(BaseDataFilter<>));
        services.TryAddSingleton(typeof(IChildDataFilter<>), typeof(ChildDataFilter<>));

        services
            .AddOptions<CosmosOptions>()
            .Bind(configuration.GetSection(CosmosOptions.SectionName))
            .ValidateDataAnnotations();

        services.TryAddSingleton(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;

            return string.IsNullOrWhiteSpace(options.Key)
                ? new CosmosClient(options.Endpoint, new DefaultAzureCredential())
                : new CosmosClient(options.Endpoint, options.Key, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway, LimitToEndpoint = true });
        });
        services.TryAddSingleton(serviceProvider =>
        {
            var options = Storage(serviceProvider);

            return string.IsNullOrWhiteSpace(options.ConnectionString)
                ? new BlobServiceClient(new Uri(options.BlobEndpoint), new DefaultAzureCredential())
                : new BlobServiceClient(options.ConnectionString);
        });

        services.TryAddScoped<IFamilyRepository, FamilyRepository>();
        services.TryAddScoped<IChildRepository, ChildRepository>();
        services.TryAddScoped<IRepositoryBase<Core.Models.Child>>(serviceProvider => serviceProvider.GetRequiredService<IChildRepository>());
        services.TryAddScoped<IRepositoryBase<Core.Models.Family>>(serviceProvider => serviceProvider.GetRequiredService<IFamilyRepository>());
        services.TryAddScoped<IActionLedger, ActionLedger>();
        services.TryAddScoped<IPlanProgressRepository, PlanProgressRepository>();
        services.TryAddKeyedSingleton<IMemoryCache>(
            ContentRepository.CacheKey,
            (serviceProvider, _) =>
                new MemoryCache(new MemoryCacheOptions { SizeLimit = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value.ContentKeptEntries })
        );
        services.TryAddScoped<IContentRepository>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;

            return new ContentRepository(
                serviceProvider.GetRequiredService<CosmosClient>().GetContainer(options.Database, options.ContentContainer),
                serviceProvider.GetRequiredService<IJsonService>(),
                serviceProvider.GetRequiredService<ContentLayout>(),
                serviceProvider.GetRequiredKeyedService<IMemoryCache>(ContentRepository.CacheKey),
                TimeSpan.FromMinutes(options.ContentKeptMinutes)
            );
        });
        services.TryAddScoped<ICheckRepository>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;

            return new CheckRepository(
                serviceProvider.GetRequiredService<CosmosClient>().GetContainer(options.Database, options.ChecksContainer),
                serviceProvider.GetRequiredService<IJsonService>(),
                serviceProvider.GetRequiredService<ContentLayout>(),
                serviceProvider.GetRequiredService<IMapper>()
            );
        });
        services.AddSingleton<IRegister, RepositoryProfile>();
        services.TryAddSingleton<IWorkspaceStore>(serviceProvider => new WorkspaceStore(
            serviceProvider.GetRequiredService<BlobServiceClient>().GetBlobContainerClient(Storage(serviceProvider).WorkspaceContainer),
            serviceProvider.GetRequiredService<ContentLayout>()
        ));
        services.TryAddSingleton<IBoardMediaStore>(serviceProvider =>
        {
            var blobs = serviceProvider.GetRequiredService<BlobServiceClient>();
            var options = Storage(serviceProvider);

            return new BoardMediaStore(
                blobs.GetBlobContainerClient(options.NcertContainer),
                blobs.GetBlobContainerClient(options.SscContainer),
                serviceProvider.GetRequiredService<ContentLayout>()
            );
        });

        return services;
    }

    private static StorageOptions Storage(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IOptions<StorageOptions>>().Value;
}
