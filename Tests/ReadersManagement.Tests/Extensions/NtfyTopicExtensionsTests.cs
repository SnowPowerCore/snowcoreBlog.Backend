using FluentAssertions;
using snowcoreBlog.Backend.ReadersManagement.Extensions;

namespace snowcoreBlog.Backend.ReadersManagement.Tests.Extensions;

public class NtfyTopicExtensionsTests
{
    [Theory]
    [InlineData("snowcore-reader")]
    [InlineData("reader_01")]
    [InlineData("a")]
    public void IsNtfyTopicValid_ValidTopic_ReturnsTrue(string topic)
    {
        // Act
        var result = topic.IsNtfyTopicValid();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("with.dot")]
    [InlineData("with/slash")]
    public void IsNtfyTopicValid_InvalidCharacters_ReturnsFalse(string topic)
    {
        // Act
        var result = topic.IsNtfyTopicValid();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsNtfyTopicValid_TopicLongerThan64Chars_ReturnsFalse()
    {
        // Arrange
        var topic = new string('a', 65);

        // Act
        var result = topic.IsNtfyTopicValid();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsNtfyTopicValid_TopicWith64Chars_ReturnsTrue()
    {
        // Arrange
        var topic = new string('a', 64);

        // Act
        var result = topic.IsNtfyTopicValid();

        // Assert
        result.Should().BeTrue();
    }
}