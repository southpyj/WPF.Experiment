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
    }
}
