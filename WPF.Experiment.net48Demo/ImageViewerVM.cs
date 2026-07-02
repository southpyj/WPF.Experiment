using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace WPF.Experiment.net48Demo
{
    internal partial class ImageViewerVM : ObservableObject
    {
        [ObservableProperty]
        private string _imageSource = @"E:\file\image\opencvtest.jpg";
    }
}
