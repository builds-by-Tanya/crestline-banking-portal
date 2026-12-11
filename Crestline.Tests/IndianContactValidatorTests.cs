using Crestline.Core.Validation;
using Xunit;

namespace Crestline.Tests;

public sealed class IndianContactValidatorTests
{
    [Theory]
    [InlineData("+91 98765 43210", "+919876543210")]
    [InlineData("9876543210", "+919876543210")]
    [InlineData("91-9876543210", "+919876543210")]
    [InlineData("6123456789", "+916123456789")]
    [InlineData("+917987654321", "+917987654321")]
    [InlineData("88001 12233", "+918800112233")]
    public void TryNormalizeMobile_ValidIndianNumbers_NormalizesToPlus91(string raw, string expected)
    {
        var ok = IndianContactValidator.TryNormalizeMobile(raw, out var normalized);

        Assert.True(ok);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("5876543210")]
    [InlineData("+1 555 234 5678")]
    [InlineData("987654321")]
    [InlineData("98765432101")]
    [InlineData("98765abcde")]
    [InlineData("")]
    public void TryNormalizeMobile_InvalidNumbers_ReturnsFalse(string raw)
    {
        var ok = IndianContactValidator.TryNormalizeMobile(raw, out var normalized);

        Assert.False(ok);
        Assert.Equal(string.Empty, normalized);
    }

    [Theory]
    [InlineData("110001", "110001")]
    [InlineData(" 560025 ", "560025")]
    [InlineData("400001", "400001")]
    public void TryNormalizePinCode_ValidIndianPinCodes_Succeeds(string raw, string expected)
    {
        var ok = IndianContactValidator.TryNormalizePinCode(raw, out var normalized);

        Assert.True(ok);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("011001")]
    [InlineData("11001")]
    [InlineData("1100012")]
    [InlineData("1100A1")]
    [InlineData("")]
    public void TryNormalizePinCode_InvalidPinCodes_ReturnsFalse(string raw)
    {
        var ok = IndianContactValidator.TryNormalizePinCode(raw, out _);

        Assert.False(ok);
    }
}
