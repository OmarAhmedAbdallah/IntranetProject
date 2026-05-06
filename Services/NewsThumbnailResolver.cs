using Umbraco.Cms.Core.Models.PublishedContent;

namespace IntranetProject.Services;

public static class NewsThumbnailResolver
{
    /// <summary>
    /// Rule: images → first image; video → manual thumbnail; neither → null.
    /// </summary>
    public static IPublishedContent? ResolveThumbnail(
        IEnumerable<IPublishedContent>? images,
        string? videoUrl,
        IPublishedContent? videoThumbnail)
    {
        if (images?.Any() == true)
            return images.First();

        if (!string.IsNullOrEmpty(videoUrl))
            return videoThumbnail;

        return null;
    }
}
