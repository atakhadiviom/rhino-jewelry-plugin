using RhinoJewelry.Core.Materials;
using RhinoJewelry.Core.Sizing;
using Xunit;

namespace RhinoJewelry.Tests;

public class SizingAndMetalTests
{
    [Theory]
    [InlineData("7", 17.32)]
    [InlineData("6 1/2", 16.91)]
    [InlineData("10", 19.76)]
    public void UsSizesGiveExpectedDiameter(string size, double mm) =>
        Assert.Equal(mm, FingerSize.ToDiameterMm(SizeSystem.US, size), 2);

    [Fact]
    public void EuSizeIsCircumference() =>
        Assert.Equal(54.0, FingerSize.ToCircumferenceMm(SizeSystem.EU, "54"), 6);

    [Fact]
    public void UkLettersStepUp()
    {
        double m = FingerSize.ToDiameterMm(SizeSystem.UK, "M");
        double mHalf = FingerSize.ToDiameterMm(SizeSystem.UK, "M 1/2");
        double n = FingerSize.ToDiameterMm(SizeSystem.UK, "N");
        Assert.True(m < mHalf && mHalf < n);
        // UK N is close to US 6 3/4 on common charts.
        Assert.InRange(FingerSize.DiameterToUs(n), 6.5, 7.0);
    }

    [Fact]
    public void BadUkSizeThrows() =>
        Assert.Throws<System.FormatException>(() => FingerSize.ToDiameterMm(SizeSystem.UK, "AA"));

    [Fact]
    public void UsRoundTrip() => Assert.Equal(7.0, FingerSize.DiameterToUs(FingerSize.ToDiameterMm(SizeSystem.US, "7")));

    [Fact]
    public void MetalWeightFromVolume()
    {
        // 1 cm³ of 18K yellow gold.
        Assert.Equal(15.5, Metals.Grams(1000, Metals.Get("au18y")), 6);
        Assert.Equal(1.0, Metals.Pennyweights(Metals.GramsPerPennyweight), 6);
    }
}
