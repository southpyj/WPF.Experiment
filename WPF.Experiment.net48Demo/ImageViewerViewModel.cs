using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WPF.Experiment.net48Demo
{
    public partial class ImageViewerViewModel : ObservableObject
    {
        private const double ZoomStep = 0.1d;
        private const double MinZoom = 0.1d;
        private const double MaxZoom = 5d;

        private readonly IImageFileDialogService _imageFileDialogService;

        public ImageViewerViewModel(IImageFileDialogService imageFileDialogService)
        {
            _imageFileDialogService = imageFileDialogService;
            StatusText = "支持 PNG、JPG、BMP、GIF、TIFF。";
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasImage))]
        [NotifyPropertyChangedFor(nameof(ImageVisibility))]
        [NotifyPropertyChangedFor(nameof(PlaceholderVisibility))]
        private BitmapSource? imageSource;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(WindowTitle))]
        [NotifyPropertyChangedFor(nameof(SelectedImageInfo))]
        private string? imagePath;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ImageScale))]
        [NotifyPropertyChangedFor(nameof(ZoomPercentText))]
        private double zoomFactor = 1d;

        [ObservableProperty]
        private string statusText = string.Empty;

        public bool HasImage => ImageSource is not null;

        public Visibility ImageVisibility => HasImage ? Visibility.Visible : Visibility.Collapsed;

        public Visibility PlaceholderVisibility => HasImage ? Visibility.Collapsed : Visibility.Visible;

        public double ImageScale => ZoomFactor;

        public string ZoomPercentText => $"{ZoomFactor:P0}";

        public string WindowTitle => string.IsNullOrWhiteSpace(ImagePath)
            ? "图片查看器"
            : $"图片查看器 - {Path.GetFileName(ImagePath)}";

        public string SelectedImageInfo => ImageSource is null || string.IsNullOrWhiteSpace(ImagePath)
            ? "未选择图片"
            : $"{Path.GetFileName(ImagePath)}  |  {ImageSource.PixelWidth} × {ImageSource.PixelHeight}";

        [RelayCommand]
        private void OpenImage()
        {
            var filePath = _imageFileDialogService.PickImageFile();
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            var selectedFilePath = filePath!;

            try
            {
                ImageSource = LoadBitmap(selectedFilePath);
                ImagePath = selectedFilePath;
                ZoomFactor = 1d;
                StatusText = $"已打开 {Path.GetFileName(selectedFilePath)}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                ImageSource = null;
                ImagePath = null;
                StatusText = $"无法打开图片：{ex.Message}";
            }
        }

        [RelayCommand]
        private void ZoomIn()
        {
            SetZoomFactor(ZoomFactor + ZoomStep);
        }

        [RelayCommand]
        private void ZoomOut()
        {
            SetZoomFactor(ZoomFactor - ZoomStep);
        }

        [RelayCommand]
        private void ResetZoom()
        {
            SetZoomFactor(1d);
        }

        public bool TrySetZoomFactor(double zoomFactor)
        {
            var clampedZoom = Clamp(zoomFactor, MinZoom, MaxZoom);
            if (Math.Abs(clampedZoom - ZoomFactor) < 0.0001d)
            {
                return false;
            }

            ZoomFactor = clampedZoom;
            return true;
        }

        private static BitmapImage LoadBitmap(string filePath)
        {
            using var stream = File.OpenRead(filePath);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        private void SetZoomFactor(double zoomFactor)
        {
            ZoomFactor = Clamp(zoomFactor, MinZoom, MaxZoom);
        }
    }
}
