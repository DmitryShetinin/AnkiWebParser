

using Application.Dictionary.Merriam;
using Application.Features.Auth.Login;
using Application.Features.Auth.Me;
using Application.Features.Auth.Register;
using Application.Features.SettingsUser.GetProfile;
using Application.Features.Collection;
using Application.Features.Study;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;



namespace Application.DependencyInjection;

public static class ApplicationExtensions
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
 
        
        services.AddScoped<RegisterHandler>();
        services.AddScoped<GetProfileHandler>();
        services.AddScoped<UpdateProfileHandler>();
        services.AddScoped<LoginHandler>();

        services.AddScoped<GetCurrentUserHandler>();
        services.AddScoped<GetCollectionHandler>();
        services.AddScoped<ImportCollectionHandler>();
        services.AddScoped<SetMeaningSelectionHandler>();
        services.AddScoped<GetDecksHandler>();
        services.AddScoped<DictionarySettings>();
        services.AddScoped<GetDueCardsHandler>();
        services.AddScoped<ReviewCardHandler>();
        services.AddScoped<SchedulerSettingsHandler>();
        services.AddScoped<GetReviewHistoryHandler>();

   

        return services;
    }
}
