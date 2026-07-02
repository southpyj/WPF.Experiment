using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace WPF.Experiment.net48Demo
{
    /// <summary>
    /// ImageViewer.xaml 的交互逻辑
    /// </summary>
    public partial class ImageViewer : Window
    {
        private Point _start;
        private bool _dragging;

        public ImageViewer()
        {
            InitializeComponent();
            this.DataContext = new ImageViewerVM();

            MouseWheel += OnMouseWheel;
            MouseLeftButtonDown += OnMouseDown;
            MouseLeftButtonUp += OnMouseUp;
            MouseMove += OnMouseMove;
            MouseDoubleClick += OnDoubleClick;
        }

        private MatrixTransform Transform =>
        (MatrixTransform)ImageTransform;

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var matrix = Transform.Matrix;

            double scale = e.Delta > 0 ? 1.2 : 1 / 1.2;

            Point p = e.GetPosition(ImageControl);

            matrix.ScaleAt(scale, scale, p.X, p.Y);

            Transform.Matrix = matrix;
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            _dragging = true;
            _start = e.GetPosition(this);

            CaptureMouse();
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;

            var current = e.GetPosition(this);

            Vector delta = current - _start;

            var matrix = Transform.Matrix;

            matrix.Translate(delta.X, delta.Y);

            Transform.Matrix = matrix;

            _start = current;
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            _dragging = false;
            ReleaseMouseCapture();
        }

        private void OnDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Transform.Matrix = Matrix.Identity;
        }
    }
}
