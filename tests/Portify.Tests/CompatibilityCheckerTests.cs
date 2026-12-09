using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.PortableEngine.Services;
using Xunit;

namespace Portify.Tests;

public class CompatibilityCheckerTests
{
    [Fact]
    public async Task CheckFolderAsync_Empty_Folder_Is_Full_Compat()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var checker = new CompatibilityChecker();
            var info = await checker.CheckFolderAsync(dir);
            Assert.Equal(CompatibilityLevel.Full, info.Level);
            Assert.Empty(info.Issues);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task CheckFolderAsync_Detects_Driver_File()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var fakeDriver = Path.Combine(dir, "driver.sys");
        await File.WriteAllTextAsync(fakeDriver, "fake");
        try
        {
            var checker = new CompatibilityChecker();
            var info = await checker.CheckFolderAsync(dir);
            Assert.Equal(CompatibilityLevel.NotPortable, info.Level);
            Assert.Contains(info.Issues, i => i.Code == "DRIVER_FILE");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task CheckFolderAsync_Detects_Absolute_Path_In_Ini()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var cfg = Path.Combine(dir, "app.ini");
        await File.WriteAllTextAsync(cfg, "path=C:\\Program Files\\App\\bin.exe");
        try
        {
            var checker = new CompatibilityChecker();
            var info = await checker.CheckFolderAsync(dir);
            Assert.Contains(info.Issues, i => i.Code == "ABS_PATH");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task CheckInstallerAsync_Msi_Generates_Warning()
    {
        var file = Path.GetTempFileName();
        await File.WriteAllTextAsync(file, "fake msi content");
        // Rename to .msi
        var msiFile = Path.ChangeExtension(file, ".msi");
        File.Move(file, msiFile, overwrite: true);
        try
        {
            var checker = new CompatibilityChecker();
            var info = await checker.CheckInstallerAsync(msiFile);
            Assert.Contains(info.Issues, i => i.Code == "MSI_INSTALLER");
        }
        finally { File.Delete(msiFile); }
    }
}
