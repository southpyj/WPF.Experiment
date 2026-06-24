using System;
using System.Collections.Generic;
using LMIProfileCloudMock.Data;

namespace LMIProfileCloudMock.Shapes
{
    /// <summary>
    /// 简单立方体（轴对齐），用于生成当前 Y 位置下的矩形轮廓帧。
    /// 该实现保留了早期的矩形轮廓模拟能力，可作为非柱体测试数据源。
    /// </summary>
    public class CubeShape : IProfileShape
    {
        public double CenterX { get; }
        public double CenterZ { get; }
        public double SizeX { get; }
        public double SizeY { get; }
        public double SizeZ { get; }

        public CubeShape(double centerX = 0.0, double centerZ = 0.0, double sizeX = 0.02, double sizeY = 0.02, double sizeZ = 0.02)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
        }

        public IEnumerable<ProfileCloudPoint> Sample(double yPosition, int xSamples = 128, int zSamples = 32)
        {
            var halfX = SizeX / 2.0;
            var halfZ = SizeZ / 2.0;
            var xMin = CenterX - halfX;
            var xMax = CenterX + halfX;
            var zMin = CenterZ - halfZ;
            var zMax = CenterZ + halfZ;

            if (xSamples <= 0) xSamples = 1;
            if (zSamples <= 0) zSamples = 1;

            for (int i = 0; i < xSamples; i++)
            {
                var x = xMin + (xMax - xMin) * (xSamples == 1 ? 0.5 : (double)i / (xSamples - 1));
                yield return new ProfileCloudPoint
                {
                    X = x,
                    Y = yPosition,
                    Z = zMin,
                    Intensity = 255
                };

                if (zSamples > 1)
                {
                    yield return new ProfileCloudPoint
                    {
                        X = x,
                        Y = yPosition,
                        Z = zMax,
                        Intensity = 255
                    };
                }
            }

            if (zSamples <= 2 || xSamples <= 1)
            {
                yield break;
            }

            for (int j = 1; j < zSamples - 1; j++)
            {
                var z = zMin + (zMax - zMin) * (double)j / (zSamples - 1);

                yield return new ProfileCloudPoint
                {
                    X = xMin,
                    Y = yPosition,
                    Z = z,
                    Intensity = 255
                };

                yield return new ProfileCloudPoint
                {
                    X = xMax,
                    Y = yPosition,
                    Z = z,
                    Intensity = 255
                };
            }
        }
    }
}
