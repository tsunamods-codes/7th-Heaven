using System.Windows;
using AppCore;
using AppUI.Windows;

namespace AppUI.Classes
{
    internal static class IroOverwritePrompt
    {
        public static bool ConfirmPack(Window owner, string path)
        {
            return owner.Dispatcher.Invoke(() =>
            {
                var dialog = new MessageDialogWindow(
                    ResourceHelper.Get(StringKey.Warning),
                    string.Format(ResourceHelper.Get(StringKey.IroConfirmPackOverwrite), path),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                )
                {
                    Owner = owner,
                };
                dialog.ShowDialog();
                return dialog.ViewModel.Result == MessageBoxResult.Yes;
            });
        }

        public static IroFileConflictChoice ConfirmUnpack(Window owner, string path)
        {
            return owner.Dispatcher.Invoke(() =>
            {
                var dialog = new IroFileConflictWindow(path) { Owner = owner };
                dialog.ShowDialog();
                return dialog.Choice;
            });
        }
    }
}
