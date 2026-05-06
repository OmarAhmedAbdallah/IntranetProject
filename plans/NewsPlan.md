# News Article Media & Thumbnail Plan

## Context

The Company News feature needs a flexible media model for News Article content editors. Articles may contain multiple images, a single image, or a video URL. The thumbnail displayed on the news list must be derived automatically from images when possible, and manually specified when the article is video-based.

A **test mode** flag in `appsettings.json` automatically seeds the Umbraco backoffice with Document Types and sample content on startup when enabled.

---

## 1. Umbraco Backoffice

### Folder Organization

**Document Types:**
```
Document Types/
└── News/
    ├── News Root        (container page, allows News Article children)
    └── News Article     (individual article)
```

**Data Types:**
```
Data Types/
└── News/
    ├── News - Article Images    (Multiple Media Picker, Image only)
    └── News - Video Thumbnail   (Media Picker, single Image)
```
Built-in **Textstring** data type is reused for Video URL.

### Properties on News Article — "Media" tab

| Property Name   | Alias            | Data Type                      | Notes                                                        |
|-----------------|------------------|-------------------------------|--------------------------------------------------------------|
| Images          | `images`         | News - Article Images          | 0–∞ items. First image auto-becomes thumbnail.               |
| Video URL       | `videoUrl`       | Textstring (built-in)          | Paste YouTube/Vimeo URL. Used when no images are uploaded.   |
| Video Thumbnail | `videoThumbnail` | News - Video Thumbnail         | Required when Video URL is set; ignored otherwise.           |

**Description hint on `videoThumbnail`:** "Required when a Video URL is provided. Leave empty for image-only articles."

---

## 2. Thumbnail Logic (`Services/NewsThumbnailResolver.cs`)

Decision order:

```
1. images.Any()          → use images.First()      // handles 1 or many images
2. videoUrl not empty    → use videoThumbnail       // video article, manual thumbnail
3. neither               → return null              // no thumbnail rendered
```

Extracted into a static helper so Razor views stay thin and unit tests can run without Umbraco runtime.

---

## 3. Test Mode (`IntranetSettings:NewsTestMode`)

- `false` (default): no seeding
- `true`: `NewsTestModeComposer` seeds Document Types and sample content on startup; idempotent

---

## 4. Unit Tests (`IntranetProject.Tests/`)

xUnit test project. Tests `NewsThumbnailResolver` using NSubstitute mocks for `IPublishedContent` — no Umbraco runtime required.

| Scenario                        | Expected       |
|---------------------------------|----------------|
| Multiple images, no video       | First image    |
| Single image, no video          | That image     |
| No images, video + thumbnail    | Thumbnail      |
| No images, video, no thumbnail  | null           |
| No images, no video             | null           |

---

## 5. Files Created/Modified

| File | Purpose |
|------|---------|
| `Plans/NewsPlan.md` | This document |
| `Services/NewsThumbnailResolver.cs` | Thumbnail selection logic |
| `Composers/NewsTestModeComposer.cs` | Startup seed on flag |
| `Views/NewsList.cshtml` | News listing with thumbnail |
| `Views/NewsArticle.cshtml` | Article detail |
| `appsettings.json` | Added `IntranetSettings.NewsTestMode` |
| `IntranetProject.Tests/` | xUnit test project |
