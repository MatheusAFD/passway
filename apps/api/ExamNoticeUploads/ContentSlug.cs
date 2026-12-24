using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal static partial class ContentSlug
{
    private const int MaxNameLength = 60;

    private const int SuffixBytes = 4;

    public static string Create(string name)
    {
        var words = SeparatorPattern().Replace(NoticeAnswerChecker.GetNameKey(name), "-");
        var start = words[..Math.Min(words.Length, MaxNameLength)].Trim('-');
        var suffix = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(SuffixBytes));
        return start.Length == 0 ? suffix : $"{start}-{suffix}";
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex SeparatorPattern();
}
