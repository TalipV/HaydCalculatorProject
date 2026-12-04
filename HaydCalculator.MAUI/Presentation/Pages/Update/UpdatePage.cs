using CommunityToolkit.Maui.Markup;
using HaydCalculator.Presentation.Views.Calendar;
using HaydCalculator.Updates;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;

namespace HaydCalculator.Presentation.Pages.Update;

/// <summary>
/// The update dialog: a modal page that locks the app until the user skips the announced version.
/// It cannot be dismissed with the back button, and opening the download page leaves it open.
/// </summary>
public class UpdatePage : ContentPage
{
    private readonly string _installedVersion;
    private readonly string _newVersion;
    private readonly ILogger _logger;
    private readonly TaskCompletionSource _closed = new();

    public UpdatePage(string installedVersion, string newVersion, ILogger logger)
    {
        _installedVersion = installedVersion;
        _newVersion = newVersion;
        _logger = logger;

        SafeAreaEdges = new(SafeAreaRegions.Container);
        Shell.SetNavBarIsVisible(this, false);
        ApplyTheme();

        // the colors are picked once per build of the page, so a theme switch rebuilds it
        if (Application.Current is Application application)
        {
            application.RequestedThemeChanged += OnThemeChanged;
        }
    }

    /// <summary>
    /// Completes when the user has skipped the version and the page is gone.
    /// </summary>
    public Task Closed => _closed.Task;

    protected override bool OnBackButtonPressed()
    {
        // not cancelable
        return true;
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        BackgroundColor = DayColors.Pick("#F5F5F7", "#121212");

        var openButton = new Button
        {
            Text = UpdateTexts.OpenDownloadPage,
            BackgroundColor = Color.FromArgb("#512BD4"),
            TextColor = Colors.White,
        };
        openButton.Clicked += OnOpenDownloadPageClicked;

        var skipButton = new Button
        {
            Text = UpdateTexts.SkipVersion,
            BackgroundColor = Colors.Transparent,
            TextColor = DayColors.Pick("#512BD4", "#B39DFF"),
        };
        skipButton.Clicked += OnSkipVersionClicked;

        Content = new Border
        {
            BackgroundColor = DayColors.Pick("#FFFFFF", "#1E1E1E"),
            Stroke = DayColors.Pick("#E0E0E0", "#333333"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = 16,
            Margin = 24,
            MaximumWidthRequest = 400,
            Content = new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    new Label { Text = UpdateTexts.Title, FontSize = 18, TextColor = DayColors.Text }.Font(bold: true),
                    new Label { Text = UpdateTexts.Versions(_installedVersion, _newVersion), TextColor = DayColors.Text },
                    openButton,
                    skipButton,
                },
            },
        }.CenterVertical();
    }

    private async void OnOpenDownloadPageClicked(object? sender, EventArgs e)
    {
        try
        {
            await Launcher.Default.OpenAsync(UpdateChecker.DownloadPage);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not open the download page");
        }
    }

    private async void OnSkipVersionClicked(object? sender, EventArgs e)
    {
        try
        {
            if (Application.Current is Application application)
            {
                application.RequestedThemeChanged -= OnThemeChanged;
            }

            await Navigation.PopModalAsync(animated: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not close the update dialog");
        }
        finally
        {
            _closed.TrySetResult();
        }
    }
}
