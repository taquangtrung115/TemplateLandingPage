namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Helpers;

using OnePortal.Application.UseCases.V1.PhotoPrint.Helpers;
using OnePortal.Contract.Services.V1.PhotoPrint.Orders;
using OnePortal.Contract.Services.V1.PhotoPrint.Products;
using Xunit;

public sealed class PhotoPricingCalculatorTests
{
    [Fact]
    public void AreaPricingUsesMinimumSurfaceRushAndBestEligibleQuantityTier()
    {
        var result = PhotoPricingCalculator.Calculate(
            "PerSqm", 100_000, null, new PhotoSurfaceDto("Matte", null, 20_000, null, null),
            width: 20, height: 25, minimumArea: .1m, quantity: 10,
            finishing: [new PhotoFinishingDto("Frame", 5_000, "PerUnit")],
            discounts: [new(20, 20), new(10, 10), new(5, 5)], rushPercent: 20);

        Assert.Equal(new PhotoPricingResult(18_360, 183_600, 20_400), result);
    }

    [Fact]
    public void SizeTierRoundsTheWholeLineIndependentlyOfTheDisplayedUnitPrice()
    {
        var result = PhotoPricingCalculator.Calculate("PerPrintSizeTier", 2_000, 1_005, null,
            10, 15, 0, 3, [], [new(3, 10)], 0);

        Assert.Equal(new PhotoPricingResult(905, 2_714, 302), result);
    }

    [Theory]
    [InlineData(3000, 2000, 30, "Fill", 254)]
    [InlineData(2000, 3000, 30, "Fill", 254)]
    [InlineData(3000, 2000, 20, "Fit", 381)]
    [InlineData(0, 2000, 20, "Fill", 0)]
    public void DpiAccountsForImageOrientationAndFitMode(int width, int height, int widthCm, string fitMode, int dpi)
        => Assert.Equal(dpi, PhotoPricingCalculator.EvaluateDpi(width, height, widthCm, 20, fitMode));
}
