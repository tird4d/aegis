using Aegis.Intake.Rules;

namespace Aegis.Intake.Tests;

public class FileValidatorTests
{

    private static readonly byte[] PdfHeader = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37]; // "%PDF-1.7"
    private static readonly byte[] JpgHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] ExeHeader = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00]; // "MZ"

    [Fact]
    public void Valid_files_return_no_errors()
    {
        // Arrange
        var files = new List<IncomingFile>
        {
            new("rechnung.pdf", 2_000_000, PdfHeader),
            new("foto.JPG", 3_000_000, JpgHeader),
        };

        // Act
        var errors = FileValidator.Validate(files);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void Exe_file_is_rejected()
    {
        var files = new List<IncomingFile> {  new("virus.exe", 1_000, ExeHeader),
    };

        var errors = FileValidator.Validate(files);

        Assert.Single(errors);
        Assert.Contains("not allowed", errors[0]);
    }

    [Fact]
    public void File_larger_than_10_MB_is_rejected()
    {
        var files = new List<IncomingFile> { new("big.pdf", 11 * 1024 * 1024, PdfHeader) };

        var errors = FileValidator.Validate(files);

        Assert.Single(errors);
        Assert.Contains("larger than 10 MB", errors[0]);
    }


    [Fact]
    public void Exe_renamed_to_pdf_is_rejected()
    {
        var files = new List<IncomingFile> { new("invoice.pdf", 1_000, ExeHeader) };

        var errors = FileValidator.Validate(files);

        Assert.Single(errors);
        Assert.Contains("not a real '.pdf'", errors[0]);
    }
}