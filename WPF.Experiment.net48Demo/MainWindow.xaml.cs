using System.Windows;

namespace WPF.Experiment.net48Demo
{
    public partial class MainWindow
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel(new ImageViewerWindowService());
        }
    }
}