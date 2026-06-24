using LMIProfileCloudMock.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LMIProfileCloudMock
{
    public interface ILMIProfileService
    {
        /// <summary>
        /// 获取实时点云数据
        /// </summary>
        /// <returns></returns>
        public event EventHandler<List<ProfileCloudPoint>>? OnProfileCloudDataReceived;
    }
}
