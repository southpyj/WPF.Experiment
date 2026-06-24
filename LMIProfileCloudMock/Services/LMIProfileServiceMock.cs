using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LMIProfileCloudMock.Data;
using LMIProfileCloudMock.Shapes;

namespace LMIProfileCloudMock
{
    /// <summary>
    /// ILMIProfileService 的一个 mock 实现：在 Y 方向上以恒定速度推进形状，
    /// 并以指定时间间隔持续输出当前 Y 位置的点云帧。
    /// </summary>
    public class LMIProfileServiceMock : ILMIProfileService, IDisposable
    {
        private readonly Timer _timer;
        private readonly IProfileShape _shape;
        private readonly int _intervalMs;
        private readonly double _speed; // units per second
        private readonly DateTime _start;
        private int _isRunning;

        public event EventHandler<List<ProfileCloudPoint>>? OnProfileCloudDataReceived;

        public LMIProfileServiceMock(IProfileShape? shape = null, int intervalMs = 10, double speed = 0.02)
        {
            _shape = shape ?? new ConeShape();
            _intervalMs = Math.Max(1, intervalMs);
            _speed = speed;
            _start = DateTime.UtcNow;
            _timer = new Timer(Tick, null, 0, _intervalMs);
        }

        private void Tick(object? state)
        {
            // 防止重入
            if (Interlocked.Exchange(ref _isRunning, 1) == 1) return;
            try
            {
                var elapsed = (DateTime.UtcNow - _start).TotalSeconds;
                var yPosition = _speed * elapsed;

                var sampled = _shape.Sample(yPosition, xSamples: 144, zSamples: 32);
                var list = sampled.ToList();

                OnProfileCloudDataReceived?.Invoke(this, list);
            }
            catch
            {
                // 忽略生成异常，继续工作
            }
            finally
            {
                Interlocked.Exchange(ref _isRunning, 0);
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
