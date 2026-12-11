using Application.Abstractions;
using Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection;

public static class RepositoriesExtensions
{
  public static IServiceCollection AddRepositories(
      this IServiceCollection services)
  {
    services.AddScoped<IUserIdentityRepository, UserIdentityRepository>();
    services.AddScoped<IProfileRepository, ProfileRepository>();
    services.AddScoped<ISavedCardRepository, SavedCardRepository>();
    services.AddScoped<IDeckRepository, DeckRepository>();
    services.AddScoped<IStudyRepository, StudyRepository>();


    return services;


  }
}
