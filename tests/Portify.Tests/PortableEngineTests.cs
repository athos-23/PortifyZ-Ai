using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.PortableEngine;
using Xunit;

namespace Portify.Tests;

public class PortableEngineTests
{
    [Fact]
    public async Task BuildAsync_Folder_Mode_Creates_Package_With_Manifest()
    {
        var srcDir = Path.Combine(Path.GetTempPath(), "PortifySrc_" + Guid.NewGuid().ToString("N"));
        var dstDir = Path.Combine(Path.GetTempPath(), "PortifyDst_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(srcDir);
        Directory.CreateDirectory(dstDir);
        // Crea un eseguibile "fittizio" (file testo) come eseguibile
        var fakeExe = Path.Combine(srcDir, "app.exe");
        await File.WriteAllTextAsync(fakeExe, "MZ fake");

        try
        {
            var engine = new PortableEngine();
            var request = new PackageBuildRequest
            {
                SourcePath = srcDir,
                SourceType = PackageSourceType.Folder,
                DestinationPath = dstDir,
                AppName = "TestApp",
                AppVersion = "1.2.3",
                RelativeExecutable = "app.exe",
                Category = AppCategory.Utilities,
                Mode = PortabilityMode.Copy,
                DryRun = true
            };

            var result = await engine.BuildAsync(request);
            Assert.True(result.Success, result.ErrorMessage ?? "Build failed");
            Assert.True(Directory.Exists(result.PackagePath));
            Assert.True(File.Exists(result.ManifestPath));

            var manifestContent = await File.ReadAllTextAsync(result.ManifestPath);
            Assert.Contains("TestApp", manifestContent);
            Assert.Contains("1.2.3", manifestContent);
        }
        finally
        {
            if (Directory.Exists(srcDir)) Directory.Delete(srcDir, recursive: true);
            if (Directory.Exists(dstDir)) Directory.Delete(dstDir, recursive: true);
        }
    }

    [Fact]
    public async Task VerifyAsync_Returns_True_For_Valid_Package()
    {
        var srcDir = Path.Combine(Path.GetTempPath(), "PortifySrc_" + Guid.NewGuid().ToString("N"));
        var dstDir = Path.Combine(Path.GetTempPath(), "PortifyDst_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(srcDir);
        Directory.CreateDirectory(dstDir);
        await File.WriteAllTextAsync(Path.Combine(srcDir, "app.exe"), "MZ fake");

        try
        {
            var engine = new PortableEngine();
            var request = new PackageBuildRequest
            {
                SourcePath = srcDir,
                SourceType = PackageSourceType.Folder,
                DestinationPath = dstDir,
                AppName = "TestVerify",
                AppVersion = "1.0.0",
                RelativeExecutable = "app.exe",
                DryRun = true
            };

            var build = await engine.BuildAsync(request);
            Assert.True(build.Success);

            var ok = await engine.VerifyAsync(build.PackagePath);
            Assert.True(ok);
        }
        finally
        {
            if (Directory.Exists(srcDir)) Directory.Delete(srcDir, recursive: true);
            if (Directory.Exists(dstDir)) Directory.Delete(dstDir, recursive: true);
        }
    }

    [Fact]
    public async Task AnalyzeAsync_On_NotPortable_Folder_Returns_NotPortable()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyBad_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(Path.Combine(dir, "driver.sys"), "fake driver");
        try
        {
            var engine = new PortableEngine();
            var info = await engine.AnalyzeAsync(new PackageBuildRequest
            {
                SourcePath = dir,
                SourceType = PackageSourceType.Folder,
                DryRun = true
            });
            Assert.Equal(CompatibilityLevel.NotPortable, info.Level);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
