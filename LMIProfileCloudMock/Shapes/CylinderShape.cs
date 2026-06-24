using System;
using System.Collections.Generic;
using LMIProfileCloudMock.Data;

namespace LMIProfileCloudMock.Shapes
{
    /// <summary>
    /// 模拟多个不同角度传感器拍摄后合并得到的柱体点云。
    /// 每一帧都会在当前 Y 位置生成完整圆周轮廓，因此沿 Y 轴累积后会形成完整柱体。
    /// </summary>
    public class CylinderShape : IProfileShape
    {
        public double CenterX { get; }
        public double CenterZ { get; }
        public double Radius { get; }
        public int SensorCount { get; }

        public CylinderShape(double centerX = 0.0, double centerZ = 0.0, double radius = 0.06, int sensorCount = 4)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            Radius = radius;
            SensorCount = Math.Max(1, sensorCount);
        }

        public IEnumerable<ProfileCloudPoint> Sample(double yPosition, int xSamples = 128, int zSamples = 32)
        {
            var circumferenceSamples = Math.Max(xSamples, SensorCount * 16);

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
                        X = CenterX + Radius * Math.Cos(angle),
                        Y = yPosition,
                        Z = CenterZ + Radius * Math.Sin(angle),
                        Intensity = GetSensorIntensity(angle, sensorBaseAngle)
                    };
                }
            }
        }

        private static byte GetSensorIntensity(double pointAngle, double sensorAngle)
        {
            var delta = Math.Abs(NormalizeAngle(pointAngle - sensorAngle));
            var normalized = Math.Max(0.25, Math.Cos(delta) * 0.5 + 0.5);
            return (byte)Math.Round(96 + normalized * 159);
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
