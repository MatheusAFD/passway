namespace Passway.Api.ExamNoticeUploads;

internal static class ExamNoticeUploadExtensions
{
    public static IServiceCollection AddExamNoticeUploads(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ExamNoticeUploadOptions>()
            .Bind(configuration.GetSection(ExamNoticeUploadOptions.Section))
            .Validate(
                options => options.AnalysesPerDay > 0,
                "ExamNoticeUploads:AnalysesPerDay must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton<NoticePdfReader>();
        services.AddScoped<NoticeComparer>();
        services.AddScoped<NoticeDraftService>();
        services.AddScoped<NoticeAnalysisService>();
        services.AddScoped<NoticeConfirmationService>();
        return services;
    }
}
