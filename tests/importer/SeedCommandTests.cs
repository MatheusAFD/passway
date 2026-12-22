using Passway.Importer;

namespace Passway.Importer.Tests;

[TestClass]
public sealed class SeedCommandTests
{
    private readonly string _directory = Directory.CreateTempSubdirectory("passway-").FullName;

    [TestCleanup]
    public void DeleteFiles() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void FindContent_NoPrivateContent_ReturnsExamples()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "private", "drafts"));

        Assert.AreEqual(_directory, SeedCommand.FindContent(_directory, examplesOnly: false));
    }

    [TestMethod]
    [DataRow("exams")]
    [DataRow("exam-notices")]
    public void FindContent_PrivateContent_LeavesExamplesOut(string folder)
    {
        var path = AddPrivateFile(folder);

        Assert.AreEqual(path, SeedCommand.FindContent(_directory, examplesOnly: false));
    }

    [TestMethod]
    public void FindContent_ExamplesOnly_IgnoresPrivateContent()
    {
        AddPrivateFile("exams");

        Assert.AreEqual(_directory, SeedCommand.FindContent(_directory, examplesOnly: true));
    }

    private string AddPrivateFile(string folder)
    {
        var path = Path.Combine(_directory, "private");
        Directory.CreateDirectory(Path.Combine(path, folder));
        File.WriteAllText(Path.Combine(path, folder, "real.json"), "{}");
        return path;
    }
}
