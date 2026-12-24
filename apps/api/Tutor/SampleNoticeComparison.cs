using System.Text.Json;
using System.Text.RegularExpressions;

namespace Passway.Api.Tutor;

internal static partial class SampleNoticeComparison
{
    private const int SimilarIndex = 1;

    private const int MissingIndex = 2;

    private const int NewIndex = 3;

    public static string CreateReply(string message)
    {
        var slugs = SlugPattern().Matches(message).Select(slug => slug.Value).ToList();
        var ids = ItemPattern().Matches(message).Select(item => item.Groups["id"].Value);
        var items = ids.Select((id, index) => new { id, topics = CreateTopics(index, slugs) });
        object[] facts =
        [
            new { field = "durationMinutes", value = "240", excerpt = "duração de 4 horas" },
        ];
        return JsonSerializer.Serialize(new { items, facts });
    }

    private static object[] CreateTopics(int index, List<string> slugs)
    {
        if (index == MissingIndex)
        {
            return [];
        }

        if (index == NewIndex || slugs.Count == 0)
        {
            return [new { match = "new", name = "Assunto novo de exemplo" }];
        }

        var slug = slugs[index % slugs.Count];
        return index == SimilarIndex
            ? [new { match = "similar", slug, name = "Assunto parecido de exemplo", difference = "Pede mais prática." }]
            : [new { match = "same", slug }];
    }

    [GeneratedRegex(@"(?<=: |; )[a-z0-9]+(?:-[a-z0-9]+)*(?= \()")]
    private static partial Regex SlugPattern();

    [GeneratedRegex(@"^\[(?<id>\d+\.\d+)\]", RegexOptions.Multiline)]
    private static partial Regex ItemPattern();
}
