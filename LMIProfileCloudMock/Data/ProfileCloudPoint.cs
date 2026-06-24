using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LMIProfileCloudMock.Data
{
    /// <summary>
    /// 单点的剖面/点云表示（已扩展为包含 Y 以支持物体沿 Y 轴移动的模拟）
    /// </summary>
    public class ProfileCloudPoint
    {
        public double X { get; set; }

        // 新增 Y 轴坐标，用于表示同一帧中点在 Y 方向的位置或用于携带物体中心的 Y 信息
        public double Y { get; set; }

        public double Z { get; set; }

        public byte Intensity { get; set; }
    }
}
