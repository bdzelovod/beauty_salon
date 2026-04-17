using System.Windows;
using System.Windows.Media;
using beauty_salon.Infrastructure;

namespace beauty_salon.Views
{
    public partial class ModalDialogWindow : Window
    {
        public string DialogTitle { get; }
        public string DialogMessage { get; }
        public Brush AccentBrush { get; }
        public string Glyph { get; }

        public ModalDialogWindow(string title, string message, DialogKind kind)
        {
            InitializeComponent();

            DialogTitle = title;
            DialogMessage = message;
            AccentBrush = ResolveBrush(kind);
            Glyph = ResolveGlyph(kind);

            DataContext = this;
        }

        private static Brush ResolveBrush(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Success:
                    return new SolidColorBrush(Color.FromRgb(74, 163, 114));
                case DialogKind.Warning:
                    return new SolidColorBrush(Color.FromRgb(224, 156, 40));
                case DialogKind.Error:
                    return new SolidColorBrush(Color.FromRgb(205, 75, 108));
                default:
                    return new SolidColorBrush(Color.FromRgb(160, 79, 134));
            }
        }

        private static string ResolveGlyph(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Success:
                    return "✓";
                case DialogKind.Warning:
                    return "!";
                case DialogKind.Error:
                    return "×";
                default:
                    return "i";
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
