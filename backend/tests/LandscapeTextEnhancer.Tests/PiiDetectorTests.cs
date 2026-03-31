using FluentAssertions;
using LandscapeTextEnhancer.Core;

namespace LandscapeTextEnhancer.Tests;

public class PiiDetectorTests
{
    [Theory]
    [InlineData("contact john@example.com for details")]
    [InlineData("email user.name+tag@domain.co.uk")]
    public void Scan_DetectsEmail(string input)
    {
        var result = PiiDetector.Scan(input);
        result.HasPii.Should().BeTrue();
        result.TypesFound.Should().Contain("email");
    }

    [Theory]
    [InlineData("call 555-123-4567")]
    [InlineData("phone (555) 123-4567")]
    [InlineData("reach me at +1 555-123-4567")]
    [InlineData("number 555.123.4567")]
    public void Scan_DetectsPhone(string input)
    {
        var result = PiiDetector.Scan(input);
        result.HasPii.Should().BeTrue();
        result.TypesFound.Should().Contain("phone");
    }

    [Fact]
    public void Scan_DetectsSsn()
    {
        var result = PiiDetector.Scan("ssn is 123-45-6789");
        result.HasPii.Should().BeTrue();
        result.TypesFound.Should().Contain("ssn");
    }

    [Fact]
    public void Scan_DetectsMultiplePiiTypes()
    {
        var result = PiiDetector.Scan("email john@test.com and call 555-123-4567");
        result.HasPii.Should().BeTrue();
        result.TypesFound.Should().Contain("email");
        result.TypesFound.Should().Contain("phone");
    }

    [Theory]
    [InlineData("mowed the lawn on 03/15/2024")]
    [InlineData("scheduled for 2026-03-29")]
    [InlineData("order ORD-1234 completed")]
    [InlineData("arrived at 123 oak st did cleanup")]
    [InlineData("used 5 bags of mulch")]
    public void Scan_NoFalsePositives(string input)
    {
        var result = PiiDetector.Scan(input);
        result.HasPii.Should().BeFalse();
        result.TypesFound.Should().BeEmpty();
    }

    [Fact]
    public void Scan_CleanText_ReturnsNoPii()
    {
        var result = PiiDetector.Scan("got to site had to mow evrything weeds bad");
        result.HasPii.Should().BeFalse();
        result.TypesFound.Should().BeEmpty();
    }
}
