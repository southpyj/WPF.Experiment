using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WPF.Experiment.net48Demo
{
    public partial class MainWindowViewModel : ObservableObject
    {
        private readonly IImageViewerWindowService _imageViewerWindowService;

        public MainWindowViewModel(IImageViewerWindowService imageViewerWindowService)
        {
            _imageViewerWindowService = imageViewerWindowService;
        }

        public string Title => "简洁图片查看器";

        public string Description => "点击下方按钮打开独立窗口，在窗口内选择本地图片并进行简单缩放浏览。";

        [RelayCommand]
        private void OpenImageViewer()
        {
            ImageViewer viewer = new();
            viewer.ShowDialog();
        }
    }
}
