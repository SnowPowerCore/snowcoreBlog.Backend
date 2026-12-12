namespace snowcoreBlog.Backend.Documents.Extensions;

/// <summary>
/// Builds the absolute public download URL for a stored document from
/// <c>Documents:PublicBaseUrl</c>. Shared by the upload result step and the
/// metadata endpoints so the URL shape stays identical everywhere.
/// </summary>
public static class DocumentUrlBuilder
{
    public static string BuildDownloadUrl(string publicBaseUrl, Guid id) =>
        $"{publicBaseUrl.TrimEnd('/')}/download/{id}";
}
