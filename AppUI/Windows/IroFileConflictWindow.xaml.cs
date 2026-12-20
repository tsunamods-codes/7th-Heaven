using System.Windows;

namespace AppUI.Windows
{
    internal enum IroFileConflictChoice
    {
        Cancel,
        Replace,
        ReplaceAll,
        Skip,
        SkipAll,
    }

    public partial class IroFileConflictWindow : Window
    {
        internal IroFileConflictChoice Choice { get; private set; } = IroFileConflictChoice.Cancel;

        public IroFileConflictWindow(string path)
        {
            InitializeComponent();
            filePath.Text = path;
        }

        private void Replace_Click(object sender, RoutedEventArgs e) =>
            Choose(IroFileConflictChoice.Replace);

        private void ReplaceAll_Click(object sender, RoutedEventArgs e) =>
            Choose(IroFileConflictChoice.ReplaceAll);

        private void Skip_Click(object sender, RoutedEventArgs e) =>
            Choose(IroFileConflictChoice.Skip);

        private void SkipAll_Click(object sender, RoutedEventArgs e) =>
            Choose(IroFileConflictChoice.SkipAll);

        private void Choose(IroFileConflictChoice choice)
        {
            Choice = choice;
            DialogResult = true;
        }
    }
}
