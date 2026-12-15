using System.Collections.Concurrent;
using Lantern.Core.Configuration;
using Lantern.Core.Security;
using Lantern.Repository;
using Lantern.Repository.Entities;
using Lantern.Repository.Filter;
using Lantern.Repository.UnitOfWork;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Options;

namespace Lantern.Api.Tests.Infrastructure;

internal sealed class RepositoryHarness : IDisposable
{
    private readonly IMapper mapper;
    private readonly ConcurrentBag<LanternContext> contexts = [];

    public RepositoryHarness(string connectionString)
    {
        Sql = new SqlProbe(connectionString);
        Crypto = new CryptoService(Options.Create(new SecurityOptions { Key = TestSettings.SecurityKey }), TestServices.Json);

        var config = new TypeAdapterConfig();
        config.Apply(new RepositoryProfile());
        mapper = new Mapper(config);
    }

    public SqlProbe Sql { get; }

    public CryptoService Crypto { get; }

    public FamilyRepository FamilyRepository()
    {
        var context = NewContext();

        return new(
            new UnitOfWork<FamilyEntity>(context),
            new UnitOfWork<ParentEntity>(context),
            new UnitOfWork<ChildEntity>(context),
            new BaseDataFilter<FamilyEntity>(),
            new BaseDataFilter<ParentEntity>(),
            Crypto,
            mapper
        );
    }

    public ChildRepository ChildRepository()
    {
        var context = NewContext();

        return new(new UnitOfWork<ChildEntity>(context), new UnitOfWork<FamilyEntity>(context), new BaseDataFilter<ChildEntity>(), new BaseDataFilter<FamilyEntity>(), mapper);
    }

    public PlanProgressRepository PlanProgressRepository()
    {
        var context = NewContext();
        var children = new BaseDataFilter<ChildEntity>();

        return new(
            new UnitOfWork<ChildEntity>(context),
            new UnitOfWork<PlanEntity>(context),
            new UnitOfWork<PlanProgressEntity>(context),
            new UnitOfWork<AttemptProgressEntity>(context),
            new UnitOfWork<ConceptProgressEntity>(context),
            new UnitOfWork<CheckAnswerEntity>(context),
            new ChildDataFilter<PlanProgressEntity>(children),
            new ChildDataFilter<AttemptProgressEntity>(children),
            new ChildDataFilter<ConceptProgressEntity>(children),
            new ChildDataFilter<CheckAnswerEntity>(children),
            children,
            TimeProvider.System
        );
    }

    public ActionLedger ActionLedger()
    {
        var context = NewContext();

        return new(new UnitOfWork<ActionEntity>(context), new UnitOfWork<ActionDoneEntity>(context));
    }

    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
    }

    private LanternContext NewContext()
    {
        var context = Sql.Context();
        contexts.Add(context);

        return context;
    }
}
