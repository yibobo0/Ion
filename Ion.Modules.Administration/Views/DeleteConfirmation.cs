using System.Windows;
using Wpf.Ui.Controls;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace Ion.Modules.Administration.Views
{
    internal static class DeleteConfirmation
    {
        public static async Task<bool> ShowAsync(string title, string message)
        {
            var dialog = new MessageBox
            {
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Title = title,
                Content = message,
                PrimaryButtonText = "删除",
                PrimaryButtonAppearance = ControlAppearance.Danger,
                CloseButtonText = "取消",
            };

            return await dialog.ShowDialogAsync() == MessageBoxResult.Primary;
        }
    }
}
