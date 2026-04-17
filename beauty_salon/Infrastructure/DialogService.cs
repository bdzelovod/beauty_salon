using System.Linq;
using System.Windows;
using beauty_salon.Views;

namespace beauty_salon.Infrastructure
{
    public enum DialogKind
    {
        Info,
        Success,
        Warning,
        Error
    }

    public static class DialogService
    {
        public static void Show(string message, string title, MessageBoxButton buttons, MessageBoxImage icon)
        {
            var kind = MapKind(icon, title);
            Show(message, title, kind);
        }

        public static void Info(string message, string title = "Информация")
        {
            Show(message, title, DialogKind.Info);
        }

        public static void Success(string message, string title = "Успех")
        {
            Show(message, title, DialogKind.Success);
        }

        public static void Warning(string message, string title = "Внимание")
        {
            Show(message, title, DialogKind.Warning);
        }

        public static void Error(string message, string title = "Ошибка")
        {
            Show(message, title, DialogKind.Error);
        }

        private static void Show(string message, string title, DialogKind kind)
        {
            var owner = Application.Current?.Windows
                .OfType<Window>()
                .FirstOrDefault(w => w.IsActive);

            var dialog = new ModalDialogWindow(title, message, kind);
            if (owner != null && owner != dialog)
            {
                dialog.Owner = owner;
            }

            dialog.ShowDialog();
        }

        private static DialogKind MapKind(MessageBoxImage icon, string title)
        {
            if (icon == MessageBoxImage.Warning || icon == MessageBoxImage.Exclamation)
            {
                return DialogKind.Warning;
            }

            if (icon == MessageBoxImage.Error || icon == MessageBoxImage.Hand || icon == MessageBoxImage.Stop)
            {
                return DialogKind.Error;
            }

            if (icon == MessageBoxImage.Information || icon == MessageBoxImage.Asterisk)
            {
                return string.Equals(title, "Успех") ? DialogKind.Success : DialogKind.Info;
            }

            return DialogKind.Info;
        }
    }
}
