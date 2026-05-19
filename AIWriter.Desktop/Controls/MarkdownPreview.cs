using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MarkdownInline = Markdig.Syntax.Inlines.Inline;

namespace AIWriter.Desktop.Controls;

public sealed class MarkdownPreview : ContentControl
{
    public static readonly StyledProperty<string> MarkdownProperty = AvaloniaProperty.Register<MarkdownPreview, string>(nameof(Markdown), string.Empty);

    private static readonly HttpClient ImageHttpClient = new();
    private static readonly ConcurrentDictionary<string, Task<IImage?>> ImageSourceTasks = new(StringComparer.Ordinal);
    private static readonly SemaphoreSlim ImageLoadSemaphore = new(4);

    private readonly ObservableCollection<MarkdownPreviewItem> markdownPreviewItems = [];

    private readonly ItemsControl previewItemsControl = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Focusable = false
    };

    private readonly MarkdownPipeline markdownPipeline = new MarkdownPipelineBuilder().Build();
    private int currentRenderVersion;

    public MarkdownPreview()
    {
        previewItemsControl.ItemTemplate = new MarkdownPreviewItemTemplate(this);
        previewItemsControl.ItemsSource = markdownPreviewItems;
        Content = previewItemsControl;
    }

    public string Markdown
    {
        get => GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MarkdownProperty)
        {
            string markdownContent = change.NewValue as string ?? string.Empty;
            RenderMarkdown(markdownContent);
        }
    }

    private void RenderMarkdown(string? markdownContent)
    {
        currentRenderVersion++;

        MarkdownDocument markdownDocument = Markdig.Markdown.Parse(markdownContent ?? string.Empty, markdownPipeline);
        List<MarkdownPreviewItem> nextMarkdownPreviewItems =
        [
            .. markdownDocument.Select(markdownBlock => new MarkdownPreviewItem
            {
                MarkdownBlock = markdownBlock,
                NestingLevel = 0
            })
        ];

        if (nextMarkdownPreviewItems.Count == 0)
        {
            nextMarkdownPreviewItems.Add(new());
        }

        ReplacePreviewItems(nextMarkdownPreviewItems);
    }

    private void ReplacePreviewItems(IReadOnlyList<MarkdownPreviewItem> nextMarkdownPreviewItems)
    {
        int sharedItemCount = Math.Min(markdownPreviewItems.Count, nextMarkdownPreviewItems.Count);

        for (int itemIndex = 0; itemIndex < sharedItemCount; itemIndex++)
        {
            markdownPreviewItems[itemIndex] = nextMarkdownPreviewItems[itemIndex];
        }

        while (markdownPreviewItems.Count > nextMarkdownPreviewItems.Count)
        {
            markdownPreviewItems.RemoveAt(markdownPreviewItems.Count - 1);
        }

        for (int itemIndex = sharedItemCount; itemIndex < nextMarkdownPreviewItems.Count; itemIndex++)
        {
            markdownPreviewItems.Add(nextMarkdownPreviewItems[itemIndex]);
        }
    }

    private Control CreateBlockControl(Block markdownBlock, int nestingLevel) =>
        markdownBlock switch
        {
            HeadingBlock headingBlock => CreateHeadingBlock(headingBlock),
            ParagraphBlock paragraphBlock => CreateParagraphBlock(paragraphBlock),
            ListBlock listBlock => CreateListBlock(listBlock, nestingLevel),
            QuoteBlock quoteBlock => CreateQuoteBlock(quoteBlock, nestingLevel),
            CodeBlock codeBlock => CreateCodeBlock(codeBlock),
            ThematicBreakBlock => CreateThematicBreakBlock(),
            ContainerBlock containerBlock => CreateContainerBlock(containerBlock, nestingLevel),
            _ => CreateTextBlock(markdownBlock.ToString() ?? string.Empty, 14, FontWeight.Normal)
        };

    private Control CreateHeadingBlock(HeadingBlock headingBlock)
    {
        double fontSize = headingBlock.Level switch
        {
            1 => 24,
            2 => 20,
            3 => 17,
            _ => 15
        };

        TextBlock textBlock = CreateTextBlock(string.Empty, fontSize, FontWeight.SemiBold);

        if (textBlock.Inlines != null)
        {
            AddInlineContent(textBlock.Inlines, headingBlock.Inline);
        }

        return textBlock;
    }

    private Control CreateParagraphBlock(ParagraphBlock paragraphBlock)
    {
        if (paragraphBlock.Inline != null && ContainsImageInline(paragraphBlock.Inline))
        {
            return CreateParagraphWithImagesBlock(paragraphBlock.Inline);
        }

        TextBlock textBlock = CreateTextBlock(string.Empty, 14, FontWeight.Normal);

        if (textBlock.Inlines != null)
        {
            AddInlineContent(textBlock.Inlines, paragraphBlock.Inline);
        }

        return textBlock;
    }

    private Control CreateParagraphWithImagesBlock(ContainerInline paragraphInline)
    {
        StackPanel paragraphStackPanel = new()
        {
            Spacing = 8
        };

        TextBlock currentTextBlock = CreateTextBlock(string.Empty, 14, FontWeight.Normal);

        foreach (MarkdownInline markdownInline in paragraphInline)
        {
            if (markdownInline is LinkInline { IsImage: true } imageLinkInline)
            {
                AddTextBlockWhenNotEmpty(paragraphStackPanel, currentTextBlock);
                paragraphStackPanel.Children.Add(CreateImageBlock(imageLinkInline));
                currentTextBlock = CreateTextBlock(string.Empty, 14, FontWeight.Normal);
                continue;
            }

            if (currentTextBlock.Inlines != null)
            {
                AddInline(currentTextBlock.Inlines, markdownInline);
            }
        }

        AddTextBlockWhenNotEmpty(paragraphStackPanel, currentTextBlock);

        return paragraphStackPanel;
    }

    private Control CreateImageBlock(LinkInline imageLinkInline)
    {
        string imageSourceText = imageLinkInline.Url?.Trim() ?? string.Empty;
        string alternativeText = GetImageAlternativeText(imageLinkInline);
        int imageRenderVersion = currentRenderVersion;

        Grid imageGrid = new()
        {
            Height = 260,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsHitTestVisible = false
        };

        Image imageControl = new()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            MaxHeight = 260,
            Stretch = Stretch.Uniform,
            IsVisible = false,
            IsHitTestVisible = false
        };

        TextBlock fallbackTextBlock = CreateTextBlock(CreateImageFallbackText(alternativeText, imageSourceText), 13, FontWeight.Normal);
        fallbackTextBlock.VerticalAlignment = VerticalAlignment.Center;
        fallbackTextBlock.IsHitTestVisible = false;

        imageGrid.Children.Add(imageControl);
        imageGrid.Children.Add(fallbackTextBlock);

        LoadImageSource(imageControl, fallbackTextBlock, imageSourceText, imageRenderVersion);

        return imageGrid;
    }

    private Control CreateListBlock(ListBlock listBlock, int nestingLevel)
    {
        StackPanel listStackPanel = new()
        {
            Spacing = 4,
            Margin = new(nestingLevel * 14, 0, 0, 0)
        };

        int orderedListItemNumber = GetOrderedListStart(listBlock);

        foreach (Block listChildBlock in listBlock)
        {
            if (listChildBlock is not ListItemBlock listItemBlock)
            {
                continue;
            }

            StackPanel rowStackPanel = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8
            };

            TextBlock markerTextBlock = new()
            {
                Text = listBlock.IsOrdered ? $"{orderedListItemNumber.ToString(CultureInfo.InvariantCulture)}." : "•",
                TextAlignment = TextAlignment.Right,
                Width = 28
            };

            StackPanel itemStackPanel = new()
            {
                Spacing = 4
            };

            foreach (Block itemChildBlock in listItemBlock)
            {
                itemStackPanel.Children.Add(CreateBlockControl(itemChildBlock, nestingLevel + 1));
            }

            rowStackPanel.Children.Add(markerTextBlock);
            rowStackPanel.Children.Add(itemStackPanel);
            listStackPanel.Children.Add(rowStackPanel);

            orderedListItemNumber++;
        }

        return listStackPanel;
    }

    private Control CreateQuoteBlock(QuoteBlock quoteBlock, int nestingLevel)
    {
        StackPanel quoteStackPanel = new()
        {
            Spacing = 6
        };

        foreach (Block quoteChildBlock in quoteBlock)
        {
            quoteStackPanel.Children.Add(CreateBlockControl(quoteChildBlock, nestingLevel + 1));
        }

        Border quoteBorder = new()
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new(3, 0, 0, 0),
            Padding = new(10, 0, 0, 0),
            Margin = new(nestingLevel * 14, 0, 0, 0),
            Child = quoteStackPanel
        };

        return quoteBorder;
    }

    private Control CreateCodeBlock(CodeBlock codeBlock)
    {
        TextBlock codeTextBlock = CreateTextBlock(codeBlock.Lines.ToString(), 13, FontWeight.Normal);
        codeTextBlock.FontFamily = FontFamily.Parse("Consolas");
        codeTextBlock.TextWrapping = TextWrapping.NoWrap;

        Border codeBorder = new()
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new(1),
            CornerRadius = new(6),
            Padding = new(10),
            Child = codeTextBlock
        };

        return codeBorder;
    }

    private Control CreateThematicBreakBlock()
    {
        Border border = new()
        {
            Background = Brushes.Gray,
            Height = 1,
            Opacity = 0.45,
            Margin = new(0, 6, 0, 6)
        };

        return border;
    }

    private Control CreateContainerBlock(ContainerBlock containerBlock, int nestingLevel)
    {
        StackPanel stackPanel = new()
        {
            Spacing = 8
        };

        foreach (Block childBlock in containerBlock)
        {
            stackPanel.Children.Add(CreateBlockControl(childBlock, nestingLevel));
        }

        return stackPanel;
    }

    private void LoadImageSource(Image imageControl, TextBlock fallbackTextBlock, string imageSourceText, int imageRenderVersion)
    {
        if (string.IsNullOrWhiteSpace(imageSourceText))
        {
            return;
        }

        if (Uri.TryCreate(imageSourceText, UriKind.Absolute, out Uri? absoluteUri))
        {
            if (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps)
            {
                string remoteImageCacheKey = absoluteUri.AbsoluteUri;
                _ = LoadImageControlAsync(imageControl, fallbackTextBlock, remoteImageCacheKey, () => TryLoadRemoteImageSourceAsync(absoluteUri), imageRenderVersion);
                return;
            }

            if (absoluteUri.IsFile)
            {
                string absoluteLocalImagePath = Path.GetFullPath(absoluteUri.LocalPath);
                _ = LoadImageControlAsync(imageControl, fallbackTextBlock, absoluteLocalImagePath, () => TryLoadLocalImageSourceAsync(absoluteLocalImagePath), imageRenderVersion);
            }

            return;
        }

        string localImagePath = ResolveRelativeImagePath(imageSourceText);
        _ = LoadImageControlAsync(imageControl, fallbackTextBlock, localImagePath, () => TryLoadLocalImageSourceAsync(localImagePath), imageRenderVersion);
    }

    private async Task LoadImageControlAsync(Image imageControl, TextBlock fallbackTextBlock, string imageSourceCacheKey, Func<Task<IImage?>> imageSourceFactory, int imageRenderVersion)
    {
        IImage? imageSource = await GetCachedImageSourceAsync(imageSourceCacheKey, imageSourceFactory);

        Dispatcher.UIThread.Post(() =>
        {
            if (imageRenderVersion == currentRenderVersion)
            {
                ApplyImageSource(imageControl, fallbackTextBlock, imageSource);
            }
        });
    }

    private static Task<IImage?> GetCachedImageSourceAsync(string imageSourceCacheKey, Func<Task<IImage?>> imageSourceFactory)
    {
        Task<IImage?> imageSourceTask = ImageSourceTasks.GetOrAdd(imageSourceCacheKey, _ => LoadImageSourceWithThrottleAsync(imageSourceFactory));

        return imageSourceTask;
    }

    private static async Task<IImage?> LoadImageSourceWithThrottleAsync(Func<Task<IImage?>> imageSourceFactory)
    {
        await ImageLoadSemaphore.WaitAsync();

        try
        {
            IImage? imageSource = await imageSourceFactory();

            return imageSource;
        }
        finally
        {
            ImageLoadSemaphore.Release();
        }
    }

    private static async Task<IImage?> TryLoadRemoteImageSourceAsync(Uri imageUri)
    {
        try
        {
            await using Stream remoteImageStream = await ImageHttpClient.GetStreamAsync(imageUri);
            using MemoryStream imageMemoryStream = new();
            await remoteImageStream.CopyToAsync(imageMemoryStream);
            imageMemoryStream.Position = 0;

            Bitmap bitmap = new(imageMemoryStream);

            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static IImage? TryLoadLocalImageSource(string imagePath)
    {
        try
        {
            if (!File.Exists(imagePath))
            {
                return null;
            }

            Bitmap bitmap = new(imagePath);

            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static Task<IImage?> TryLoadLocalImageSourceAsync(string imagePath) => Task.Run(() => TryLoadLocalImageSource(imagePath));

    private static void ApplyImageSource(Image imageControl, TextBlock fallbackTextBlock, IImage? imageSource)
    {
        if (imageSource is null)
        {
            imageControl.IsVisible = false;
            fallbackTextBlock.IsVisible = true;
            return;
        }

        imageControl.Source = imageSource;
        imageControl.IsVisible = true;
        fallbackTextBlock.IsVisible = false;
    }

    private static string ResolveRelativeImagePath(string imageSourceText)
    {
        if (Path.IsPathRooted(imageSourceText))
        {
            return imageSourceText;
        }

        string currentDirectory = Directory.GetCurrentDirectory();
        string localImagePath = Path.GetFullPath(Path.Combine(currentDirectory, imageSourceText));

        return localImagePath;
    }

    private static TextBlock CreateTextBlock(string text, double fontSize, FontWeight fontWeight)
    {
        TextBlock textBlock = new()
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = fontWeight,
            TextWrapping = TextWrapping.Wrap
        };

        return textBlock;
    }

    private static void AddTextBlockWhenNotEmpty(StackPanel stackPanel, TextBlock textBlock)
    {
        InlineCollection? inlineCollection = textBlock.Inlines;
        bool hasText = !string.IsNullOrEmpty(textBlock.Text);
        bool hasInlines = inlineCollection is { Count: > 0 };

        if (hasText || hasInlines)
        {
            stackPanel.Children.Add(textBlock);
        }
    }

    private static int GetOrderedListStart(ListBlock listBlock)
    {
        if (!listBlock.IsOrdered)
        {
            return 1;
        }

        return int.TryParse(listBlock.OrderedStart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int orderedListStart) ? orderedListStart : 1;
    }

    private static bool ContainsImageInline(ContainerInline containerInline)
    {
        foreach (MarkdownInline markdownInline in containerInline)
        {
            switch (markdownInline)
            {
                case LinkInline { IsImage: true }:
                case ContainerInline childContainerInline when ContainsImageInline(childContainerInline):
                    return true;
            }
        }

        return false;
    }

    private static void AddInlineContent(InlineCollection targetInlines, ContainerInline? containerInline)
    {
        if (containerInline is null)
        {
            return;
        }

        foreach (MarkdownInline markdownInline in containerInline)
        {
            AddInline(targetInlines, markdownInline);
        }
    }

    private static void AddInline(InlineCollection targetInlines, MarkdownInline markdownInline)
    {
        switch (markdownInline)
        {
            case LiteralInline literalInline:
                targetInlines.Add(new Run
                {
                    Text = literalInline.Content.ToString()
                });

                return;
            case LineBreakInline:
                targetInlines.Add(new LineBreak());
                return;
            case CodeInline codeInline:
                targetInlines.Add(new Run
                {
                    Text = codeInline.Content,
                    FontFamily = FontFamily.Parse("Consolas")
                });

                return;
            case EmphasisInline emphasisInline:
                AddEmphasisInline(targetInlines, emphasisInline);
                return;
            case LinkInline { IsImage: true } imageLinkInline:
                targetInlines.Add(new Run
                {
                    Text = CreateImageFallbackText(GetImageAlternativeText(imageLinkInline), imageLinkInline.Url?.Trim() ?? string.Empty)
                });

                return;
            case LinkInline linkInline:
                AddLinkInline(targetInlines, linkInline);
                return;
            case ContainerInline childContainerInline:
                AddInlineContent(targetInlines, childContainerInline);
                return;
            default:
                targetInlines.Add(new Run
                {
                    Text = markdownInline.ToString()
                });

                break;
        }
    }

    private static void AddEmphasisInline(InlineCollection targetInlines, EmphasisInline emphasisInline)
    {
        if (emphasisInline.DelimiterCount >= 2)
        {
            Bold boldInline = new();
            AddInlineContent(boldInline.Inlines, emphasisInline);
            targetInlines.Add(boldInline);
            return;
        }

        Italic italicInline = new();
        AddInlineContent(italicInline.Inlines, emphasisInline);
        targetInlines.Add(italicInline);
    }

    private static void AddLinkInline(InlineCollection targetInlines, LinkInline linkInline)
    {
        Underline underlineInline = new();
        AddInlineContent(underlineInline.Inlines, linkInline);
        targetInlines.Add(underlineInline);

        if (!string.IsNullOrWhiteSpace(linkInline.Url))
        {
            targetInlines.Add(new Run
            {
                Text = $" ({linkInline.Url})"
            });
        }
    }

    private static string GetImageAlternativeText(LinkInline imageLinkInline)
    {
        string alternativeText = GetInlineText(imageLinkInline).Trim();

        if (!string.IsNullOrWhiteSpace(alternativeText))
        {
            return alternativeText;
        }

        if (!string.IsNullOrWhiteSpace(imageLinkInline.Title))
        {
            return imageLinkInline.Title;
        }

        return !string.IsNullOrWhiteSpace(imageLinkInline.Url) ? imageLinkInline.Url : "image";
    }

    private static string CreateImageFallbackText(string alternativeText, string imageSourceText) => string.IsNullOrWhiteSpace(imageSourceText) ? $"[Image: {alternativeText}]" : $"[Image: {alternativeText}] {imageSourceText}";

    private static string GetInlineText(ContainerInline containerInline)
    {
        StringBuilder inlineTextBuilder = new();

        foreach (MarkdownInline markdownInline in containerInline)
        {
            AppendInlineText(inlineTextBuilder, markdownInline);
        }

        return inlineTextBuilder.ToString();
    }

    private static void AppendInlineText(StringBuilder inlineTextBuilder, MarkdownInline markdownInline)
    {
        switch (markdownInline)
        {
            case LiteralInline literalInline:
                inlineTextBuilder.Append(literalInline.Content.ToString());
                return;
            case CodeInline codeInline:
                inlineTextBuilder.Append(codeInline.Content);
                return;
            case LineBreakInline:
                inlineTextBuilder.AppendLine();
                return;
            case ContainerInline childContainerInline:
            {
                foreach (MarkdownInline childMarkdownInline in childContainerInline)
                {
                    AppendInlineText(inlineTextBuilder, childMarkdownInline);
                }

                break;
            }
        }
    }

    private sealed class MarkdownPreviewItem
    {
        public Block? MarkdownBlock { get; init; }

        public int NestingLevel { get; init; }
    }

    private sealed class MarkdownPreviewItemTemplate(MarkdownPreview markdownPreview) : IDataTemplate
    {
        public Control Build(object? data)
        {
            if (data is not MarkdownPreviewItem markdownPreviewItem || markdownPreviewItem.MarkdownBlock is null)
            {
                return CreateTextBlock(string.Empty, 14, FontWeight.Normal);
            }

            Control blockControl = markdownPreview.CreateBlockControl(markdownPreviewItem.MarkdownBlock, markdownPreviewItem.NestingLevel);

            return blockControl;
        }

        public bool Match(object? data) => data is MarkdownPreviewItem;
    }
}
