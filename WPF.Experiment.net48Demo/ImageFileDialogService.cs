using Microsoft.Win32;

namespace WPF.Experiment.net48Demo
{
    public sealed class ImageFileDialogService : IImageFileDialogService
    {
        public string? PickImageFile()
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择图片",
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|所有文件|*.*",
                Multiselect = false,
                CheckFileExists = true
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }
    }
}
