using Passway.Data.Import;
using Passway.Importer;

try
{
    switch (args)
    {
        case ["seed", var directory]:
            await SeedCommand.RunAsync(directory, examplesOnly: false, CancellationToken.None);
            return 0;
        case ["seed", var directory, "--examples"]:
            await SeedCommand.RunAsync(directory, examplesOnly: true, CancellationToken.None);
            return 0;
        case ["extract", var examPdf, var answerKeyPdf]:
            Console.WriteLine(ExtractCommand.Run(examPdf, answerKeyPdf, Path.Combine("data", "private", "drafts")));
            return 0;
        default:
            await Console.Error.WriteLineAsync("Uso: seed <pasta> [--examples] | extract <prova.pdf> <gabarito.pdf>");
            return 1;
    }
}
catch (ImportValidationException exception)
{
    foreach (var error in exception.Errors)
    {
        await Console.Error.WriteLineAsync(error);
    }

    return 1;
}
catch (Exception exception) when (exception is InvalidDataException or FileNotFoundException)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}
