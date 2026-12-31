using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System.Text;

namespace TXT2IMG;

public sealed class MainWindow : Window
{
    private readonly IImageGenerator _imageGenerator = new SdCppGenerator();
    private bool _modelDownloadActive;
    private bool _busy;

    // img2img strength for "New Variation": keeps the pose and scene, changes the details.
    private const float VaryStrength = 0.62f;

    private readonly ResultItem[] Results = [new(), new(), new(), new(), new()];

    // Alphabetized style list (ComboBox ItemsSource).
    private static readonly string[] StyleNames =
    [
        "None",
        "3D Render",
        "Anime",
        "Art Nouveau",
        "Baroque",
        "Batik",
        "Bauhaus Poster",
        "Bioluminescent Botanical Surrealism",
        "Blueprint",
        "Cartoon",
        "Cave Painting",
        "Chalk Pastel",
        "Claymation",
        "Colored Pencil",
        "Coloring Book",
        "Comic Book",
        "Crayon Drawing",
        "Cross-Stitch",
        "Crystal Glass",
        "Cyberpunk",
        "Dark Fantasy",
        "Embroidery",
        "Etching",
        "Fantasy Art",
        "Fauvism",
        "Felt Craft",
        "Film Noir",
        "Gouache Painting",
        "Graphic Oil",
        "Greek Vase Painting",
        "Greyscale",
        "Horror",
        "Icon",
        "Impressionist",
        "Ink Wash",
        "Line Art",
        "Linocut",
        "Lithophane",
        "Low Poly",
        "Marker Illustration",
        "Mosaic",
        "Oil Painting",
        "Origami",
        "Paper Cut Collage",
        "Paper Quilling",
        "Paper Sculpture",
        "Papercut Shadow Box",
        "Pencil Sketch",
        "Photorealistic",
        "Pixel Art",
        "Pointillism",
        "Pop Art",
        "Porcelain",
        "Psychedelic Poster",
        "Retro Futurism",
        "Rotting",
        "Sci-Fi Tech",
        "Scratchboard",
        "Silhouette",
        "Soft Oil",
        "Stacked Papercut",
        "Stained Glass",
        "Steampunk",
        "Storybook Illustration",
        "Surrealism",
        "Tilt-Shift Miniature",
        "Topographic Map",
        "Tribal",
        "Ukiyo-e Woodblock",
        "Underwater",
        "VHS Analog",
        "Vintage Photo",
        "Voxel Art",
        "Watercolor",
        "Wax Sculpture",
        "X-Ray",
        "Zentangle",
    ];

    // Finishing steps that prompts alone cannot enforce (see README, Design notes): the look is applied to the
    // pixels. Greyscale, Film Noir, Zentangle, Pencil Sketch and Scratchboard are true grayscale; Blueprint
    // keeps everything blue and white (the model draws animals in full color otherwise).
    private static async Task<byte[]> ApplyFinishingStepAsync(string style, byte[] bytes)
    {
        switch (style)
        {
            case "Greyscale" or "Film Noir" or "Zentangle" or "Pencil Sketch" or "Scratchboard":
                return await PngGrayscale.ConvertAsync(bytes);
            case "Pixel Art":
                return await PngPixelate.ConvertAsync(bytes);
            case "Comic Book":
                return await PngHalftone.ConvertAsync(bytes);
            case "Line Art":
                return await PngLineArt.ConvertAsync(bytes);
            case "Blueprint":
                return await PngBlueprint.ConvertAsync(bytes);
            default:
                return bytes;
        }
    }

    // ── Colours and brushes ─────────────────────────────────────────────────────────────────────
    private static SolidColorBrush Hex(string color) => new(Color.Parse(color));

    private static LinearGradientBrush Gradient(RelativePoint start, RelativePoint end, params (string, double)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var (color, at) in stops) brush.GradientStops.Add(new GradientStop(Color.Parse(color), at));
        return brush;
    }

    private static readonly RelativePoint TopLeft = RelativePoint.TopLeft, BottomRight = RelativePoint.BottomRight,
        TopRight = new(1, 0, RelativeUnit.Relative), BottomLeft = new(0, 1, RelativeUnit.Relative);

    private static IBrush Accent => Gradient(TopLeft, BottomRight, ("#FF8C6CFF", 0), ("#FF35D6C4", 1));
    private static readonly IBrush CardBackground = Hex("#FF201F27"), CardBorder = Hex("#FF37364A"),
        Subtle = Hex("#FFAFAEC0"), SlotBackground = Hex("#FF17161D"), StyleAccent = Hex("#FF8C6CFF");

    // ── Controls ────────────────────────────────────────────────────────────────────────────────
    private readonly TextBox PromptTextBox = new()
    {
        Watermark = "Describe what you want — Enter generates, Shift+Enter new line", AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap, FontSize = 15, Height = 60, Padding = new Thickness(12, 8, 16, 8),
        Background = Hex("#FF2A2939"), BorderBrush = CardBorder, CornerRadius = new CornerRadius(10),
        VerticalContentAlignment = VerticalAlignment.Top,
    };
    private readonly Button GenerateButton = Push("Generate", 180, 40);
    private readonly TextBlock NewVariationHintText = Note("New Variation: a new take on the selected image.");
    private readonly TextBlock FirstRunDownloadText = Note("First run downloads the model (this can take some time).");
    private readonly ComboBox ModelComboBox = Picker(200), StyleComboBox = Picker(150), AspectComboBox = Picker(180),
        ResolutionComboBox = Picker(130), UpscaleComboBox = Picker(150);
    private readonly TextBlock PreviewPlaceholderText = new()
    {
        Text = "Your image will appear here", Foreground = Hex("#FF55536A"), FontSize = 15, TextWrapping = TextWrapping.Wrap,
        TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10),
    };
    private readonly Image PreviewImage = new() { Stretch = Stretch.Uniform };
    private readonly Border PreviewHoverBorder = new()
    {
        BorderThickness = new Thickness(3), BorderBrush = Brushes.Transparent, CornerRadius = new CornerRadius(14),
    };
    private readonly Border CopiedToast = new()
    {
        Background = Accent, CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 8), Opacity = 0,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, 16, 0, 0), IsHitTestVisible = false,
        Child = new TextBlock { Text = "Copied!", Foreground = Brushes.White, FontWeight = FontWeight.SemiBold },
        Transitions = [new Avalonia.Animation.DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(200) }],
    };
    private readonly AspectBox PreviewBox = new();
    private readonly Button CopyButton = Push("Copy to Clipboard", 160, 40), SaveButton = Push("Save as PNG", 130, 40),
        VaryButton = Push("New Variation", 130, 40);
    private readonly Slot[] Slots = [new(), new(), new(), new(), new()];
    private readonly Border StyleDescriptionBorder = new()
    {
        Background = Hex("#FF121116"), BorderBrush = StyleAccent, BorderThickness = new Thickness(2),
        CornerRadius = new CornerRadius(12), HorizontalAlignment = HorizontalAlignment.Right,
    };
    private readonly TextBlock StyleDescriptionText = new()
    {
        Foreground = Hex("#FF9A99AC"), FontSize = 11, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6),
    };
    private readonly Border ResultsCard = Card(new Thickness(12, 10), 16);

    private static Button Push(string text, double width, double height) => new()
    {
        Content = text, Width = width, Height = height, CornerRadius = new CornerRadius(10),
        HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
    };

    // The theme repaints a button under the mouse with its own grey; this keeps our colour there too.
    private static void Paint(Button button, IBrush brush)
    {
        button.Background = brush;
        button.Resources["ButtonBackgroundPointerOver"] = brush;
        button.Resources["ButtonBackgroundPressed"] = brush;
        button.Resources["ButtonForegroundPointerOver"] = Brushes.White;
        button.Resources["ButtonForegroundPressed"] = Brushes.White;
    }

    private static ComboBox Picker(double width) => new() { Width = width, Height = 40, MaxDropDownHeight = 420 };

    private static TextBlock Note(string text) => new()
    {
        Text = text, Foreground = Subtle, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false,
    };

    private static Border Card(Thickness padding, double radius) => new()
    {
        Background = CardBackground, BorderBrush = CardBorder, BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(radius), Padding = padding,
    };

    private static T At<T>(T control, int row, int column) where T : Control
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        return control;
    }

    public MainWindow()
    {
        Title = "TXT2IMG";
        MinWidth = 1080;
        MinHeight = 640;
        Width = 1200;
        Height = 1000;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Gradient(TopLeft, BottomLeft, ("#FF15141A", 0), ("#FF1E1D26", 1));
        using (var icon = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.ico")!)
            Icon = new WindowIcon(icon);

        BuildLayout();

        StyleComboBox.ItemsSource = StyleNames;
        StyleComboBox.SelectedItem = "None";
        AspectComboBox.ItemsSource = new[] { "Square", "Landscape (16:9)", "Portrait (9:16)", "Landscape (4:3)", "Portrait (3:4)" };
        AspectComboBox.SelectedIndex = 1;
        UpscaleComboBox.ItemsSource = new[]
        {
            new ComboBoxItem { Content = "Upscale: Off", Tag = 0 }, new ComboBoxItem { Content = "1080p", Tag = 1920 },
            new ComboBoxItem { Content = "2K", Tag = 2560 }, new ComboBoxItem { Content = "4K", Tag = 3840 },
            new ComboBoxItem { Content = "8K", Tag = 7680 },
        };
        UpscaleComboBox.SelectedIndex = 0;

        var gpu = GpuCapabilitiesProbe.Detect();
        EngineStore.UseSmallModel = gpu.DedicatedVideoMemoryBytes > 0
            && gpu.DedicatedVideoMemoryGigabytes < Engines.SmallModelBelowGigabytes;
        InitializeEngineOptions();
        RefreshStyleList();
        RefreshResolutionOptions();
        UpdateStyleDescription();
        RefreshHeaderSecondLine();
        VaryButton.IsEnabled = false;

        ModelComboBox.SelectionChanged += (_, _) =>
        {
            RefreshResolutionOptions();
            RefreshStyleList();
            RefreshHeaderSecondLine();
        };
        StyleComboBox.SelectionChanged += (_, _) => UpdateStyleDescription();
        AspectComboBox.SelectionChanged += (_, _) =>
        {
            RefreshResolutionOptions();
            ApplyAspect();
        };
        PromptTextBox.AddHandler(KeyDownEvent, PromptKeyDown, RoutingStrategies.Tunnel);
        GenerateButton.Click += (_, _) => _ = GenerateAsync();
        VaryButton.Click += (_, _) => _ = VaryAsync();
        CopyButton.Click += (_, _) => _ = CopyCurrentImageAsync();
        SaveButton.Click += (_, _) => _ = SaveCurrentImageAsync();
        for (var i = 0; i < Slots.Length; i++)
        {
            var index = i;
            Slots[i].PointerPressed += (_, _) => { if (Results[index].Bytes is not null) ShowPreview(index); };
            Slots[i].Show(Results[i], false);
        }
        ResultsCard.SizeChanged += (_, _) => UpdateResultSlots();
        Opened += (_, _) => FitToScreen();
        Closed += (_, _) => SdServerHost.Shutdown();
        ApplyAspect();
    }

    // The same size on the desktop as version 1 (1160 by 1090 pixels), and never larger than the screen.
    private void FitToScreen()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var scale = screen.Scaling;
        Width = Math.Min(1200, screen.WorkingArea.Width / scale - 40);
        Height = Math.Min(Math.Max(1090 / scale, 920), screen.WorkingArea.Height / scale - 60);
        Position = new PixelPoint(screen.WorkingArea.X + (int)(screen.WorkingArea.Width - Width * scale) / 2,
                                  screen.WorkingArea.Y + (int)(screen.WorkingArea.Height - Height * scale) / 4);
    }

    private void BuildLayout()
    {
        // ── Prompt and settings ──
        Paint(GenerateButton, Accent);
        GenerateButton.Foreground = Brushes.White;
        GenerateButton.FontWeight = FontWeight.SemiBold;
        GenerateButton.Margin = new Thickness(10, 0, 0, 0);
        ToolTip.SetTip(ModelComboBox, "Image model. Each one downloads the first time you use it; all of them run on this PC.");
        ToolTip.SetTip(StyleComboBox, "Art style preset applied to your prompt");
        StyleComboBox.BorderBrush = StyleAccent;
        StyleComboBox.BorderThickness = new Thickness(2);
        ToolTip.SetTip(AspectComboBox, "Shape of the generated image");
        ToolTip.SetTip(ResolutionComboBox, "Size the model draws, as the long edge in pixels. Up to 2048 (2K) stays clean; use Upscale for 4K.");
        ToolTip.SetTip(UpscaleComboBox, "AI upscale (Real-ESRGAN) after each image: sharper edges and texture up to the chosen long edge. Best from a 2048 render; 8K is the top size. Downloads a 64 MB model the first time.");

        var pickers = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,44"),
            Margin = new Thickness(0, 10, 0, 0),
        };
        var labels = new[] { "Model", "Graphics style", "Aspect ratio", "Resolution", "" };
        var boxes = new[] { ModelComboBox, StyleComboBox, AspectComboBox, ResolutionComboBox, UpscaleComboBox };
        for (var i = 0; i < boxes.Length; i++)
        {
            pickers.Children.Add(At(new TextBlock
            {
                Text = labels[i], Foreground = Subtle, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 6),
            }, 0, i + 1));
            boxes[i].Margin = new Thickness(10, 0, 0, 0);
            pickers.Children.Add(At(boxes[i], 1, i + 1));
        }
        pickers.Children.Add(At(new StackPanel
        {
            Spacing = 4, VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "Everything runs locally (on this PC).", Foreground = Subtle, FontSize = 12, TextWrapping = TextWrapping.Wrap },
                NewVariationHintText, FirstRunDownloadText,
            },
        }, 1, 0));

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(At(PromptTextBox, 0, 0));
        top.Children.Add(At(GenerateButton, 0, 1));
        var header = Card(new Thickness(14), 16);
        header.Child = new StackPanel { Children = { top, pickers } };

        // ── Preview ──
        ToolTip.SetTip(PreviewImage, "Click to copy to clipboard");
        var picture = new Grid { Children = { PreviewPlaceholderText, PreviewImage, PreviewHoverBorder, CopiedToast } };
        var previewBorder = new Border
        {
            Background = Hex("#FF121116"), CornerRadius = new CornerRadius(14), ClipToBounds = true, Child = picture,
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        previewBorder.PointerPressed += (_, _) => { if (CurrentImageBytes is not null) _ = CopyCurrentImageAsync(); };
        previewBorder.PointerEntered += (_, _) => { if (CurrentImageBytes is not null) PreviewHoverBorder.BorderBrush = Accent; };
        previewBorder.PointerExited += (_, _) => PreviewHoverBorder.BorderBrush = Brushes.Transparent;
        PreviewBox.Child = previewBorder;

        Paint(CopyButton, Accent);
        CopyButton.Foreground = Brushes.White;
        CopyButton.FontWeight = FontWeight.SemiBold;
        ToolTip.SetTip(VaryButton, "Img2img variation from the selected result (stored prompt and layout, new details)");
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0), Children = { CopyButton, SaveButton, VaryButton },
        };
        var previewGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        previewGrid.Children.Add(At(new TextBlock
        {
            Text = "Preview", FontSize = 18, Foreground = Brushes.White, FontWeight = FontWeight.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8),
        }, 0, 0));
        previewGrid.Children.Add(At(PreviewBox, 1, 0));
        previewGrid.Children.Add(At(buttons, 2, 0));
        var preview = Card(new Thickness(12), 20);
        preview.Child = previewGrid;
        preview.Margin = new Thickness(0, 12, 0, 0);

        // ── Results ──
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var slot in Slots) row.Children.Add(slot);
        StyleDescriptionBorder.Child = StyleDescriptionText;
        var results = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,16,*"), RowDefinitions = new RowDefinitions("Auto,Auto") };
        results.Children.Add(At(new TextBlock { Text = "Results", FontSize = 13, Foreground = Subtle }, 0, 0));
        var credit = At(new TextBlock
        {
            Text = "Jeff Molofee (NeHe) 2026", FontSize = 11, Foreground = Subtle, HorizontalAlignment = HorizontalAlignment.Right,
        }, 0, 0);
        Grid.SetColumnSpan(credit, 3);
        results.Children.Add(credit);
        row.Margin = StyleDescriptionBorder.Margin = new Thickness(0, 8, 0, 0);
        results.Children.Add(At(row, 1, 0));
        results.Children.Add(At(StyleDescriptionBorder, 1, 2));
        ResultsCard.Child = results;
        ResultsCard.Margin = new Thickness(0, 12, 0, 0);

        var root = new DockPanel { Margin = new Thickness(24) };
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(ResultsCard, Dock.Bottom);
        root.Children.Add(header);
        root.Children.Add(ResultsCard);
        root.Children.Add(preview);
        Content = root;
    }

    // ── Choices ─────────────────────────────────────────────────────────────────────────────────
    // Styles an engine cannot draw well are hidden while it is selected; the pick is kept when still offered, else back to None.
    private void RefreshStyleList()
    {
        var engineId = SelectedEngine.Id;
        var previous = SelectedStyle;
        var offered = StyleNames.Where(s => EngineStyles.IsOfferedOn(engineId, s)).ToArray();
        StyleComboBox.ItemsSource = offered;
        StyleComboBox.SelectedItem = offered.Contains(previous) ? previous : "None";
    }

    private string SelectedStyle => StyleComboBox.SelectedItem?.ToString() ?? "None";

    private string GetSelectedAspectLabel() => AspectComboBox.SelectedItem?.ToString() ?? "Square";

    private EngineDefinition SelectedEngine =>
        ModelComboBox.SelectedItem is ComboBoxItem { Tag: string id } ? Engines.ById(id) : Engines.Klein;

    // Long edge, in pixels, of the picture the model draws. Each engine has its own clean limit
    // (EngineDefinition.MaxNativePixels); larger pictures come from the Upscale picker.
    private int SelectedLongEdge => ResolutionComboBox.SelectedItem is ComboBoxItem { Tag: int edge } ? edge : 1024;

    private int UpscaleTargetLongEdge => UpscaleComboBox.SelectedItem is ComboBoxItem { Tag: int edge } ? edge : 0;

    private void InitializeEngineOptions()
    {
        var items = Engines.All.Select(engine =>
        {
            var item = new ComboBoxItem { Content = engine.DisplayName, Tag = engine.Id };
            ToolTip.SetTip(item, engine.Blurb);
            return item;
        }).ToList();
        ModelComboBox.ItemsSource = items;
        ModelComboBox.SelectedIndex = 0;
    }

    // Real display sizes, long edge in pixels (a 4K monitor is 3840 wide, not 4096).
    private static readonly (string Label, int Edge)[] ResolutionSteps =
    {
        ("240p", 426), ("480p", 854), ("720p", 1280), ("1080p", 1920), ("2K", 2560), ("4K", 3840),
    };

    // A size is offered only when the picture it makes (for the chosen aspect ratio) stays inside the engine's
    // pixel budget, so 2K appears for 16:9 but not for a square, and 4K only comes from Upscale.
    private void RefreshResolutionOptions()
    {
        var previous = SelectedLongEdge;
        var aspect = GetSelectedAspectLabel();
        var budget = EngineStore.MaxNativePixelsFor(SelectedEngine);
        var items = ResolutionSteps.Where(r =>
        {
            var (w, h) = ComputeDimensions(r.Edge, aspect);
            return (long)w * h <= budget;
        }).Select(r => new ComboBoxItem { Content = r.Label, Tag = r.Edge }).ToList();
        ResolutionComboBox.ItemsSource = items;

        var keep = items.FindIndex(i => (int)i.Tag! == previous);
        if (keep < 0)
            keep = items.FindIndex(i => (int)i.Tag! == 1920);
        if (keep < 0)
            keep = items.Count - 1;     // the model cannot draw that big: its largest size, not its smallest
        ResolutionComboBox.SelectedIndex = keep;
    }

    // The long edge is fixed by the Resolution picker and the short edge follows the aspect ratio, so no
    // size ever exceeds the picked long edge (and never the 2048 px / ~4 MP the models draw cleanly).
    private static (int Width, int Height) ComputeDimensions(int sampleSize, string aspect)
    {
        var (aspectWidth, aspectHeight) = GetAspectRatio(aspect);

        double width, height;
        if (aspectWidth >= aspectHeight)
        {
            width = sampleSize;
            height = sampleSize * aspectHeight / aspectWidth;
        }
        else
        {
            height = sampleSize;
            width = sampleSize * aspectWidth / aspectHeight;
        }

        return (RoundToMultipleOf64(width), RoundToMultipleOf64(height));
    }

    // Multiples of 64 on both axes (a 16:9 short edge of 432 becomes 448).
    private static int RoundToMultipleOf64(double value) => Math.Max(64, (int)Math.Round(value / 64.0) * 64);

    private static (double Width, double Height) GetAspectRatio(string aspect) => aspect switch
    {
        "Landscape (16:9)" => (16.0, 9.0),
        "Portrait (9:16)" => (9.0, 16.0),
        "Landscape (4:3)" => (4.0, 3.0),
        "Portrait (3:4)" => (3.0, 4.0),
        _ => (1.0, 1.0),
    };

    // ── Status line and progress ────────────────────────────────────────────────────────────────
    private void RefreshHeaderSecondLine()
    {
        if (_modelDownloadActive)
            return;

        if (EngineStore.IsReady(SelectedEngine))
        {
            FirstRunDownloadText.IsVisible = false;
            NewVariationHintText.IsVisible = true;
            return;
        }

        // Bold yellow — notice that the first Generate will download the model.
        FirstRunDownloadText.FontWeight = FontWeight.Bold;
        FirstRunDownloadText.Foreground = Hex("#FFFFE040");
        long missing = EngineStore.BytesMissing(SelectedEngine);
        string size = missing >= 100_000_000 ? $"{missing / 1_000_000_000.0:0.0} GB" : $"{Math.Max(1, missing / 1_000_000)} MB";
        FirstRunDownloadText.Text = $"{SelectedEngine.DisplayName} downloads on first use (~{size}).";
        FirstRunDownloadText.IsVisible = true;
        NewVariationHintText.IsVisible = false;
    }

    private void BeginHeaderModelDownloadIfNeeded()
    {
        if (EngineStore.IsReady(SelectedEngine))
            return;

        _modelDownloadActive = true;
        NewVariationHintText.IsVisible = false;
        FirstRunDownloadText.FontWeight = FontWeight.SemiBold;
        FirstRunDownloadText.Foreground = Hex("#FF78DC8C");
        FirstRunDownloadText.Text = $"Currently downloading {SelectedEngine.DisplayName}.";
        FirstRunDownloadText.IsVisible = true;
    }

    private void EndHeaderModelDownload()
    {
        _modelDownloadActive = false;
        RefreshHeaderSecondLine();
    }

    private IProgress<double> CreateProgressFillCallback() =>
        new Progress<double>(fraction => { if (_busy) SetGenerateButtonFill(fraction); });

    // Button status goes Downloading → Loading → Generating. As soon as download is done,
    // flip the second line to the muted "New Variation" hint (don't wait for the batch to finish).
    private IProgress<string> CreateStatusCallback() =>
        new Progress<string>(status =>
        {
            if (!_busy) return;     // messages are delivered late: the work may already be over
            GenerateButton.Content = status;
            if (_modelDownloadActive && !status.StartsWith("Downloading", StringComparison.OrdinalIgnoreCase))
                EndHeaderModelDownload();
        });

    // While working, the button's own background is the progress bar. The theme paints a disabled button its own
    // grey, so the button stays enabled and clicks are ignored while busy.
    private void SetGenerateButtonFill(double fraction)
    {
        fraction = Math.Clamp(fraction, 0.0, 1.0);
        Paint(GenerateButton, Gradient(TopLeft, TopRight,
            ("#FF8C6CFF", 0), ("#FF35D6C4", Math.Max(0.001, fraction)),
            ("#FF2A2939", Math.Min(1.0, fraction + 0.001)), ("#FF2A2939", 1)));
    }

    private void SetBusy(bool busy, string label)
    {
        _busy = busy;
        GenerateButton.Content = label;
        PromptTextBox.IsEnabled = !busy;
        // Changing style/aspect mid-batch would apply to nothing, so everything is locked until it finishes.
        foreach (var control in new Control[] { ModelComboBox, StyleComboBox, AspectComboBox, ResolutionComboBox, UpscaleComboBox, CopyButton, SaveButton })
            control.IsEnabled = !busy;
        VaryButton.IsEnabled = !busy && CurrentImageBytes is not null;
        if (!busy)
            Paint(GenerateButton, Accent);
    }

    private void PromptKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift)) return;
        e.Handled = true;
        _ = GenerateAsync();
    }

    // ── Generating ──────────────────────────────────────────────────────────────────────────────
    private async Task GenerateAsync()
    {
        if (_busy) return;
        var prompt = (PromptTextBox.Text ?? "").Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            await ShowMessageAsync("Please enter a prompt.");
            return;
        }

        SetBusy(true, "Starting...");
        try
        {
            var style = SelectedStyle;
            var plan = BuildGenerationPlan(prompt, style);
            var generationAspect = GetSelectedAspectLabel();

            BeginHeaderModelDownloadIfNeeded();
            var statusCallback = CreateStatusCallback();
            var progressFillCallback = CreateProgressFillCallback();

            // Every generate produces a brand new set of results; each image is dropped into its slot as soon as
            // it's ready, so the row fills in live.
            for (var i = 0; i < Results.Length; i++)
            {
                Results[i] = new ResultItem();
                Slots[i].Show(Results[i], false);
            }
            SetPreview(null, null);
            CurrentImageBytes = null;
            CurrentStyle = null;
            _currentPreviewIndex = -1;

            var firstImageShown = false;
            var pendingUpscale = new List<int>();

            // Runs once per image, awaited by the generator before it draws the next one. Upscaling happens
            // afterwards, one image at a time, so the GPU only ever has one job.
            async Task OnImageAsync(int index, byte[] bytes)
            {
                if (index >= Results.Length) return;
                try
                {
                    var item = Results[index];
                    if (await PngSanity.IsMostlyBlankAsync(bytes))
                    {
                        item.GenerationFailed = true;
                        Slots[index].Show(item, false);
                        return;
                    }

                    bytes = await ApplyFinishingStepAsync(style, bytes);

                    item.NativeGenerationBytes = bytes;
                    item.Bytes = bytes;
                    item.RawPrompt = prompt;
                    item.Style = style;
                    item.GenerationAspectLabel = generationAspect;
                    item.Thumbnail = LoadBitmap(bytes, 320);
                    Slots[index].Show(item, ShouldLetterbox(item));

                    if (!firstImageShown)
                    {
                        firstImageShown = true;
                        ShowPreview(index);
                    }
                    pendingUpscale.Add(index);
                }
                catch (Exception ex)
                {
                    await ShowMessageAsync($"Failed to load a generated image:\n\n{ex.GetType().Name}: {ex.Message}");
                }
            }

            // Off the interface thread: preparing files and starting the engine must not freeze the window.
            var request = new GenerationRequest(plan.Engine, plan.FullPrompt, plan.Width, plan.Height, SdCppGenerator.BatchSize,
                Negative: plan.Negative, Guidance: plan.Guidance);
            await Task.Run(() => _imageGenerator.GenerateAsync(request, statusCallback,
                (index, bytes) => Dispatcher.UIThread.InvokeAsync(() => OnImageAsync(index, bytes)), progressFillCallback));

            var upscaleTarget = UpscaleTargetLongEdge;
            if (upscaleTarget > 0)
            {
                for (var k = 0; k < pendingUpscale.Count; k++)
                {
                    var slot = pendingUpscale[k];
                    var number = k + 1;
                    var item = Results[slot];
                    if (item.NativeGenerationBytes is not { } source)
                        continue;

                    // One bar for the whole upscale phase (0 to 100% across all images), like the generate phase.
                    var count = pendingUpscale.Count;
                    var at = k;
                    void ReportOverall(double within)
                    {
                        var overall = (at + within) / count;
                        progressFillCallback.Report(overall);
                        statusCallback.Report($"Upscale {number}/{count} \u00B7 {(int)(overall * 100)}%");
                    }
                    ReportOverall(0);
                    // The tile pass is most of the work; the last few percent are the resize and texture steps.
                    var tiles = new Progress<double>(f => ReportOverall(f * 0.92));
                    try
                    {
                        var upscaled = await Task.Run(() => ImageUpscale.UpscaleAsync(
                            source, upscaleTarget, statusCallback, pixelArt: style == "Pixel Art", progress: tiles));
                        ReportOverall(1.0);
                        if (!ReferenceEquals(upscaled, source))
                        {
                            item.Bytes = upscaled;
                            item.Thumbnail = LoadBitmap(upscaled, 320);
                            Slots[slot].Show(item, ShouldLetterbox(item));
                            if (_currentPreviewIndex == slot)
                                ShowPreview(slot);
                        }
                    }
                    catch (Exception ex)
                    {
                        await ShowMessageAsync($"Upscaling image {number} failed:\n\n{ex.GetType().Name}: {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            await ShowMessageAsync($"Generation failed:\n\n{ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            SetBusy(false, "Generate");
            EndHeaderModelDownload();
        }
    }

    private async Task VaryAsync()
    {
        if (_busy) return;
        if (CurrentImageBytes is null || _currentPreviewIndex < 0)
        {
            await ShowMessageAsync("Select a result first, then New Variation.");
            return;
        }

        var varyIndex = _currentPreviewIndex;
        var item = Results[varyIndex];
        var prompt = item.RawPrompt;
        var style = item.Style ?? "None";
        if (string.IsNullOrWhiteSpace(prompt))
        {
            await ShowMessageAsync("This slot has no stored prompt — generate or pick another result.");
            return;
        }

        var sourceBytes = item.NativeGenerationBytes ?? CurrentImageBytes;
        SetBusy(true, "New Variation...");
        try
        {
            var aspectChoice = item.GenerationAspectLabel ?? GetSelectedAspectLabel();
            var plan = BuildGenerationPlan(prompt, style, aspectChoice);

            BeginHeaderModelDownloadIfNeeded();
            var statusCallback = CreateStatusCallback();
            var progressFillCallback = CreateProgressFillCallback();

            var (srcWidth, srcHeight) = await PngSanity.GetPixelSizeAsync(sourceBytes);
            var request = new GenerationRequest(plan.Engine, plan.FullPrompt, srcWidth, srcHeight, 1, sourceBytes,
                VaryStrength, plan.Negative, plan.Guidance);
            var images = await Task.Run(() => _imageGenerator.GenerateAsync(request, statusCallback, onImage: null, progressFillCallback));

            if (images.Count == 0 || images[0] is not { } varied)
            {
                await ShowMessageAsync("New Variation did not return an image.");
                return;
            }
            if (await PngSanity.IsMostlyBlankAsync(varied))
            {
                await ShowMessageAsync("New Variation returned a blank image — try again or lower resolution.");
                return;
            }

            varied = await ApplyFinishingStepAsync(style, varied);

            item.NativeGenerationBytes = varied;
            var upscaleTarget = UpscaleTargetLongEdge;
            if (upscaleTarget > 0)
            {
                var native = varied;
                varied = await Task.Run(() => ImageUpscale.UpscaleAsync(native, upscaleTarget, statusCallback, pixelArt: style == "Pixel Art"));
            }

            item.Bytes = varied;
            item.GenerationFailed = false;
            item.Thumbnail = LoadBitmap(varied, 320);
            Slots[varyIndex].Show(item, ShouldLetterbox(item));
            ShowPreview(varyIndex);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync($"New Variation failed:\n\n{ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            SetBusy(false, "Generate");
            EndHeaderModelDownload();
        }
    }

    private sealed record GenerationPlan(EngineDefinition Engine, string FullPrompt, int Width, int Height, string Negative, float Guidance);

    private GenerationPlan BuildGenerationPlan(string userPrompt, string style, string? aspectChoiceOverride = null)
    {
        var aspectChoice = aspectChoiceOverride ?? GetSelectedAspectLabel();
        var engine = SelectedEngine;
        var edge = SelectedLongEdge;
        var (width, height) = ComputeDimensions(edge, aspectChoice);
        // A New Variation can carry another aspect ratio than the picker shows: keep it inside the pixel budget.
        while ((long)width * height > EngineStore.MaxNativePixelsFor(engine) && edge > 256)
            (width, height) = ComputeDimensions(edge -= 64, aspectChoice);
        return new GenerationPlan(engine, EngineStyles.Build(engine.Id, userPrompt, style), width, height, EngineStyles.BuildNegative(engine.Id, style), EngineStyles.GuidanceFor(engine.Id, style, engine.Guidance));
    }

    // ── Showing, copying, saving ────────────────────────────────────────────────────────────────
    private static Bitmap LoadBitmap(byte[] png, int width)
    {
        using var stream = new MemoryStream(png);
        // Screens never need an 8K decode: cap what is held for display. The stored bytes (save / copy) stay full size.
        return Pixels.Size(png).Width > width ? Bitmap.DecodeToWidth(stream, width) : new Bitmap(stream);
    }

    // Letterbox only when the picture was made at a different aspect than the view dropdown.
    private bool ShouldLetterbox(ResultItem item) =>
        item.GenerationAspectLabel is { } generated && generated != GetSelectedAspectLabel();

    private void SetPreview(Bitmap? picture, ResultItem? item)
    {
        PreviewImage.Source = picture;
        PreviewImage.Stretch = item is null || ShouldLetterbox(item) ? Stretch.Uniform : Stretch.UniformToFill;
        PreviewPlaceholderText.IsVisible = picture is null;
    }

    private void ShowPreview(int index)
    {
        var item = Results[index];
        CurrentImageBytes = item.Bytes;
        CurrentRawPrompt = item.RawPrompt;
        CurrentStyle = item.Style;
        _currentPreviewIndex = index;
        VaryButton.IsEnabled = !_busy && item.Bytes is not null;
        if (!string.IsNullOrEmpty(item.RawPrompt))
        {
            PromptTextBox.Text = item.RawPrompt;
            PromptTextBox.CaretIndex = item.RawPrompt.Length;
        }
        SetPreview(item.Bytes is null ? null : LoadBitmap(item.Bytes, 2400), item);
        for (var i = 0; i < Slots.Length; i++)
            Slots[i].SetActive(i == index, Results[i]);
    }

    private void ApplyAspect()
    {
        var (w, h) = GetAspectRatio(GetSelectedAspectLabel());
        PreviewBox.Ratio = w / h;
        if (_currentPreviewIndex >= 0)
            PreviewImage.Stretch = ShouldLetterbox(Results[_currentPreviewIndex]) ? Stretch.Uniform : Stretch.UniformToFill;
        for (var i = 0; i < Slots.Length; i++)
            Slots[i].Show(Results[i], ShouldLetterbox(Results[i]));
        UpdateResultSlots();
    }

    // Compact results strip: preferred thumbnail height, then shrink if width can't fit 5 slots + style description.
    private void UpdateResultSlots()
    {
        var (aspectWidth, aspectHeight) = GetAspectRatio(GetSelectedAspectLabel());
        const double preferredSlotHeight = 96, spacing = 10;
        var available = ResultsCard.Bounds.Width - ResultsCard.Padding.Left - ResultsCard.Padding.Right - 16 - 6 - spacing * 4;
        var height = available > 0
            ? Math.Min(preferredSlotHeight, available / (Results.Length * aspectWidth / aspectHeight + 16.0 / 9.0))
            : preferredSlotHeight;
        if (height <= 0) return;

        foreach (var slot in Slots)
        {
            slot.Width = height * aspectWidth / aspectHeight;
            slot.Height = height;
        }
        StyleDescriptionBorder.Height = height;
        StyleDescriptionBorder.Width = height * 16.0 / 9.0;
        StyleDescriptionText.FontSize = Math.Clamp(height * 0.11, 10, 16);
    }

    private async Task CopyCurrentImageAsync()
    {
        if (CurrentImageBytes is null)
        {
            await ShowMessageAsync("No image to copy.");
            return;
        }
        try
        {
            await PictureClipboard.CopyAsync(CurrentImageBytes);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync(ex.Message);
            return;
        }
        CopiedToast.Opacity = 1;
        await Task.Delay(1300);
        CopiedToast.Opacity = 0;
    }

    private async Task SaveCurrentImageAsync()
    {
        if (CurrentImageBytes is null)
        {
            await ShowMessageAsync("No image to save.");
            return;
        }

        var fileName = SlugifyFileName(CurrentRawPrompt);
        if (_currentPreviewIndex >= 0)
            fileName += $"-{_currentPreviewIndex + 1}";
        if (!string.IsNullOrWhiteSpace(CurrentStyle))
            fileName += $"-{SlugifyFileName(CurrentStyle)}";

        var bytes = EmbedSaveMetadata(CurrentImageBytes);
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = fileName + ".png",
            DefaultExtension = "png",
            SuggestedStartLocation = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Pictures),
            FileTypeChoices = [new FilePickerFileType("PNG Image") { Patterns = ["*.png"] }],
        });
        if (file is null) return;
        try
        {
            await using var stream = await file.OpenWriteAsync();
            stream.SetLength(0);
            await stream.WriteAsync(bytes);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync($"Could not save the picture:\n\n{ex.Message}");
        }
    }

    // Invisible PNG tEXt — prompt and style only.
    private byte[] EmbedSaveMetadata(byte[] png)
    {
        var withPrompt = PngTextChunk.Embed(png, "TXT2IMG Prompt", CurrentRawPrompt ?? "");
        return PngTextChunk.Embed(withPrompt, "TXT2IMG Style", CurrentStyle ?? "");
    }

    // Turns the user's own prompt into a filesystem-safe filename — this is a local text
    // slugify, not a call to an AI service: an actual AI summarization call would need a
    // network round-trip (and likely an API fee), which breaks the 100%-local/no-cost
    // guarantee the rest of this app is built around.
    private static string SlugifyFileName(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) return "TXT2IMG";

        var builder = new StringBuilder();
        var lastWasDash = false;
        foreach (var ch in prompt.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length > 60)
        {
            slug = slug[..60].TrimEnd('-');
        }
        return string.IsNullOrEmpty(slug) ? "TXT2IMG" : slug;
    }

    private void UpdateStyleDescription()
    {
        var style = SelectedStyle;
        StyleDescriptionText.Text = style switch
        {
            "Cartoon" => "Cartoon — bold outlines, bright colors, full scene",
            "Icon" => "Flat vector logo/icon — one centered glyph, minimal palette",
            "Comic Book" => "Graphic novel comic — bold ink, halftone, dynamic angle",
            "Anime" => "Manga/cel anime — clean line art, flat cel shading, painted skies",
            "Watercolor" => "Wet-on-wet watercolor — paper texture, pastel tones",
            "Graphic Oil" => "Hard-edged textured oil — blocky palette-knife paint on the subject",
            "Oil Painting" => "Classical oil — thick brushstrokes, canvas texture, museum",
            "Soft Oil" => "Soft atmospheric oil — blended light, gentle painterly scene",
            "Claymation" => "Stop-motion clay — sculpted texture, no stray hands",
            "Fantasy Art" => "D&D rulebook style — painted heroic fantasy, RPG handbook art",
            "Dark Fantasy" => "Dark medieval fantasy — muted tones, epic mood",
            "Horror" => "Eerie horror — cold green moonlight, creeping fog, lurking shadows, no gore",
            "Rotting" => "Rot and decay — mold, rust, peeling paint, moss and fungus, abandoned and overgrown, no gore",
            "Cave Painting" => "Cave painting — ochre and charcoal figures and handprints painted on rough rock",
            "Surrealism" => "Surrealism — dreamlike impossible scale, floating and bent objects, eerie calm",
            "Marker Illustration" => "Marker illustration — streaky felt-tip strokes, thick outlines, white paper showing through",
            "Greek Vase Painting" => "Greek vase painting — black silhouette figures with scratched details on orange terracotta",
            "Psychedelic Poster" => "Psychedelic poster — swirling shapes and vibrating clashing colors, 1960s style",
            "Lithophane" => "Lithophane — carved translucent white relief glowing from behind, soft warm gradations",
            "Porcelain" => "Porcelain — glossy white glazed ceramic hand-painted in blue cobalt patterns",
            "Batik" => "Batik — wax-resist dyed cloth, bold flowing outlines, rich layered dye colors",
            "Cross-Stitch" => "Cross-stitch — tiny X stitches of colored thread on cream aida cloth",
            "Crystal Glass" => "Crystal glass — clear faceted crystal with sparkling refractions",
            "Etching" => "Etching — fine hatched black ink lines on cream paper",
            "Topographic Map" => "Topographic map — flowing contour lines in brown and green on map paper",
            "X-Ray" => "X-ray — everything a see-through blue-white glow on solid black",
            "Photorealistic" => "Real photograph — natural light, true skin texture and pores, no painted look",
            "Pixel Art" => "16-bit RPG pixel art — clean hard pixels, limited palette",
            "3D Render" => "Stylized 3D animated-film look — smooth rounded shapes, saturated color",
            "Greyscale" => "Greyscale photo — the full range of grey tones, no color",
            "Vintage Photo" => "Yellowed film — grain, scratches, light leaks",
            "Cyberpunk" => "Neon night city — rain, holograms, magenta/cyan dystopia",
            "Ink Wash" => "Chinese ink wash / sumi-e — soft washes, brush calligraphy",
            "Line Art" => "Line art — sleek minimalist vector outlines",
            "Film Noir" => "Film noir — high-contrast mono, 1940s dramatic shadows",
            "Impressionist" => "Impressionist — loose brushwork, light over form",
            "Pointillism" => "Pointillism — image built from tiny dots of color",
            "Pop Art" => "Pop art — bright colors, bold outlines, kitsch",
            "Steampunk" => "Steampunk — brass, copper, gears, antique mechanical",
            "Origami" => "Origami — folded paper, pleats, clean geometric form",
            "Paper Quilling" => "Paper quilling — edge-standing paper strips curled into coils, scrolls and teardrops, on ivory paper",
            "Paper Cut Collage" => "Paper cut collage — layered mixed-media paper cuts",
            "Papercut Shadow Box" => "Papercut shadow box — layered silhouettes with depth",
            "Silhouette" => "Silhouette — high-contrast black-and-white shapes",
            "Stacked Papercut" => "Stacked papercut — precision-cut layered depth",
            "Tribal" => "Tribal — bold indigenous patterns, natural colors",
            "Zentangle" => "Zentangle — black pen outline filled with repeating tangle patterns on a square tile",
            "Stained Glass" => "Stained glass — colored glass pieces held by black lead lines, lit from behind",
            "Mosaic" => "Mosaic — the whole picture built from small stone tiles and grout",
            "Linocut" => "Linocut print — bold carved lines, flat inks on cream paper",
            "Pencil Sketch" => "Pencil sketch — graphite hatching on white paper, grey tones only",
            "Colored Pencil" => "Colored pencil — waxy layered strokes on textured paper",
            "Art Nouveau" => "Art Nouveau — flowing lines, ornate floral borders, Mucha-style flat color",
            "Gouache Painting" => "Gouache — flat opaque matte paint, muted palette, mid-century illustration",
            "Low Poly" => "Low poly — the scene built from flat-shaded triangle facets",
            "Voxel Art" => "Voxel art — the scene built from small cubes, like blocky 3D pixels",
            "Baroque" => "Baroque — dramatic light and shadow, deep dark background, rich warm colors",
            "Fauvism" => "Fauvism — bold unnatural colors, flat simplified forms, expressive brushstrokes",
            "Retro Futurism" => "Retro futurism — optimistic mid-century sci-fi poster, chrome and atomic-age curves",
            "VHS Analog" => "VHS analog — videotape still with scan lines, color bleed and faded colors",
            "Bauhaus Poster" => "Bauhaus poster — primary colors, bold geometric shapes, asymmetric modernist layout",
            "Tilt-Shift Miniature" => "Tilt-shift — selective focus that makes the scene look like a tiny model",
            "Storybook Illustration" => "Storybook — ink outlines with soft watercolor washes, fairy-tale picture book",
            "Coloring Book" => "Coloring book — clean thick black outlines on white, nothing filled in",
            "Bioluminescent Botanical Surrealism" => "Bioluminescent surrealism — glowing plants and dreamlike forms in unusual colors",
            "Paper Sculpture" => "Paper sculpture — a miniature scene sculpted from curled white and pastel paper in a box",
            "Ukiyo-e Woodblock" => "Ukiyo-e — Japanese woodblock print, flat indigo colors, bold contours, woodgrain",
            "Wax Sculpture" => "Wax sculpture — the subject molded from glossy colored candle wax",
            "Underwater" => "Underwater — the subject beneath the sea, sun rays from above, bubbles and seaweed",
            "Sci-Fi Tech" => "Sci-fi tech — the subject rebuilt as sleek white future technology with glowing blue seams",
            "Blueprint" => "Blueprint — thin white lines on blue drafting paper, grid and measurement ticks",
            "Scratchboard" => "Scratchboard — white scratched lines on solid black, engraved hatching",
            "Crayon Drawing" => "Crayon drawing — thick waxy strokes, bright colors, naive hand-drawn look",
            "Felt Craft" => "Felt craft — cut wool felt pieces stitched together, fuzzy fibers",
            "Embroidery" => "Embroidery — the picture stitched in colored thread on fabric",
            "Chalk Pastel" => "Chalk pastel — soft powdery colors on dark paper",
            _ => "No style applied — just your prompt, as the model interprets it by default", // None
        };

    }

    private async Task ShowMessageAsync(string message)
    {
        var ok = Push("OK", 90, 34);
        ok.HorizontalAlignment = HorizontalAlignment.Right;
        var dialog = new Window
        {
            Title = "TXT2IMG", Width = 460, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = CardBackground,
            Content = new StackPanel
            {
                Margin = new Thickness(18), Spacing = 16,
                Children = { new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok },
            },
        };
        ok.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(this);
    }

    private byte[]? CurrentImageBytes;
    private string? CurrentRawPrompt;
    private string? CurrentStyle;
    private int _currentPreviewIndex = -1;
}

/// <summary>One of the five results.</summary>
public sealed class ResultItem
{
    /// <summary>Diffusion resolution (img2img source for New Variation).</summary>
    public byte[]? NativeGenerationBytes { get; set; }
    public byte[]? Bytes { get; set; }
    public Bitmap? Thumbnail { get; set; }
    public string? RawPrompt { get; set; }
    public string? Style { get; set; }
    /// <summary>Aspect dropdown value when this PNG was generated.</summary>
    public string? GenerationAspectLabel { get; set; }
    public bool GenerationFailed { get; set; }
}

/// <summary>The box a result is shown in: a plus until there is a picture, a cross if it failed.</summary>
public sealed class Slot : Panel
{
    private readonly TextBlock mark = new()
    {
        FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Image image = new();
    private readonly Border outline = new() { BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(12) };

    public Slot()
    {
        Width = Height = 96;
        Cursor = new Cursor(StandardCursorType.Hand);
        Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.Parse("#FF17161D")), BorderBrush = new SolidColorBrush(Color.Parse("#FF37364A")),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), ClipToBounds = true,
            Child = new Grid { Children = { mark, image } },
        });
        Children.Add(outline);
    }

    public void Show(ResultItem item, bool letterbox)
    {
        mark.Text = item.GenerationFailed ? "\u00D7" : "+";
        mark.Foreground = new SolidColorBrush(Color.Parse(item.GenerationFailed ? "#FFDC5A5A" : "#FF6A6A6A"));
        image.Source = item.Thumbnail;
        image.Stretch = letterbox ? Stretch.Uniform : Stretch.UniformToFill;
        if (item.Bytes is null) outline.BorderBrush = Brushes.Transparent;
        ToolTip.SetTip(this, item.GenerationFailed ? "Blank GPU output — try 768 or lower load (fewer concurrent apps)"
            : item.Bytes is null ? "Nothing generated yet" : "Click to preview");
    }

    public void SetActive(bool active, ResultItem item)
    {
        outline.BorderBrush = active ? Brushes.MediumPurple : Brushes.Transparent;
        if (item.Bytes is not null) ToolTip.SetTip(this, active ? "Currently previewed" : "Click to preview");
    }
}

/// <summary>Holds its child at a given width-to-height ratio, as large as the space allows.</summary>
public sealed class AspectBox : Decorator
{
    private double ratio = 1;

    public double Ratio
    {
        get => ratio;
        set { ratio = value; InvalidateMeasure(); }
    }

    private Size Fit(Size space)
    {
        if (double.IsInfinity(space.Width) || double.IsInfinity(space.Height)) return new Size(0, 0);
        var width = Math.Min(space.Width, space.Height * ratio);
        return new Size(width, width / ratio);
    }

    protected override Size MeasureOverride(Size available)
    {
        Child?.Measure(Fit(available));
        return new Size(0, 0); // takes what it is given, asks for nothing
    }

    protected override Size ArrangeOverride(Size final)
    {
        var size = Fit(final);
        Child?.Arrange(new Rect((final.Width - size.Width) / 2, (final.Height - size.Height) / 2, size.Width, size.Height));
        return final;
    }
}
