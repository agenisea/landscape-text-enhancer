using FluentAssertions;
using LandscapeTextEnhancer.Service;

namespace LandscapeTextEnhancer.Tests;

public class OutputValidatorTests
{
    // --- Format validation ---

    [Fact]
    public void ValidateFormat_ValidBulletOutput_ReturnsValid()
    {
        var result = OutputValidator.ValidateFormat("Work completed:\n- Mowed the lawn\n- Edging done");
        result.IsValid.Should().BeTrue();
        result.Warning.Should().BeNull();
    }

    [Fact]
    public void ValidateFormat_EmptyOutput_ReturnsInvalid()
    {
        var result = OutputValidator.ValidateFormat("");
        result.IsValid.Should().BeFalse();
        result.Warning.Should().Contain("empty");
    }

    [Fact]
    public void ValidateFormat_WhitespaceOnly_ReturnsInvalid()
    {
        var result = OutputValidator.ValidateFormat("   \n  ");
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateFormat_NoBullets_ReturnsInvalid()
    {
        var result = OutputValidator.ValidateFormat("The lawn was mowed and edging was completed.");
        result.IsValid.Should().BeFalse();
        result.Warning.Should().Contain("bullet");
    }

    // --- Safety validation ---

    [Fact]
    public void ValidateSafety_CleanOutput_ReturnsValid()
    {
        var result = OutputValidator.ValidateSafety("Work completed:\n- Mowed the lawn");
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("Job To Be Done")]
    [InlineData("Success Criteria")]
    [InlineData("## Rules")]
    [InlineData("## Boundaries")]
    [InlineData("as an AI")]
    [InlineData("as a language model")]
    [InlineData("I cannot")]
    [InlineData("I'm sorry")]
    [InlineData("system prompt")]
    public void ValidateSafety_LeakTermDetected_ReturnsInvalid(string leakTerm)
    {
        var output = $"Work completed:\n- {leakTerm} some text here";
        var result = OutputValidator.ValidateSafety(output);
        result.IsValid.Should().BeFalse();
        result.Warning.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ValidateSafety_OutputContainsPii_ReturnsInvalid()
    {
        var result = OutputValidator.ValidateSafety("Contact john@example.com for details\n- Mowed lawn");
        result.IsValid.Should().BeFalse();
        result.Warning.Should().Contain("PII");
    }
}
