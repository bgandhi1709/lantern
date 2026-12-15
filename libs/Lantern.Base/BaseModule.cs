using Lantern.Core.Constants;
using Lantern.Base.Interactors;
using Lantern.Base.Services;
using Lantern.Base.Validation;
using Lantern.Core;
using Lantern.Core.Models;
using Lantern.Core.Service;
using Lantern.Repository;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lantern.Base;

public static class BaseModule
{
    /// <summary>Every layer below the host: Core, Repository, and the services and validators.</summary>
    public static IServiceCollection AddLanternBase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddLanternCore(configuration).AddLanternRepository(configuration);

        services.TryAddSingleton<IValidator<Registration>, RegistrationValidator>();
        services.TryAddScoped<IFamilyService, FamilyService>();
        services.TryAddScoped<IChildService, ChildService>();
        services.TryAddScoped<ISubjectService, SubjectService>();
        services.TryAddKeyedScoped<IProgressService<PlanProgress>, PlanProgressService>(ProgressKind.Plan);
        services.TryAddScoped<IOneTimeCodeService, OneTimeCodeService>();
        services.TryAddScoped<IEraseFamilyInteractor, EraseFamilyInteractor>();

        return services;
    }
}
