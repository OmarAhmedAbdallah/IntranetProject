using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace IntranetProject.Composers;

public class NewsTestModeComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.Services.AddHostedService<NewsTestModeSeedService>();
}

public class NewsTestModeSeedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _config;
    private readonly IHostApplicationLifetime _appLifetime;
    private readonly ILogger<NewsTestModeSeedService> _logger;

    public NewsTestModeSeedService(
        IServiceProvider serviceProvider,
        IConfiguration config,
        IHostApplicationLifetime appLifetime,
        ILogger<NewsTestModeSeedService> logger)
    {
        _serviceProvider = serviceProvider;
        _config          = config;
        _appLifetime     = appLifetime;
        _logger          = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_config.GetValue<bool>("IntranetSettings:NewsTestMode"))
            return Task.CompletedTask;

        _appLifetime.ApplicationStarted.Register(() => _ = SeedAsync());
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SeedAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            using var probe = _serviceProvider.CreateScope();
            if (probe.ServiceProvider.GetRequiredService<IRuntimeState>().Level == RuntimeLevel.Run)
                break;
            await Task.Delay(500);
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var sp = scope.ServiceProvider;

            if (sp.GetRequiredService<IRuntimeState>().Level != RuntimeLevel.Run)
            {
                _logger.LogWarning("NewsTestMode seed skipped — Umbraco not in Run state.");
                return;
            }

            EnsureDataTypes(
                sp.GetRequiredService<IDataTypeService>(),
                sp.GetRequiredService<PropertyEditorCollection>(),
                sp.GetRequiredService<IConfigurationEditorJsonSerializer>());

            await EnsureDocumentTypesAsync(
                sp.GetRequiredService<IContentTypeService>(),
                sp.GetRequiredService<IDataTypeService>(),
                sp.GetRequiredService<IShortStringHelper>(),
                sp.GetRequiredService<ITemplateService>());

            EnsureSampleContent(sp.GetRequiredService<IContentService>());

            _logger.LogInformation("NewsTestMode seed completed.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "NewsTestMode seed failed.");
        }
    }

    // ── Data Types ────────────────────────────────────────────────────────────

    // Umbraco 14+ splits property editors into a server-side alias (EditorAlias)
    // and a backoffice UI alias (EditorUiAlias). Both must be set when creating data types.
    private const string MediaPickerUiAlias = "Umb.PropertyEditorUi.MediaPicker";

    private static void EnsureDataTypes(
        IDataTypeService dataTypeService,
        PropertyEditorCollection propertyEditors,
        IConfigurationEditorJsonSerializer configSerializer)
    {
        // No "filter" key — in Umbraco 14+ it expects GUIDs, not aliases. Omit to allow all media.
        EnsureDataType("News - Article Images",
            new Dictionary<string, object?> { ["multiple"] = true },
            dataTypeService, propertyEditors, configSerializer);

        EnsureDataType("News - Video Thumbnail",
            new Dictionary<string, object?> { ["multiple"] = false },
            dataTypeService, propertyEditors, configSerializer);
    }

    private static void EnsureDataType(
        string name,
        Dictionary<string, object?> config,
        IDataTypeService dataTypeService,
        PropertyEditorCollection propertyEditors,
        IConfigurationEditorJsonSerializer configSerializer)
    {
        var existing = dataTypeService.GetDataType(name);
        if (existing is not null)
        {
            bool needsSave = false;

            if (string.IsNullOrEmpty(existing.EditorUiAlias))
            {
                existing.EditorUiAlias = MediaPickerUiAlias;
                needsSave = true;
            }

            // Remove stale "filter" key that triggers "chosen media type is invalid"
            if (existing.ConfigurationData?.ContainsKey("filter") == true)
            {
                existing.ConfigurationData = config;
                needsSave = true;
            }

            if (needsSave)
                dataTypeService.Save(existing);

            return;
        }

        var editor   = propertyEditors[Constants.PropertyEditors.Aliases.MediaPicker3];
        var dataType = new DataType(editor, configSerializer)
        {
            Name          = name,
            EditorUiAlias = MediaPickerUiAlias
        };
        dataType.ConfigurationData = config;
        dataTypeService.Save(dataType);
    }

    // ── Templates ─────────────────────────────────────────────────────────────

    // IFileService no longer handles templates in Umbraco 14+; use ITemplateService instead.
    private static async Task<ITemplate?> EnsureTemplateAsync(
        string alias,
        string name,
        ITemplateService templateService)
    {
        var existing = await templateService.GetAsync(alias);
        if (existing is not null)
            return existing;

        var result = await templateService.CreateAsync(name, alias, string.Empty, Constants.Security.SuperUserKey);
        return result.Success ? await templateService.GetAsync(alias) : null;
    }

    // ── Document Types ────────────────────────────────────────────────────────

    private static async Task EnsureDocumentTypesAsync(
        IContentTypeService contentTypeService,
        IDataTypeService dataTypeService,
        IShortStringHelper shortStringHelper,
        ITemplateService templateService)
    {
        var newsListTemplate    = await EnsureTemplateAsync("NewsList",    "News List",    templateService);
        var newsArticleTemplate = await EnsureTemplateAsync("NewsArticle", "News Article", templateService);

        // ── News Root ──
        var newsRoot = contentTypeService.Get("newsRoot");
        bool newsRootIsNew = newsRoot is null;
        newsRoot ??= new ContentType(shortStringHelper, -1)
        {
            Alias         = "newsRoot",
            Name          = "News Root",
            Icon          = "icon-folder color-blue",
            AllowedAsRoot = true
        };

        // Assign template if missing (handles both new and previously-saved-without-template)
        if (newsListTemplate is not null && newsRoot.DefaultTemplate is null)
        {
            newsRoot.AllowedTemplates = [newsListTemplate];
            newsRoot.SetDefaultTemplate(newsListTemplate);
            contentTypeService.Save(newsRoot);
        }
        else if (newsRootIsNew)
        {
            contentTypeService.Save(newsRoot);
        }

        // ── News Article ──
        var newsArticle = contentTypeService.Get("newsArticle");
        bool newsArticleIsNew = newsArticle is null;
        newsArticle ??= new ContentType(shortStringHelper, -1)
        {
            Alias = "newsArticle",
            Name  = "News Article",
            Icon  = "icon-newspaper color-blue"
        };

        if (newsArticleTemplate is not null && newsArticle.DefaultTemplate is null)
        {
            newsArticle.AllowedTemplates = [newsArticleTemplate];
            newsArticle.SetDefaultTemplate(newsArticleTemplate);
        }

        if (newsArticleIsNew)
        {
            var imagesDataType     = dataTypeService.GetDataType("News - Article Images")!;
            var videoThumbDataType = dataTypeService.GetDataType("News - Video Thumbnail")!;
            var textboxDataType    = dataTypeService.GetDataType("Textstring")!;

            var mediaTab = new PropertyGroup(true)
            {
                Name      = "Media",
                Alias     = "media",
                Type      = PropertyGroupType.Tab,
                SortOrder = 10
            };

            mediaTab.PropertyTypes!.Add(new PropertyType(shortStringHelper, imagesDataType)
            {
                Alias     = "images",
                Name      = "Images",
                SortOrder = 10
            });
            mediaTab.PropertyTypes.Add(new PropertyType(shortStringHelper, textboxDataType)
            {
                Alias       = "videoUrl",
                Name        = "Video URL",
                Description = "Enter YouTube or Vimeo URL for video articles.",
                SortOrder   = 20
            });
            mediaTab.PropertyTypes.Add(new PropertyType(shortStringHelper, videoThumbDataType)
            {
                Alias       = "videoThumbnail",
                Name        = "Video Thumbnail",
                Description = "Required when a Video URL is provided. Leave empty for image-only articles.",
                SortOrder   = 30
            });

            newsArticle.PropertyGroups.Add(mediaTab);
            contentTypeService.Save(newsArticle);

            var newsRootType = contentTypeService.Get("newsRoot")!;
            newsRootType.AllowedContentTypes = [new ContentTypeSort(newsArticle.Key, 0, newsArticle.Alias)];
            contentTypeService.Save(newsRootType);
        }
        else if (newsArticleTemplate is not null && newsArticle.DefaultTemplate is null)
        {
            contentTypeService.Save(newsArticle);
        }
    }

    // ── Sample Content ────────────────────────────────────────────────────────

    private static void EnsureSampleContent(IContentService contentService)
    {
        if (contentService.GetRootContent().Any(c => c.ContentType.Alias == "newsRoot"))
            return;

        var newsRoot = contentService.Create("Company News", -1, "newsRoot");
        contentService.Save(newsRoot);

        var videoArticle = contentService.Create("CEO Address: Annual Meeting", newsRoot.Id, "newsArticle");
        videoArticle.SetValue("videoUrl", "https://www.youtube.com/watch?v=dQw4w9WgXcQ");
        contentService.Save(videoArticle);

        var article2 = contentService.Create("Tech Update: Q2 2025", newsRoot.Id, "newsArticle");
        contentService.Save(article2);

        var article3 = contentService.Create("Team Spotlight: Design Department", newsRoot.Id, "newsArticle");
        contentService.Save(article3);
    }
}
