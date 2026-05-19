using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AIWriter.Desktop.Dialogs;

public sealed class ConfirmationDialog : Window
{
    private ConfirmationDialog(string title, string message, string primaryButtonText, string secondaryButtonText, string cancelButtonText)
    {
        Title = title;
        Width = 460;
        MinWidth = 460;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;

        TextBlock titleTextBlock = new()
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap
        };

        TextBlock messageTextBlock = new()
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.85
        };

        Button primaryButton = new()
        {
            Content = primaryButtonText,
            MinWidth = 96
        };

        Button secondaryButton = new()
        {
            Content = secondaryButtonText,
            MinWidth = 96
        };

        Button cancelButton = new()
        {
            Content = cancelButtonText,
            MinWidth = 96
        };

        primaryButton.Click += (_, _) => Close(ConfirmationDialogChoice.Primary);
        secondaryButton.Click += (_, _) => Close(ConfirmationDialogChoice.Secondary);
        cancelButton.Click += (_, _) => Close(ConfirmationDialogChoice.Cancel);

        StackPanel buttonStackPanel = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Children =
            {
                cancelButton,
                secondaryButton,
                primaryButton
            }
        };

        StackPanel contentStackPanel = new()
        {
            Margin = new(18),
            Spacing = 14,
            Children =
            {
                titleTextBlock,
                messageTextBlock,
                buttonStackPanel
            }
        };

        Content = contentStackPanel;
    }

    public static async Task<ConfirmationDialogChoice> ShowAsync(Window owner, string title, string message, string primaryButtonText, string secondaryButtonText, string cancelButtonText)
    {
        ConfirmationDialog confirmationDialog = new(title, message, primaryButtonText, secondaryButtonText, cancelButtonText);
        ConfirmationDialogChoice confirmationDialogChoice = await confirmationDialog.ShowDialog<ConfirmationDialogChoice>(owner);

        return confirmationDialogChoice;
    }
}