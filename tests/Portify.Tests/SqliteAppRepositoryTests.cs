using Portify.Core.Enums;
using Portify.Core.Models;
using Portify.Infrastructure.Data;
using Xunit;

namespace Portify.Tests;

public class SqliteAppRepositoryTests
{
    private static string NewDb() => Path.Combine(Path.GetTempPath(), $"portify_test_{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Add_And_List_Works()
    {
        var repo = new SqliteAppRepository(NewDb());
        var app = new PortableApp
        {
            Id = "abc",
            Name = "Notepad++",
            Version = "8.6",
            Category = AppCategory.Utilities,
            PackagePath = @"C:\Portify\Apps\Notepad++"
        };

        await repo.AddAsync(app);
        var list = await repo.ListAsync();
        Assert.Single(list);
        Assert.Equal("Notepad++", list[0].Name);
    }

    [Fact]
    public async Task Delete_Removes_App()
    {
        var repo = new SqliteAppRepository(NewDb());
        await repo.AddAsync(new PortableApp { Id = "x", Name = "X", Version = "1", Category = AppCategory.Other });
        await repo.DeleteAsync("x");
        var list = await repo.ListAsync();
        Assert.Empty(list);
    }

    [Fact]
    public async Task Search_Filters_By_Query()
    {
        var repo = new SqliteAppRepository(NewDb());
        await repo.AddAsync(new PortableApp { Id = "1", Name = "VLC", Version = "1", Category = AppCategory.Multimedia });
        await repo.AddAsync(new PortableApp { Id = "2", Name = "Firefox", Version = "1", Category = AppCategory.Internet });

        var vlc = await repo.SearchAsync("VLC", null);
        Assert.Single(vlc);
        Assert.Equal("VLC", vlc[0].Name);
    }

    [Fact]
    public async Task UpdateStatus_Persists()
    {
        var repo = new SqliteAppRepository(NewDb());
        await repo.AddAsync(new PortableApp { Id = "1", Name = "App1", Version = "1", Category = AppCategory.Other });
        await repo.UpdateStatusAsync("1", AppStatus.Running);

        var app = await repo.GetByIdAsync("1");
        Assert.Equal(AppStatus.Running, app!.Status);
    }
}
