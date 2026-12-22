using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZmotionProject.Entity
{
    public class LimitHomeConfig
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]//数据库是自增才配自增 
        public int id { get; set; }
        /// <summary>
        /// 轴号
        /// </summary>
        public int axisNum { get; set; }
        // <summary>
        /// 脉冲数
        /// </summary>
        public int pulseNum { get; set; }
        /// <summary>
        /// 正限位IO
        /// </summary>
        public int forwardLimitIo { get; set; }
        /// <summary>
        /// 负限位IO
        /// </summary>
        public int negativeLimitIo { get; set; }
        /// <summary>
        /// 原点IO
        /// </summary>
        public int homeIo { get; set; }
        /// <summary>
        /// 轴类型
        /// </summary>
        public int axisType { get; set; }
        /// <summary>
        /// 正限位IO是否反向
        /// </summary>
        public bool forwardReversed { get; set; }
        /// <summary>
        /// 负限位IO是否反向
        /// </summary>
        public bool negativeReversed { get; set; }
        /// <summary>
        /// 原点IO是否反向
        /// </summary>
        public bool homeReversed { get; set; }
    }
}
