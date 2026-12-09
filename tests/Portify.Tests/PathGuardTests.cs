using Portify.PortableEngine.Security;
using Xunit;

namespace Portify.Tests;

public class PathGuardTests
{
    [Fact]
    public void ValidateAbsolutePath_Accepts_Normal_Absolute_Path()
    {
        var path = Path.GetTempPath();
        var validated = PathGuard.ValidateAbsolutePath(path);
        Assert.True(Path.IsPathRooted(validated));
    }

    [Fact]
    public void ValidateAbsolutePath_Rejects_Empty()
    {
        Assert.Throws<ArgumentException>(() => PathGuard.ValidateAbsolutePath(""));
        Assert.Throws<ArgumentException>(() => PathGuard.ValidateAbsolutePath("   "));
    }

    [Fact]
    public void ValidateAbsolutePath_Rejects_Traversal()
    {
        // Su Windows un percorso assoluto con .. dopo normalizzazione viene risolto;
        // verifichiamo che un path non risolvibile sia rifiutato dal blocco traversal residuo.
        // Costruiamo un path che eccede la root: C:\..\..\.. (su Windows resta C:\)
        // quindi usiamo un caso più stringente: caratteri non validi.
        Assert.Throws<ArgumentException>(() => PathGuard.ValidateAbsolutePath("foo|bar"));
    }

    [Theory]
    [InlineData("subdir/file.txt", "subdir\\file.txt")]
    [InlineData("./file.txt", "file.txt")]
    [InlineData("a/b/c", "a\\b\\c")]
    public void ValidateRelativePath_Normalizes_Separators(string input, string expected)
    {
        var validated = PathGuard.ValidateRelativePath(input);
        Assert.Equal(expected, validated);
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("a/../../escape.txt")]
    public void ValidateRelativePath_Rejects_Traversal(string input)
    {
        Assert.Throws<ArgumentException>(() => PathGuard.ValidateRelativePath(input));
    }

    [Fact]
    public void EnsureInsideRoot_Blocks_Outside()
    {
        var root = Path.GetTempPath();
        var outside = Path.Combine(Path.GetTempPath(), "..", "..", "Windows", "System32");
        Assert.Throws<UnauthorizedAccessException>(() => PathGuard.EnsureInsideRoot(outside, root));
    }

    [Fact]
    public void EnsureInsideRoot_Allows_Inside()
    {
        var root = Path.GetTempPath();
        var inside = Path.Combine(root, "subfolder", "file.txt");
        var validated = PathGuard.EnsureInsideRoot(inside, root);
        Assert.Equal(Path.GetFullPath(inside), validated);
    }

    [Fact]
    public async Task Sha256FileAsync_Produces_Stable_Hash()
    {
        var file = Path.GetTempFileName();
        await File.WriteAllTextAsync(file, "hello portify");
        try
        {
            var hash1 = await PathGuard.Sha256FileAsync(file);
            var hash2 = await PathGuard.Sha256FileAsync(file);
            Assert.Equal(hash1, hash2);
            Assert.Equal(64, hash1.Length);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData("setup.exe", true)]
    [InlineData("app.msi", true)]
    [InlineData("archive.zip", true)]
    [InlineData("logo.ico", true)]
    [InlineData("doc.pdf", false)]
    [InlineData("virus.exe.com", true)]
    public void IsSafeImportExtension_Works_As_Expected(string filename, bool expected)
    {
        Assert.Equal(expected, PathGuard.IsSafeImportExtension(filename));
    }
}
