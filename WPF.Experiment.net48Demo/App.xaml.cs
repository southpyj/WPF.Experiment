using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Navigation;

namespace WPF.Experiment.net48Demo
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnLoadCompleted(NavigationEventArgs e)
        {
            _ = LanguageKeys.Cancel;
            base.OnLoadCompleted(e);
        }
    }

}
