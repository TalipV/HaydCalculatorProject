using HaydCalculator.Updates;
using Microsoft.Extensions.Logging;

namespace HaydCalculator.Presentation.Pages.Update;

/// <summary>
/// Runs the update check for the main page and shows the update dialog on top of it.
/// </summary>
public class UpdatePrompter(UpdateChecker updateChecker, ILogger<UpdatePrompter> logger)
{
    private bool _isDialogOpen;

    /// <summary>
    /// Call whenever <paramref name="mainPage"/> comes to the foreground. Shows the dialog at once
    /// for a version found by an earlier check, then checks again in the background.
    /// </summary>
    public async Task RunAsync(Page mainPage)
    {
        try
        {
            await ShowDialogIfNeededAsync(mainPage);

            if (await updateChecker.CheckAsync())
            {
                await ShowDialogIfNeededAsync(mainPage);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Update prompt failed");
        }
    }

    private async Task ShowDialogIfNeededAsync(Page mainPage)
    {
        // only on top of the main page itself, never over another dialog
        if (_isDialogOpen
            || mainPage.Navigation.ModalStack.Count > 0
            || updateChecker.GetVersionToAnnounce() is not string newVersion)
        {
            return;
        }

        _isDialogOpen = true;
        try
        {
            var updatePage = new UpdatePage(updateChecker.InstalledVersion, newVersion, logger);
            await mainPage.Navigation.PushModalAsync(updatePage, animated: false);
            await updatePage.Closed;
            updateChecker.SkipVersion(newVersion);
        }
        finally
        {
            _isDialogOpen = false;
        }
    }
}
