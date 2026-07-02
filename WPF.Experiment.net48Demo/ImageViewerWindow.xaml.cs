using System;
using System.Windows;
using System.Windows.Input;

namespace WPF.Experiment.net48Demo
{
    public partial class ImageViewerWindow
    {
        private Point? _dragStartPoint;
        private double _dragStartHorizontalOffset;
        private double _dragStartVerticalOffset;

        public ImageViewerWindow()
        {
            InitializeComponent();
            DataContext = new ImageViewerViewModel(new ImageFileDialogService());
        }

        private ImageViewerViewModel? ViewModel => DataContext as ImageViewerViewModel;

        private void OnViewerPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (ViewModel?.HasImage != true)
            {
                return;
            }

            var zoomDelta = e.Delta / 120d * 0.1d;
            var mousePosition = e.GetPosition(ImageScrollViewer);
            var relativeX = GetRelativeOffset(ImageScrollViewer.HorizontalOffset, mousePosition.X, ImageScrollViewer.ExtentWidth);
            var relativeY = GetRelativeOffset(ImageScrollViewer.VerticalOffset, mousePosition.Y, ImageScrollViewer.ExtentHeight);

            if (!ViewModel.TrySetZoomFactor(ViewModel.ZoomFactor + zoomDelta))
            {
                return;
            }

            ImageScrollViewer.UpdateLayout();

            ImageScrollViewer.ScrollToHorizontalOffset(GetTargetOffset(relativeX, mousePosition.X, ImageScrollViewer.ViewportWidth, ImageScrollViewer.ExtentWidth));
            ImageScrollViewer.ScrollToVerticalOffset(GetTargetOffset(relativeY, mousePosition.Y, ImageScrollViewer.ViewportHeight, ImageScrollViewer.ExtentHeight));

            e.Handled = true;
        }

        private void OnViewerMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ViewModel?.HasImage != true)
            {
                return;
            }

            _dragStartPoint = e.GetPosition(ImageScrollViewer);
            _dragStartHorizontalOffset = ImageScrollViewer.HorizontalOffset;
            _dragStartVerticalOffset = ImageScrollViewer.VerticalOffset;
            ViewerBorder.CaptureMouse();
            Cursor = Cursors.Hand;
            e.Handled = true;
        }

        private void OnViewerMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragStartPoint is null || !ViewerBorder.IsMouseCaptured)
            {
                return;
            }

            var currentPoint = e.GetPosition(ImageScrollViewer);
            var delta = currentPoint - _dragStartPoint.Value;

            ImageScrollViewer.ScrollToHorizontalOffset(_dragStartHorizontalOffset - delta.X);
            ImageScrollViewer.ScrollToVerticalOffset(_dragStartVerticalOffset - delta.Y);
            e.Handled = true;
        }

        private void OnViewerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            EndDragging();
        }

        private void OnViewerMouseLeave(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                return;
            }

            EndDragging();
        }

        private void EndDragging()
        {
            _dragStartPoint = null;

            if (ViewerBorder.IsMouseCaptured)
            {
                ViewerBorder.ReleaseMouseCapture();
            }

            Cursor = Cursors.Arrow;
        }

        private static double GetRelativeOffset(double currentOffset, double pointerOffset, double extentLength)
        {
            if (extentLength <= 0d)
            {
                return 0d;
            }

            return (currentOffset + pointerOffset) / extentLength;
        }

        private static double GetTargetOffset(double relativeOffset, double pointerOffset, double viewportLength, double extentLength)
        {
            var targetOffset = relativeOffset * extentLength - pointerOffset;
            var maxOffset = Math.Max(0d, extentLength - viewportLength);

            if (targetOffset < 0d)
            {
                return 0d;
            }

            return targetOffset > maxOffset ? maxOffset : targetOffset;
        }
    }
}
