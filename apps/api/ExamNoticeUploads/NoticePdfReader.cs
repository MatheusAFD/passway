using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Passway.Api.ExamNoticeUploads;

internal sealed partial class NoticePdfReader(TimeProvider clock, ILogger<NoticePdfReader> logger) : IDisposable
{
    public const int MaxMegabytes = 20;

    public const int MaxPages = 300;

    private const int MaxBytes = MaxMegabytes * 1024 * 1024;

    private const int BufferSize = 81920;

    private const int MaxTextLength = 1_500_000;

    private const int MaxReadsAtOnce = 2;

    private static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(20);

    private readonly SemaphoreSlim _slots = new(MaxReadsAtOnce);

    public void Dispose() => _slots.Dispose();

    public async Task<(IReadOnlyList<string>? Pages, NoticeUploadError? Error)> ReadAsync(
        Stream pdf,
        long? length,
        CancellationToken cancellationToken)
    {
        if (length > MaxBytes || await ReadBytesAsync(pdf, cancellationToken) is not { } bytes)
        {
            return (null, NoticeUploadError.TooLarge);
        }

        using var timeLimit = new CancellationTokenSource(MaxDuration, clock);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);
        try
        {
            await _slots.WaitAsync(stop.Token);
            return await Task.Run(() => ReadAndRelease(bytes, stop.Token), CancellationToken.None).WaitAsync(stop.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, NoticeUploadError.TooSlow);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception.GetType().Name);
            return (null, NoticeUploadError.Unreadable);
        }
    }

    private static async Task<byte[]?> ReadBytesAsync(Stream pdf, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[BufferSize];
        while (await pdf.ReadAsync(buffer, cancellationToken) is var count and > 0)
        {
            if (content.Length + count > MaxBytes)
            {
                return null;
            }

            await content.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
        }

        return content.ToArray();
    }

    private (IReadOnlyList<string>? Pages, NoticeUploadError? Error) ReadAndRelease(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        try
        {
            return ReadPages(bytes, cancellationToken);
        }
        finally
        {
            _slots.Release();
        }
    }

    private static (IReadOnlyList<string>? Pages, NoticeUploadError? Error) ReadPages(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        using var document = PdfDocument.Open(bytes);
        if (document.NumberOfPages > MaxPages)
        {
            return (null, NoticeUploadError.TooManyPages);
        }

        var pages = new List<string>();
        var length = 0;
        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = CleanText(ContentOrderTextExtractor.GetText(page));
            length += text.Length;
            if (length > MaxTextLength)
            {
                return (null, NoticeUploadError.TooSlow);
            }

            pages.Add(text);
        }

        return pages.TrueForAll(string.IsNullOrWhiteSpace) ? (null, NoticeUploadError.WithoutText) : (pages, null);
    }

    private static string CleanText(string text) =>
        string.Concat(text.EnumerateRunes().Where(letter => !Rune.IsControl(letter) || Rune.IsWhiteSpace(letter)));

    [LoggerMessage(LogLevel.Information, "An exam notice could not be read: {Failure}.")]
    private partial void LogUnreadable(string failure);
}
