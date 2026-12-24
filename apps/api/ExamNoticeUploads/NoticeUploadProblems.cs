using Microsoft.AspNetCore.Http.HttpResults;

namespace Passway.Api.ExamNoticeUploads;

internal static class NoticeUploadProblems
{
    public static ProblemHttpResult Describe(NoticeUploadError error, ExamNoticeUploadOptions options) =>
        TypedResults.Problem(GetDetail(error, options), statusCode: GetStatusCode(error));

    private static string GetDetail(NoticeUploadError error, ExamNoticeUploadOptions options) => error switch
    {
        NoticeUploadError.NoDraft => "Não há edital em andamento. Envie o PDF de novo.",
        NoticeUploadError.TooLarge => $"O PDF passa de {NoticePdfReader.MaxMegabytes} MB.",
        NoticeUploadError.TooManyPages => $"O PDF passa de {NoticePdfReader.MaxPages} páginas.",
        NoticeUploadError.TooSlow => "O PDF demorou demais para ser lido. Tente outro arquivo do mesmo edital.",
        NoticeUploadError.Unreadable =>
            "Não deu para abrir o PDF. Ele pode estar com senha ou com defeito. Baixe de novo no site da banca.",
        NoticeUploadError.WithoutText =>
            "Este PDF só tem imagens, sem texto para ler. Procure a versão original no site da banca.",
        NoticeUploadError.PositionNotChosen =>
            "Escolha um cargo, ou diga o nome dele e as páginas do conteúdo.",
        NoticeUploadError.PositionNotFound => "Este cargo não está no edital que você enviou.",
        NoticeUploadError.WithoutContent => "Não achei conteúdo nessas páginas. Confira os números no PDF.",
        NoticeUploadError.TooMuchContent => "Essas páginas têm conteúdo demais. Escolha só as do seu cargo.",
        NoticeUploadError.DraftReplaced => "Este edital mudou em outra aba. Atualize a página para continuar.",
        NoticeUploadError.IncompleteReview => "Falta decidir algum item. Confira os que ficaram de fora.",
        NoticeUploadError.WithoutQuestions => "Diga quantas questões a prova tem.",
        NoticeUploadError.DayLimit =>
            $"Você chegou ao limite de {options.AnalysesPerDay} comparações em 24 horas. Volte mais tarde.",
        NoticeUploadError.AccountNotChosen =>
            "Escolha qual IA vai comparar em \"Conectar IA\" e tente de novo.",
        NoticeUploadError.AccountNotConnected =>
            "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.",
        NoticeUploadError.UsageLimit =>
            "Seu plano chegou ao limite de uso. Espere ele renovar ou troque de IA em \"Conectar IA\".",
        NoticeUploadError.AnalysisFailed => "A comparação parou no meio. Tente de novo.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, message: null),
    };

    private static int GetStatusCode(NoticeUploadError error) => error switch
    {
        NoticeUploadError.NoDraft => StatusCodes.Status404NotFound,
        NoticeUploadError.TooLarge => StatusCodes.Status413PayloadTooLarge,
        NoticeUploadError.TooManyPages
            or NoticeUploadError.TooSlow
            or NoticeUploadError.Unreadable
            or NoticeUploadError.WithoutText => StatusCodes.Status422UnprocessableEntity,
        NoticeUploadError.PositionNotChosen
            or NoticeUploadError.PositionNotFound
            or NoticeUploadError.WithoutContent
            or NoticeUploadError.TooMuchContent
            or NoticeUploadError.IncompleteReview
            or NoticeUploadError.WithoutQuestions => StatusCodes.Status400BadRequest,
        NoticeUploadError.DayLimit or NoticeUploadError.UsageLimit => StatusCodes.Status429TooManyRequests,
        NoticeUploadError.AnalysisFailed => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status409Conflict,
    };
}
