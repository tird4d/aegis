using System.Text;
using Aegis.Intake.Rules;

namespace Aegis.Intake.Tests;

public class FileIdTests
{
    [Fact]
    public async Task Known_content_gives_known_id()
    {
        // SHA-256 of "hello" is 2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("hello"));

        var (fileId, sha256) = await FileId.ComputeAsync(content);

        Assert.Equal("2cf24dba5fb0a30e", fileId);
        Assert.Equal(64, sha256.Length);
    }

    [Fact]
    public async Task Same_content_gives_same_id_different_content_gives_different_id()
    {
        using var a = new MemoryStream(Encoding.UTF8.GetBytes("invoice 1200 EUR"));
        using var b = new MemoryStream(Encoding.UTF8.GetBytes("invoice 1200 EUR"));
        using var c = new MemoryStream(Encoding.UTF8.GetBytes("invoice 1201 EUR"));

        var (idA, _) = await FileId.ComputeAsync(a);
        var (idB, _) = await FileId.ComputeAsync(b);
        var (idC, _) = await FileId.ComputeAsync(c);

        Assert.Equal(idA, idB);
        Assert.NotEqual(idA, idC);
    }
}