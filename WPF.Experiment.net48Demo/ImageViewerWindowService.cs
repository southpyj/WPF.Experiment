using System.Windows;

namespace WPF.Experiment.net48Demo
{
    public sealed class ImageViewerWindowService : IImageViewerWindowService
    {
        public void Show()
        {
            var window = new ImageViewerWindow();
            if (Application.Current?.MainWindow is Window owner)
            {
                window.Owner = owner;
            }

            window.Show();
        }
    }
}
