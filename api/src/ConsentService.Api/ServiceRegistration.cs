using System.Text.Json;
using System.Text.Json.Serialization;
using ConsentService.Api.Common;
using ConsentService.Api.Data;
using ConsentService.Api.Services;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace ConsentService.Api;

public static class JsonDefaults
{
    public static JsonSerializerOptions Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower));
        options.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        return options;
    }
}

public static class ServiceRegistration
{
    public static IServiceCollection AddConsentServices(this IServiceCollection services)
    {
        MongoConventions.EnsureRegistered();

        services.AddSingleton<IMongoDatabase>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            return new MongoClient(config["Mongo:ConnectionString"]).GetDatabase(config["Mongo:Database"]);
        });

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IDomainConfigs, MongoDomainConfigs>();
        services.AddSingleton<IConsentStore, MongoConsentStore>();
        services.AddSingleton<ConsentDecisionService>();
        services.AddSingleton<RetentionService>();
        return services;
    }
}

internal static class MongoConventions
{
    static MongoConventions() =>
        ConventionRegistry.Register(
            "consent-conventions",
            new ConventionPack { new CamelCaseElementNameConvention(), new IgnoreExtraElementsConvention(true) },
            _ => true);

    // Calling this runs the static constructor, which registers the conventions exactly once.
    public static void EnsureRegistered()
    {
    }
}
