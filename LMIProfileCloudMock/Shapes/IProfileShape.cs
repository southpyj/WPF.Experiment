using System.Collections.Generic;
using LMIProfileCloudMock.Data;

namespace LMIProfileCloudMock.Shapes
{
    /// <summary>
    /// 抽象的轮廓/点云形状，支持在给定 Y 位置生成当前帧的点云。
    /// 可用于模拟单传感器剖面，也可用于模拟多角度传感器合并后的完整轮廓帧。
    /// </summary>
    public interface IProfileShape
    {
        IEnumerable<ProfileCloudPoint> Sample(double yPosition, int xSamples = 128, int zSamples = 32);
    }
}
