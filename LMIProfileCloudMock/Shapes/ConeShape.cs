using System;
using System.Collections.Generic;
using LMIProfileCloudMock.Data;

namespace LMIProfileCloudMock.Shapes
{
    /// <summary>
    /// 模拟多个不同角度传感器拍摄后合并得到的锥形点云。
    /// 每一帧都会在当前 Y 位置生成完整圆周轮廓，半径沿 Y 轴线性变化。
    /// </summary>
    public class ConeShape : IProfileShape
    {
        public double CenterX { get; }
        public double CenterZ { get; }
        public double BaseRadius { get; }
        public double TipRadius { get; }
        public double Height { get; }
        public int SensorCount { get; }

        public ConeShape(
            double centerX = 0.0,
            double centerZ = 0.0,
            double baseRadius = 0.07,
            double tipRadius = 0.012,
            double height = 0.1,
            int sensorCount = 4)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            BaseRadius = baseRadius;
            TipRadius = Math.Max(0.0, Math.Min(baseRadius, tipRadius));
            Height = Math.Max(0.01, height);
            SensorCount = Math.Max(1, sensorCount);
        }

        public IEnumerable<ProfileCloudPoint> Sample(double yPosition, int xSamples = 128, int zSamples = 32)
        {
            var circumferenceSamples = Math.Max(xSamples, SensorCount * 16);
            var phase = NormalizePhase(yPosition);
            var radius = BaseRadius + (TipRadius - BaseRadius) * phase;

            for (int sensorIndex = 0; sensorIndex < SensorCount; sensorIndex++)
            {
                var sensorBaseAngle = sensorIndex * (Math.PI * 2.0 / SensorCount);
                var start = sensorIndex * circumferenceSamples / SensorCount;
                var end = (sensorIndex + 1) * circumferenceSamples / SensorCount;

                for (int sampleIndex = start; sampleIndex < end; sampleIndex++)
                {
                    var t = (double)sampleIndex / circumferenceSamples;
                    var angle = t * Math.PI * 2.0;

                    yield return new ProfileCloudPoint
                    {
                        X = CenterX + radius * Math.Cos(angle),
                        Y = yPosition,
                        Z = CenterZ + radius * Math.Sin(angle),
                        Intensity = GetSensorIntensity(angle, sensorBaseAngle, phase)
                    };
                }
            }
        }

        private double NormalizePhase(double yPosition)
        {
            var phase = yPosition % Height;
            if (phase < 0)
            {
                phase += Height;
            }

            return phase / Height;
        }

        private static byte GetSensorIntensity(double pointAngle, double sensorAngle, double phase)
        {
            var delta = Math.Abs(NormalizeAngle(pointAngle - sensorAngle));
            var sensorContribution = Math.Max(0.25, Math.Cos(delta) * 0.5 + 0.5);
            var taperContribution = 0.7 + (1.0 - phase) * 0.3;
            return (byte)Math.Round(72 + sensorContribution * taperContribution * 183);
        }

        private static double NormalizeAngle(double angle)
        {
            while (angle > Math.PI)
            {
                angle -= Math.PI * 2.0;
            }

            while (angle < -Math.PI)
            {
                angle += Math.PI * 2.0;
            }

            return angle;
        }
    }
}
