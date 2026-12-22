using Passway.Data.Import;
using Passway.Importer;

try
{
    switch (args)
    {
        case ["seed", var directory]:
            await SeedCommand.RunAsync(directory, CancellationToken.None);
            return 0;
        default:
            await Console.Error.WriteLineAsync("Uso: seed <pasta>");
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
catch (InvalidDataException exception)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}
