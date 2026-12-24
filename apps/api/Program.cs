using System.Reflection;
using System.Text.Json.Serialization;
using Passway.Api;
using Passway.Api.AiAccounts;
using Passway.Api.Assistant;
using Passway.Api.Auth;
using Passway.Api.Email;
using Passway.Api.ExamNotices;
using Passway.Api.ExamNoticeUploads;
using Passway.Api.MockExams;
using Passway.Api.Practice;
using Passway.Api.Radar;
using Passway.Api.StudyGoals;
using Passway.Api.StudyPlans;
using Passway.Api.Tutor;
using Passway.Api.Validation;

var isGeneratingOpenApi = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = isGeneratingOpenApi ? Environments.Development : null,
});
var services = builder.Services;
var configuration = builder.Configuration;

services.AddOpenApi(options => options.AddSchemaTransformer<WeekDaySchemaTransformer>());
services.AddJsonErrors();
services.AddValidation();
services.AddSingleton(TimeProvider.System);
services.AddDatabase(configuration);
services.AddWebCors(configuration);
services.AddEmail(configuration);
services.AddMagicLinkAuth(configuration);
services.AddTutor(configuration);
services.AddAiAccounts(configuration);
services.AddRadar(configuration);
services.AddExamNoticeUploads(configuration);
services.AddScoped<StudyGoalService>();
services.AddScoped<StudyGoalProgressService>();
services.AddScoped<StudyPlanService>();
services.AddScoped<DayOffService>();
services.AddScoped<StudySessionService>();
services.AddScoped<StudyNowService>();
services.AddScoped<MockExamService>();
services.AddScoped<AssistantTools>();
services.AddScoped<PastConversations>();
services.AddScoped<AssistantProposalTools>();
services.AddScoped<AssistantRadarTools>();
services.AddScoped<AssistantService>();
services.AddScoped<AssistantConversationService>();

services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.Converters.Add(new WeekDayJsonConverter());
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();

app.UseJsonErrors();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => TypedResults.Ok()).AllowAnonymous().ExcludeFromDescription();
app.MapAuth();
app.MapExamNotices();
app.MapExamNoticeUploads();
app.MapStudyGoals();
app.MapPrimaryStudyGoal();
app.MapPractice();
app.MapTutor();
app.MapStudyPlan();
app.MapStudySessions();
app.MapDaysOff();
app.MapMockExams();
app.MapAssistant();
app.MapAssistantConversations();
app.MapRadar();
app.MapAiAccounts();
if (configuration.UsesSubscriptions())
{
    app.MapTutorTools();
}

if (app.Environment.IsDevelopment())
{
    app.MapApiReference();
}

app.Run();
