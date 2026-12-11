

using Application.Dictionary.Merriam;
using Application.Abstractions;

using Application.Features.SettingsUser.GetProfile;
using Application.Features.SettingsUser.DictionarySettings;
using Application.Features.Collection;
using Application.Features.Study;
using Application.Features.Words;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;



namespace Application.DependencyInjection;

public static class ApplicationExtensions
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
 
        
        
        services.AddScoped<GetProfileHandler>();
        services.AddScoped<UpdateProfileHandler>();
        services.AddScoped<DictionarySettingsHandler>();
        services.AddScoped<IDictionarySettingsProvider, CurrentRequestDictionarySettingsProvider>();
        services.AddScoped<SearchWordsHandler>();
        services.AddScoped<GetCollectionHandler>();
        services.AddScoped<ImportCollectionHandler>();
        services.AddScoped<SetMeaningSelectionHandler>();
        services.AddScoped<GetDecksHandler>();
        services.AddScoped<CreateDeckHandler>();
        services.AddScoped<GetDueCardsHandler>();
        services.AddScoped<ReviewCardHandler>();
        services.AddScoped<SchedulerSettingsHandler>();
        services.AddScoped<GetReviewHistoryHandler>();

   

        return services;
    }
}
