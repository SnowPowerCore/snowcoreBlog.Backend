using System.Buffers;
using MassTransit;
using snowcoreBlog.Backend.Push.Core.Contracts;

namespace snowcoreBlog.Backend.ReadersManagement.Extensions;

public static class NtfyTopicExtensions
{
    // ntfy topic charset: letters, digits, underscore and dash, 1-64 characters.
    private const int MaxNtfyTopicLength = 64;

    private static readonly SearchValues<char> AllowedTopicChars =
        SearchValues.Create("-_0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    public static bool IsNtfyTopicValid(this string topic) =>
        topic.Length is > 0 and <= MaxNtfyTopicLength &&
        !topic.AsSpan().ContainsAnyExcept(AllowedTopicChars);
}