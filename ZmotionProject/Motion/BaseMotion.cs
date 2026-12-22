using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZmotionProject.Entity;

namespace ZmotionProject.Motion
{
    /// <summary>
    /// 运动控制的基类
    /// </summary>
    public abstract class BaseMotion
    {
        /// <summary>
        /// 句柄
        /// </summary>
        public IntPtr g_handle;

        /// <summary>
        /// 是否打开
        /// </summary>
        public bool isOpen = false;

        /// <summary>
        /// 查询ip地址
        /// </summary>
        /// <returns></returns>
        public abstract ApiResult<List<string>> GetIp();

        /// <summary>
        /// 连接轴卡
        /// </summary>
        /// <param name="ip"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> ConnectCard(string ip);

        /// <summary>
        /// 轴卡连续运动
        /// </summary>
        /// <param name="axis">轴卡</param>
        /// <param name="dir">方向</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        public abstract ApiResult<bool> ContinousMovement(int axis, int dir, string mode);

        /// <summary>
        /// 轴停止
        /// </summary>
        /// <param name="nAxis"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> Stop(int nAxis);

        /// <summary>
        /// 急停
        /// </summary>
        /// <returns></returns>
        public abstract ApiResult<bool> EmerengencyStop();

        /// <summary>
        /// 获取输入
        /// </summary>
        /// <param name="NumIo">Io编码</param>
        /// <param name="on_off">开关</param>
        public abstract void GetInput(int NumIo, out bool on_off);

        /// <summary>
        /// 设置输出
        /// </summary>
        /// <param name="NumIo"></param>
        /// <param name="on_off">0关闭 1开启</param>
        public abstract void SetOutput(int NumIo, uint on_off);


        /// <summary>
        /// 获取输出
        /// </summary>
        /// <param name="NumIo"></param>
        /// <param name="on_off"></param>
        public abstract void GetOutput(int NumIo, out bool on_off);


        /// <summary>
        /// 设置限位信息
        /// </summary>
        /// <param name="NumIo"></param>
        /// <param name="on_off"></param>
        public abstract void SetLimit();


        /// <summary>
        /// 单轴相对运动
        /// </summary>
        /// <param name="axis">轴号</param>
        /// <param name="distanse">距离</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        public abstract ApiResult<bool> SingleAxisMove(int axis, float distanse, string mode);


        /// <summary>
        /// 单轴绝对运动
        /// </summary>
        /// <returns></returns>
        public abstract ApiResult<bool> SingleAxisMoveABS(int axis, float distanse, string mode);


        /// <summary>
        /// 单轴回零
        /// </summary>
        /// <param name="axis"></param>
        /// <param name="mode"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> BackTOZero(int[] axisList, int speedmode, string mode);



        /// <summary>
        /// 直线插补
        /// </summary>
        /// <param name="axisList"></param>
        /// <param name="mode"></param>
        /// <param name="distanse"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> StraightLine(int[] axisList,string mode, float[] distanse);


        /// <summary>
        /// 圆弧插补
        /// </summary>
        /// <param name="axisList"></param>
        /// <param name="mode"></param>
        /// <param name="midlist"></param>
        /// <param name="distanse"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> Circular(int[] axisList, string mode, float[] midlist, float[] distanse);

        /// <summary>
        /// 圆心插补
        /// </summary>
        /// <param name="axisList">轴列表</param>
        /// <param name="mode">慢速</param>
        /// <param name="startlist">起点</param>
        /// <param name="centerlist">中心</param>
        /// <param name="distance">终点</param>
        /// <returns></returns>
        public abstract ApiResult<bool> CircularCenter(int[] axisList, string mode, float[] startlist, float[] centerlist, float[] distance);



        /// <summary>
        /// 获取轴状态
        /// </summary>
        /// <param name="axis">轴号</param>
        /// <returns></returns>
        public abstract ApiResult<int> GetAxisStatus(int axis);

        /// <summary>
        /// 清除轴状态
        /// </summary>
        /// <param name="axis"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> ClearAxisStatus(int axis);

        /// <summary>
        /// 获取轴使能
        /// </summary>
        /// <param name="axis"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> GetaxisEnable(int axis);


        /// <summary>
        /// 设置轴使能
        /// </summary>
        /// <param name="axis"></param>
        /// <returns></returns>
        public abstract ApiResult<bool> SetaxisEnable(int axis, bool on_off);
    }
}
