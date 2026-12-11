using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Application.Images;

namespace Schuelerfirma.Api.Tests.Images;

public class ImageUploadRulesTests
{
    [Theory]
    [InlineData("foto.jpg", "foto.jpg")]
    [InlineData("../../etc/passwd.jpg", "passwd.jpg")]
    [InlineData(@"C:\Users\anna\Bilder\urlaub.png", "urlaub.png")]
    [InlineData("  zeile\numbruch.jpg  ", "zeileumbruch.jpg")]
    [InlineData("../", "bild")]
    [InlineData("", "bild")]
    [InlineData(null, "bild")]
    public void FileNames_AreOnlyKeptAsText_WithoutPathOrControlCharacters(string? sent, string stored)
    {
        Assert.Equal(stored, ImageUploadPreparer.CleanFileName(sent));
    }

    [Fact]
    public void LongFileNames_AreShortened()
    {
        Assert.Equal(255, ImageUploadPreparer.CleanFileName(new string('a', 400) + ".jpg").Length);
    }

    [Theory]
    [InlineData("  Apfelsaft im Glas  ", "Apfelsaft im Glas")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void ImageInput_Description_IsTrimmed_AndBlankMeansNone(string? sent, string? stored)
    {
        var check = ImageRules.Check(new ImageInput(sent, 0, false));

        Assert.True(check.IsValid);
        Assert.Equal(stored, check.Description);
    }

    [Fact]
    public void ImageInput_TooLongDescription_IsInvalidAtDescription()
    {
        var check = ImageRules.Check(new ImageInput(new string('a', 501), 0, false));

        Assert.False(check.IsValid);
        Assert.Equal(nameof(ImageInput.Description), check.Field);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(ImageInput.MaxSortOrder + 1)]
    public void ImageInput_SortOrderOutsideTheLimits_IsInvalidAtSortOrder(int sortOrder)
    {
        var check = ImageRules.Check(new ImageInput(null, sortOrder, false));

        Assert.False(check.IsValid);
        Assert.Equal((nameof(ImageInput.SortOrder), ImageInput.InvalidSortOrderMessage), (check.Field, check.Message));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ImageInput.MaxSortOrder)]
    public void ImageInput_SortOrderAtTheLimits_IsValid(int sortOrder)
    {
        Assert.True(ImageRules.Check(new ImageInput(null, sortOrder, false)).IsValid);
    }

    private static ValidateOptionsResult Validate(ImageUploadOptions options) =>
        new DataAnnotationValidateOptions<ImageUploadOptions>(null).Validate(null, options);

    [Fact]
    public void DefaultOptions_AreValid()
    {
        Assert.True(Validate(new ImageUploadOptions()).Succeeded);
    }

    [Fact]
    public void RequestLimit_BelowTheFileLimit_IsRejected()
    {
        var result = Validate(new ImageUploadOptions { MaxFileSizeBytes = 2_000, MaxRequestSizeBytes = 1_000 });

        Assert.True(result.Failed);
        Assert.Contains("MaxRequestSizeBytes", result.FailureMessage);
    }

    [Fact]
    public void FileLimit_AboveTheColumnSize_IsRejected()
    {
        var result = Validate(new ImageUploadOptions { MaxFileSizeBytes = 20 * 1024 * 1024, MaxRequestSizeBytes = 40 * 1024 * 1024 });

        Assert.True(result.Failed);
        Assert.Contains("MaxFileSizeBytes", result.FailureMessage);
    }
}
