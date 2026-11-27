using ConsentService.Api;
using ConsentService.Api.Endpoints;
using Microsoft.AspNetCore.HttpLogging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options => JsonDefaults.Configure(options.SerializerOptions));
builder.Services.AddConsentServices();
builder.Services.AddConsentRateLimiting();

// One log entry per request. Headers are left out because visitors' requests carry cookies.
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode
        | HttpLoggingFields.Duration;
    options.CombineLogs = true;
});

var app = builder.Build();

// Before the rate limiter, so rejected (429) requests are logged too.
app.UseHttpLogging();
app.UseRateLimiter();
app.MapConsentEndpoints();

app.Run();
