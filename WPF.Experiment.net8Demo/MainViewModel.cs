using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HelixToolkit;
using HelixToolkit.SharpDX;
using LMIProfileCloudMock;
using LMIProfileCloudMock.Data;
using LMIProfileCloudMock.Shapes;
using WpfPhongMaterial = HelixToolkit.Wpf.SharpDX.PhongMaterial;

namespace WPF.Experiment.net8Demo
{
    public partial class MainViewModel : ObservableObject, IDisposable
    {
        private const int MaxSliceCount = 160;
        private const int SliceStride = 1;

        private readonly object _syncRoot = new();
        private readonly Queue<IReadOnlyList<ProfileCloudPoint>> _sliceBuffer = new();
        private readonly Queue<IReadOnlyList<ProfileCloudPoint>> _pendingSlices = new();
        private readonly ILMIProfileService _lmiProfileService;
        private int _uiRefreshScheduled;
        private bool _disposed;

        public MainViewModel()
            : this(new LMIProfileServiceMock(
                shape: new ConeShape(baseRadius: 0.07, tipRadius: 0.012, height: 0.1, sensorCount: 4),
                intervalMs: 30,
                speed: 0.02))
        {
        }

        public MainViewModel(ILMIProfileService lmiProfileService)
        {
            _lmiProfileService = lmiProfileService;
            EffectsManager = new DefaultEffectsManager();
            PointCloudGeometry = CreatePointGeometry(Array.Empty<ProfileCloudPoint>(), 0d);
            CylinderSurfaceGeometry = CreateSurfaceGeometry(Array.Empty<IReadOnlyList<ProfileCloudPoint>>(), 0d);
            SurfaceMaterial = CreateSurfaceMaterial();
            Camera = new PerspectiveCamera
            {
                Position = new Point3D(0.18, 0.32, 0.18),
                LookDirection = new Vector3D(-0.18, -0.24, -0.12),
                UpDirection = new Vector3D(0, 0, 1),
                NearPlaneDistance = 0.001,
                FarPlaneDistance = 100
            };

            _lmiProfileService.OnProfileCloudDataReceived += OnProfileCloudDataReceived;
            ServiceStatus = "已接入 ILMIProfileService，等待锥体合并点云...";
        }

        public IEffectsManager EffectsManager { get; }

        public WpfPhongMaterial SurfaceMaterial { get; }

        [ObservableProperty]
        private PerspectiveCamera camera = null!;

        [ObservableProperty]
        private PointGeometry3D pointCloudGeometry = null!;

        [ObservableProperty]
        private HelixToolkit.SharpDX.MeshGeometry3D cylinderSurfaceGeometry = null!;

        [ObservableProperty]
        private Color pointColor = Color.FromRgb(72, 186, 255);

        [ObservableProperty]
        private double pointSize = 8d;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusText))]
        private string serviceStatus = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusText))]
        private int sliceCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusText))]
        private int pointCount;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusText))]
        private double currentProfileY;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayModeButtonText))]
        [NotifyPropertyChangedFor(nameof(PointCloudVisibility))]
        [NotifyPropertyChangedFor(nameof(SurfaceVisibility))]
        private bool isSurfaceMode;

        public string StatusText =>
            $"{ServiceStatus} | 帧数: {SliceCount} | 点数: {PointCount:N0} | 当前Y: {CurrentProfileY:F4}";

        public string DisplayModeButtonText => IsSurfaceMode ? "切换为点云" : "切换为空心曲面";

        public Visibility PointCloudVisibility => IsSurfaceMode ? Visibility.Collapsed : Visibility.Visible;

        public Visibility SurfaceVisibility => IsSurfaceMode ? Visibility.Visible : Visibility.Collapsed;

        private void OnProfileCloudDataReceived(object? sender, List<ProfileCloudPoint> profileSlice)
        {
            if (_disposed)
            {
                return;
            }

            var sampledSlice = Downsample(profileSlice);

            lock (_syncRoot)
            {
                _pendingSlices.Enqueue(sampledSlice);
            }

            if (Interlocked.Exchange(ref _uiRefreshScheduled, 1) == 0)
            {
                _ = Application.Current.Dispatcher.BeginInvoke(DrainPendingSlice);
            }
        }

        private void DrainPendingSlice()
        {
            while (true)
            {
                IReadOnlyList<ProfileCloudPoint>? nextSlice;

                lock (_syncRoot)
                {
                    nextSlice = _pendingSlices.Count > 0 ? _pendingSlices.Dequeue() : null;
                }

                if (nextSlice is null)
                {
                    break;
                }

                AppendSlice(nextSlice);
            }

            Interlocked.Exchange(ref _uiRefreshScheduled, 0);

            lock (_syncRoot)
            {
                if (_pendingSlices.Count > 0 && Interlocked.Exchange(ref _uiRefreshScheduled, 1) == 0)
                {
                    _ = Application.Current.Dispatcher.BeginInvoke(DrainPendingSlice);
                }
            }
        }

        private void AppendSlice(IReadOnlyList<ProfileCloudPoint> slice)
        {
            if (slice.Count <= 0)
            {
                ServiceStatus = _sliceBuffer.Count > 0
                    ? "当前帧无有效点云，保留最近锥体轮廓"
                    : "当前帧无有效点云，等待下一帧";
                return;
            }

            _sliceBuffer.Enqueue(slice);
            while (_sliceBuffer.Count > MaxSliceCount)
            {
                _sliceBuffer.Dequeue();
            }

            var slices = _sliceBuffer.ToArray();
            var mergedPoints = slices.SelectMany(static points => points).ToArray();
            var displayCenterY = GetDisplayCenterY(mergedPoints);

            PointCloudGeometry = CreatePointGeometry(mergedPoints, displayCenterY);
            CylinderSurfaceGeometry = CreateSurfaceGeometry(slices, displayCenterY);
            SliceCount = slices.Length;
            PointCount = mergedPoints.Length;
            CurrentProfileY = slice[^1].Y;
            ServiceStatus = IsSurfaceMode
                ? "ILMIProfileService 正在推送空心锥体曲面"
                : "ILMIProfileService 正在推送锥体合并点云";
        }

        private static PointGeometry3D CreatePointGeometry(IEnumerable<ProfileCloudPoint> points, double displayCenterY)
        {
            var positions = new Vector3Collection();

            foreach (var point in points)
            {
                positions.Add(new Vector3((float)point.X, (float)(point.Y - displayCenterY), (float)point.Z));
            }

            return new PointGeometry3D
            {
                Positions = positions,
                IsDynamic = true,
                PreDefinedVertexCount = Math.Max(positions.Count, 4096)
            };
        }

        private static HelixToolkit.SharpDX.MeshGeometry3D CreateSurfaceGeometry(IReadOnlyList<IReadOnlyList<ProfileCloudPoint>> slices, double displayCenterY)
        {
            var mesh = new HelixToolkit.SharpDX.MeshGeometry3D
            {
                Positions = new Vector3Collection(),
                Normals = new Vector3Collection(),
                TriangleIndices = new IntCollection(),
                IsDynamic = true
            };

            if (slices.Count < 2)
            {
                mesh.PreDefinedVertexCount = 4096;
                mesh.PreDefinedIndexCount = 8192;
                return mesh;
            }

            var ringPointCount = slices[0].Count;
            if (ringPointCount < 3 || slices.Any(slice => slice.Count != ringPointCount))
            {
                mesh.PreDefinedVertexCount = 4096;
                mesh.PreDefinedIndexCount = 8192;
                return mesh;
            }

            var positions = new Vector3Collection(slices.Count * ringPointCount);
            var normals = new Vector3Collection(slices.Count * ringPointCount);
            var indices = new IntCollection((slices.Count - 1) * ringPointCount * 6);

            foreach (var slice in slices)
            {
                foreach (var point in slice)
                {
                    var radial = new Vector3((float)point.X, 0f, (float)point.Z);
                    if (radial.LengthSquared() < 1e-8f)
                    {
                        radial = Vector3.UnitX;
                    }
                    else
                    {
                        radial = Vector3.Normalize(radial);
                    }

                    positions.Add(new Vector3((float)point.X, (float)(point.Y - displayCenterY), (float)point.Z));
                    normals.Add(radial);
                }
            }

            for (var sliceIndex = 0; sliceIndex < slices.Count - 1; sliceIndex++)
            {
                var currentBase = sliceIndex * ringPointCount;
                var nextBase = (sliceIndex + 1) * ringPointCount;

                for (var pointIndex = 0; pointIndex < ringPointCount; pointIndex++)
                {
                    var nextPointIndex = (pointIndex + 1) % ringPointCount;

                    var i0 = currentBase + pointIndex;
                    var i1 = nextBase + pointIndex;
                    var i2 = nextBase + nextPointIndex;
                    var i3 = currentBase + nextPointIndex;

                    indices.Add(i0);
                    indices.Add(i1);
                    indices.Add(i2);

                    indices.Add(i0);
                    indices.Add(i2);
                    indices.Add(i3);
                }
            }

            mesh.Positions = positions;
            mesh.Normals = normals;
            mesh.TriangleIndices = indices;
            mesh.PreDefinedVertexCount = Math.Max(positions.Count, 4096);
            mesh.PreDefinedIndexCount = Math.Max(indices.Count, 8192);
            return mesh;
        }

        private static double GetDisplayCenterY(IReadOnlyList<ProfileCloudPoint> points)
        {
            if (points.Count == 0)
            {
                return 0d;
            }

            var minY = points[0].Y;
            var maxY = points[0].Y;

            for (var index = 1; index < points.Count; index++)
            {
                var y = points[index].Y;
                if (y < minY)
                {
                    minY = y;
                }

                if (y > maxY)
                {
                    maxY = y;
                }
            }

            return (minY + maxY) * 0.5d;
        }

        private static WpfPhongMaterial CreateSurfaceMaterial()
        {
            return new WpfPhongMaterial
            {
                AmbientColor = new HelixToolkit.Maths.Color4(18f / 255f, 72f / 255f, 110f / 255f, 1f),
                DiffuseColor = new HelixToolkit.Maths.Color4(46f / 255f, 170f / 255f, 255f / 255f, 220f / 255f),
                EmissiveColor = new HelixToolkit.Maths.Color4(8f / 255f, 24f / 255f, 36f / 255f, 1f),
                SpecularColor = new HelixToolkit.Maths.Color4(1f, 1f, 1f, 1f),
                SpecularShininess = 80f
            };
        }

        private static IReadOnlyList<ProfileCloudPoint> Downsample(IReadOnlyList<ProfileCloudPoint> profileSlice)
        {
            if (profileSlice.Count <= SliceStride)
            {
                return profileSlice.ToArray();
            }

            var reduced = new List<ProfileCloudPoint>((profileSlice.Count + SliceStride - 1) / SliceStride);
            for (var index = 0; index < profileSlice.Count; index += SliceStride)
            {
                reduced.Add(profileSlice[index]);
            }

            return reduced;
        }

        [RelayCommand]
        private void ToggleDisplayMode()
        {
            IsSurfaceMode = !IsSurfaceMode;
            ServiceStatus = IsSurfaceMode
                ? "当前显示：空心圆柱曲面"
                : "当前显示：合并点云";
        }

        [RelayCommand]
        private static void Exit()
        {
            App.Current.Shutdown();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _lmiProfileService.OnProfileCloudDataReceived -= OnProfileCloudDataReceived;

            if (_lmiProfileService is IDisposable disposableService)
            {
                disposableService.Dispose();
            }

            if (EffectsManager is IDisposable disposableEffectsManager)
            {
                disposableEffectsManager.Dispose();
            }
        }
    }
}
