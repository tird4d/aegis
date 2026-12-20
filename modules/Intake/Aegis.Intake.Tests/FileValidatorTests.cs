namespace Aegis.Intake.Tests;

public class FileValidatorTests
{
    [Fact]
    public void Valid_files_return_no_errors()
    {
        // Arrange
        var files = new List<IncomingFile>
        {
            new("rechnung.pdf", 2_000_000),
            new("foto.JPG", 3_000_000),
        };

        // Act
        var errors = FileValidator.Validate(files);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void Exe_file_is_rejected()
    {
        var files = new List<IncomingFile> { new("virus.exe", 1_000) };

        var errors = FileValidator.Validate(files);

        Assert.Single(errors);
        Assert.Contains("not allowed", errors[0]);
    }

    [Fact]
    public void File_larger_than_10_MB_is_rejected()
    {
        var files = new List<IncomingFile> { new("big.pdf", 11 * 1024 * 1024) };

        var errors = FileValidator.Validate(files);

        Assert.Single(errors);
        Assert.Contains("larger than 10 MB", errors[0]);
    }
}