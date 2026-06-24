using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;

namespace WPF.Experiment.net8Demo
{
    public partial class MainWindow
    {
        private const double RotationSensitivity = 0.4d;

        private bool _isRotating;
        private Point _lastMousePosition;
        private Point3D _rotationTarget;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
            Closed += OnClosed;
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            Closed -= OnClosed;
            (DataContext as IDisposable)?.Dispose();
        }

        private void PointCloudViewport_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not MainViewModel { Camera: { } camera })
            {
                return;
            }

            _rotationTarget = camera.Position + camera.LookDirection;
            _lastMousePosition = e.GetPosition(PointCloudViewport);
            _isRotating = true;
            PointCloudViewport.CaptureMouse();
            Mouse.OverrideCursor = Cursors.SizeAll;
            e.Handled = true;
        }

        private void PointCloudViewport_OnPreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isRotating || e.LeftButton != MouseButtonState.Pressed || DataContext is not MainViewModel { Camera: PerspectiveCamera camera })
            {
                return;
            }

            var currentPosition = e.GetPosition(PointCloudViewport);
            var delta = currentPosition - _lastMousePosition;
            _lastMousePosition = currentPosition;

            RotateCamera(camera, delta);
            e.Handled = true;
        }

        private void PointCloudViewport_OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            EndRotation();
            e.Handled = true;
        }

        private void PointCloudViewport_OnMouseLeave(object sender, MouseEventArgs e)
        {
            if (_isRotating && e.LeftButton != MouseButtonState.Pressed)
            {
                EndRotation();
            }
        }

        private void EndRotation()
        {
            if (!_isRotating)
            {
                return;
            }

            _isRotating = false;
            PointCloudViewport.ReleaseMouseCapture();
            Mouse.OverrideCursor = null;
        }

        private void RotateCamera(PerspectiveCamera camera, Vector delta)
        {
            var offset = camera.Position - _rotationTarget;
            if (offset.LengthSquared <= double.Epsilon)
            {
                return;
            }

            var up = camera.UpDirection;
            if (up.LengthSquared <= double.Epsilon)
            {
                up = new Vector3D(0, 0, 1);
            }
            up.Normalize();

            var viewDirection = camera.LookDirection;
            if (viewDirection.LengthSquared <= double.Epsilon)
            {
                viewDirection = _rotationTarget - camera.Position;
            }
            viewDirection.Normalize();

            var right = Vector3D.CrossProduct(viewDirection, up);
            if (right.LengthSquared <= double.Epsilon)
            {
                right = Vector3D.CrossProduct(viewDirection, new Vector3D(0, 1, 0));
                if (right.LengthSquared <= double.Epsilon)
                {
                    right = Vector3D.CrossProduct(viewDirection, new Vector3D(1, 0, 0));
                }
            }
            right.Normalize();

            up = Vector3D.CrossProduct(right, viewDirection);
            up.Normalize();

            var yaw = new Quaternion(up, -delta.X * RotationSensitivity);
            var pitch = new Quaternion(right, delta.Y * RotationSensitivity);

            var transform = Matrix3D.Identity;
            transform.Rotate(yaw);
            transform.Rotate(pitch);

            var newOffset = transform.Transform(offset);
            var newUp = transform.Transform(up);
            if (newUp.LengthSquared <= double.Epsilon)
            {
                newUp = up;
            }
            newUp.Normalize();

            camera.Position = _rotationTarget + newOffset;
            camera.LookDirection = _rotationTarget - camera.Position;
            camera.UpDirection = newUp;
        }
    }
}
