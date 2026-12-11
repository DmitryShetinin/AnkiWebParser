using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Application.Abstractions;
using Infrastructure.Study;

namespace Infrastructure.DependencyInjection;

public static class DependencyInjection
{
  public static IServiceCollection AddInfrastructure(
      this IServiceCollection services,
      IConfiguration configuration)
  {
    services.AddRepositories()
            .AddScoped<IFsrsScheduler, FsrsSchedulingService>()
            .AddDictionary(configuration)
            .AddPersistence(configuration);



    return services;


  }
}
