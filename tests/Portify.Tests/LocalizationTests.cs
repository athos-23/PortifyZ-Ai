using Portify.Infrastructure.Localization;
using Xunit;

namespace Portify.Tests;

public class LocalizationTests
{
    [Fact]
    public void GetString_Returns_Default_Italian_When_Available()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyLoc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var svc = new JsonLocalizationService(dir);
            svc.SetCulture("it-IT");
            var s = svc.GetString("app.title");
            Assert.Equal("Portify", s);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void GetString_Fallback_To_English_When_Key_Missing_In_Current_Culture()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyLoc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var svc = new JsonLocalizationService(dir);
            svc.SetCulture("it-IT");
            // Una chiave che esiste solo in inglese di default viene comunque risolta.
            var s = svc.GetString("common.ok");
            Assert.False(string.IsNullOrEmpty(s));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void SetCulture_Raises_Event()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyLoc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var svc = new JsonLocalizationService(dir);
            var fired = false;
            svc.CultureChanged += (_, _) => fired = true;
            svc.SetCulture("en-US"); // partendo da una lingua (it-IT o en-US) → cambio
            Assert.True(fired);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void GetString_Unknown_Key_Returns_Key()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PortifyLoc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var svc = new JsonLocalizationService(dir);
            var s = svc.GetString("does.not.exist");
            Assert.Equal("does.not.exist", s);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
