using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Passway.Api;
using Passway.Api.Auth;
using Passway.Api.Email;
using Passway.Api.ExamNotices;
using Passway.Api.MockExams;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Api.StudyPlans;
using Passway.Data;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

services.AddOpenApi();
services.AddProblemDetails();
services.AddSingleton(TimeProvider.System);
services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(configuration.GetConnectionString("Default")));
services.AddEmail(configuration);
services.AddMagicLinkAuth(configuration);
services.AddScoped<StudyPlanService>();
services.AddScoped<MockExamService>();

services.ConfigureHttpJsonOptions(options =>
{
    // The web default also accepts numbers as strings, which leaks into the generated TypeScript types.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<DayOfWeek>(allowIntegerValues: false));
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [])
    .WithHeaders("Content-Type")
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .AllowCredentials()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => TypedResults.Ok()).ExcludeFromDescription();
app.MapAuth();
app.MapExamNotices();
app.MapStudyGoal();
app.MapPractice();
app.MapStudyPlan();
app.MapMockExams();
if (app.Environment.IsDevelopment())
{
    app.MapApiReference();
}

app.Run();
