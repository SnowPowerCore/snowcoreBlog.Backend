namespace snowcoreBlog.Backend.Push.Options;

/// <summary>
/// ntfy server settings. ServerUri defaults to the public ntfy.sh instance;
/// AccessToken enables token-authenticated delivery (ntfy.sh protected topics
/// and higher rate limits). Both are overridden via configuration ("Ntfy" section)
/// or the Ntfy__ServerUri / Ntfy__AccessToken environment variables.
/// </summary>
public sealed record NtfyOptions
{
    public const string DefaultServerUri = "https://ntfy.sh";

    public string ServerUri { get; init; } = DefaultServerUri;

    public string AccessToken { get; init; } = string.Empty;
}