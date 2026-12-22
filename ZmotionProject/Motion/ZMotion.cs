using SqlSugar;
using Sunny.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.DataVisualization.Charting;
using ZmotionProject.Entity;
using ZmotionProject.Help;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace ZmotionProject.Motion
{
    public class ZMotion : BaseMotion
    {
        //AppDomain.CurrentDomain.BaseDirectory 获取当前程序目录
        public static string filePath = AppDomain.CurrentDomain.BaseDirectory+ "errorMessage.txt";

        /// <summary>
        /// 错误码和返回信息
        /// </summary>
        public static Dictionary<int, string> errorKey = new Dictionary<int, string>();
        /// <summary>
        /// 构造函数
        /// </summary>
        public ZMotion()
        {
            if(!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到当前文件文件"+ filePath);
            }

           string[] errorInfo = File.ReadAllLines(filePath);

            if(errorInfo == null || errorInfo.Length == 0)
            {
                throw new FileNotFoundException("找不到当前文件文件" + filePath);
            }

            foreach (string item in errorInfo)
            {
                if(string.IsNullOrEmpty(item))
                {
                    continue;
                }

                //截取key 状态码
                if(!int.TryParse(item.Substring(0, item.IndexOf(' ')),out int key))
                {
                    Debug.WriteLine("请检查确认错误码是否正确:" + item);
                    continue;
                }
                if(errorKey.ContainsKey(key))
                {
                    Debug.WriteLine("请检查确认错误码是否正确或存在重复:" + item);
                    continue;
                }
                //截取返回的报错信息 具体内容
                string message = item.Substring(item.IndexOf(' '));

                errorKey.Add(key, message);
            }
            Debug.WriteLine("初始化成功！！");
        }

        public ApiResult<bool> ErrorHandler(int errorCode)
        { 
            if(errorCode == 0)
            {
                return ApiResult<bool>.creatSuccess();
            }
            else if(errorCode >=5501 && errorCode <= 5599)
            {
                // 5501~5599全是PLC文件编译错误，不用逐个查表，直接归为一类描述
                // \r\n = 换行符
                return ApiResult<bool>.creatFail("PC端 PLC文件编译的错误\r\n");
            }
            else if(errorKey.ContainsKey(errorCode))
            {
                return ApiResult<bool>.creatFail(errorKey[errorCode]);
            }
            else
            {
                return ApiResult<bool>.creatFail("未知错误");
            }
        }


        public override ApiResult<List<string>> GetIp()
        {
            StringBuilder ipaddrlist = new StringBuilder(1024);
            int result = zmcaux.ZAux_SearchEthlist(ipaddrlist, 1024, 3000);
            if (result != 0)
            {
                return ApiResult<List<string>>.creatFail("搜索控制器失败，错误码：" + result);
            }

            var ips = ipaddrlist.ToString()
                .Split(new[] { ' ', ',', ';', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(s => IPAddress.TryParse(s, out IPAddress parsed) && parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Distinct()
                .ToList();

            if (ips.Count == 0)
            {
                return ApiResult<List<string>>.creatFail("未搜索到控制器IP，请检查网线、IP网段和防火墙设置");
            }

            return ApiResult<List<string>>.creatSuccess(ips);
        }

        public override ApiResult<bool> ConnectCard(string ip)
        {
            if (string.IsNullOrEmpty(ip))
            {
                return ApiResult<bool>.creatFail("请选择IP");
            }

            int result = zmcaux.ZAux_OpenEth(ip, out g_handle);
            if (result != 0)
            {
                return ErrorHandler(result);
            }

            if (g_handle == IntPtr.Zero)
            {
                return ApiResult<bool>.creatFail("连接轴卡失败，返回句柄为空");
            }

            isOpen = true;
            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> ContinousMovement(int axis, int dir, string mode)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            LimitHomeConfig limitConfig = SqlHelp.GetInstance().Queryable<LimitHomeConfig>().Where(x => x.axisNum == axis).First();

            int[] errorCode = new int[]{zmcaux.ZAux_Direct_SetAtype(g_handle, axis,limitConfig.axisType),
                zmcaux.ZAux_Direct_SetUnits(g_handle, axis, limitConfig.pulseNum),
                zmcaux.ZAux_Direct_SetLspeed(g_handle, axis, config.TextBox_lspeed),
                zmcaux.ZAux_Direct_SetSpeed(g_handle, axis, config.TextBox_speed),
                zmcaux.ZAux_Direct_SetAccel(g_handle, axis, config.TextBox_accel),
                zmcaux.ZAux_Direct_SetDecel(g_handle, axis, config.TextBox_decel),
                zmcaux.ZAux_Direct_SetSramp(g_handle, axis, config.TextBox_sramp),
                zmcaux.ZAux_Direct_SetFastDec(g_handle, axis, config.TextBox_fast),
                zmcaux.ZAux_Direct_Single_Vmove(g_handle, axis, dir)
        };
            int result = errorCode.FirstOrDefault(x => x != 0);
            if (result != 0)
            {
                return ApiResult<bool>.creatFail("持续运动错误!!");
            }

            return ApiResult<bool>.creatSuccess();

        }

        public override ApiResult<bool> Stop(int nAxis)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            int result = zmcaux.ZAux_Direct_Single_Cancel(g_handle, nAxis, 2);
            return result == 0 ? ApiResult<bool>.creatSuccess() : ApiResult<bool>.creatFail("停止失败");
        }



        public override ApiResult<bool> EmerengencyStop()
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }
            int result = zmcaux.ZAux_Direct_Rapidstop(g_handle, 2);
            return result == 0 ? ApiResult<bool>.creatSuccess() : ApiResult<bool>.creatFail("停止失败");

        }

        public override void GetInput(int NumIo, out bool on_off)
        {
            on_off = false;
            uint result = 0;
            if (!isOpen)
            {
                return;
            }
            int resultCode = zmcaux.ZAux_Direct_GetIn(g_handle, NumIo, ref result);
            if (resultCode == 0)// 返回0 = 读取成功
            {
                //左边赋值，右边判断
                on_off = result == 1;// 读到1 → true(有信号)；读到0 → false(无信号)
            }
        }

        public override void SetOutput(int NumIo, uint on_off)
        {
            if (!isOpen)
            {
                return;
            }
            //设置输出
            int resultCode = zmcaux.ZAux_Direct_SetOp(g_handle, NumIo, on_off);
            if (resultCode == 0)// 返回0 = 读取成功
            {
                return ;
            }
            //写入日志
        }

        public override void GetOutput(int NumIo,out bool on_off)
        {
            on_off = false;
            uint result = 0;
            if (!isOpen)
            {
                return;
            }
            //设置输出
            int resultCode = zmcaux.ZAux_Direct_GetOp(g_handle, NumIo,ref result);
            if (resultCode == 0)// 返回0 = 读取成功
            {
                on_off = result == 1;
            }

        }

        public override void SetLimit()
        {
            if (!isOpen)
            {
                return;
            }
            List<int> list = new List<int>();
            //先从数据库获取对应的限位信息
            List<LimitHomeConfig> configs= SqlHelp.GetInstance().Queryable<LimitHomeConfig>().ToList();
            //用轴号分组，来确保轴号唯一
            if(configs.GroupBy(x=>x.axisNum).Any(x=>x.Count()>1))
            {
                Debug.WriteLine("轴号重复！！");
                return;
            }
            //遍历数据赋值
            foreach(var item in configs)
            {
                //反转
                list.Add(zmcaux.ZAux_Direct_SetInvertIn(g_handle, item.forwardLimitIo, item.forwardReversed ? 1 : 0));
                list.Add(zmcaux.ZAux_Direct_SetInvertIn(g_handle, item.negativeLimitIo, item.negativeReversed?1:0));
                list.Add(zmcaux.ZAux_Direct_SetInvertIn(g_handle, item.homeIo, item.homeReversed? 1 : 0));


                list.Add(zmcaux.ZAux_Direct_SetDatumIn(g_handle, item.axisNum, item.homeIo));//原点in(0)
                                                                                             //zmcaux.ZAux_Direct_SetAlmIn(g_handle, 0, 1);          //伺服报警in(1)
                list.Add(zmcaux.ZAux_Direct_SetFwdIn(g_handle, item.axisNum, item.forwardLimitIo));          //正限位in(2)
                list.Add(zmcaux.ZAux_Direct_SetRevIn(g_handle, item.axisNum, item.negativeLimitIo));          //负限位in(3)
            }
            int result = list.Where(x=>x!=0).FirstOrDefault();
            if(result !=0)
            {
                Debug.WriteLine("设置限位错误!!");
                return;
            }
        }

        public override ApiResult<bool> SingleAxisMove(int axis, float distanse,string mode)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            LimitHomeConfig limitConfig = SqlHelp.GetInstance().Queryable<LimitHomeConfig>().Where(x => x.axisNum == axis).First();

            int[] errorCode = new int[]{zmcaux.ZAux_Direct_SetAtype(g_handle, axis,limitConfig.axisType),
                zmcaux.ZAux_Direct_SetUnits(g_handle, axis, limitConfig.pulseNum),
                zmcaux.ZAux_Direct_SetLspeed(g_handle, axis, config.TextBox_lspeed),
                zmcaux.ZAux_Direct_SetSpeed(g_handle, axis, config.TextBox_speed),
                zmcaux.ZAux_Direct_SetAccel(g_handle, axis, config.TextBox_accel),
                zmcaux.ZAux_Direct_SetDecel(g_handle, axis, config.TextBox_decel),
                zmcaux.ZAux_Direct_SetSramp(g_handle, axis, config.TextBox_sramp),
                zmcaux.ZAux_Direct_SetFastDec(g_handle, axis, config.TextBox_fast),
                zmcaux.ZAux_Direct_Single_Move(g_handle, axis, distanse)
        };
            int result = errorCode.FirstOrDefault(x => x != 0);
            if (result != 0)
            {
                return ApiResult<bool>.creatFail("持续运动错误!!");
            }

            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> SingleAxisMoveABS(int axis, float distanse, string mode)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            LimitHomeConfig limitConfig = SqlHelp.GetInstance().Queryable<LimitHomeConfig>().Where(x => x.axisNum == axis).First();

            int[] errorCode = new int[]{zmcaux.ZAux_Direct_SetAtype(g_handle, axis,limitConfig.axisType),
                zmcaux.ZAux_Direct_SetUnits(g_handle, axis, limitConfig.pulseNum),
                zmcaux.ZAux_Direct_SetLspeed(g_handle, axis, config.TextBox_lspeed),
                zmcaux.ZAux_Direct_SetSpeed(g_handle, axis, config.TextBox_speed),
                zmcaux.ZAux_Direct_SetAccel(g_handle, axis, config.TextBox_accel),
                zmcaux.ZAux_Direct_SetDecel(g_handle, axis, config.TextBox_decel),
                zmcaux.ZAux_Direct_SetSramp(g_handle, axis, config.TextBox_sramp),
                zmcaux.ZAux_Direct_SetFastDec(g_handle, axis, config.TextBox_fast),
                zmcaux.ZAux_Direct_Single_MoveAbs(g_handle, axis, distanse)
        };
            int result = errorCode.FirstOrDefault(x => x != 0);
            if (result != 0)
            {
                return ApiResult<bool>.creatFail("持续运动错误!!");
            }

            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> BackTOZero(int[] axisList, int speedmode,string mode)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }
            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            
            List<int> axisListCode = new List<int>();

            foreach (var item in axisList)
            {
                LimitHomeConfig limitConfig = SqlHelp.GetInstance().Queryable<LimitHomeConfig>().Where(x => x.axisNum == item).First();
                //设置轴参数
                axisListCode.Add(zmcaux.ZAux_Direct_SetAtype(g_handle, item, limitConfig.axisType));        //可以用于Z相回零
                axisListCode.Add(zmcaux.ZAux_Direct_SetUnits(g_handle, item, limitConfig.pulseNum));
                axisListCode.Add(zmcaux.ZAux_Direct_SetLspeed(g_handle, item, config.TextBox_lspeed));
                axisListCode.Add(zmcaux.ZAux_Direct_SetSpeed(g_handle, item, config.TextBox_speed));
                axisListCode.Add(zmcaux.ZAux_Direct_SetAccel(g_handle, item, config.TextBox_accel));
                axisListCode.Add(zmcaux.ZAux_Direct_SetDecel(g_handle, item, config.TextBox_decel));
                axisListCode.Add(zmcaux.ZAux_Direct_SetCreep(g_handle, item, config.TextBox_speed));
                axisListCode.Add(zmcaux.ZAux_Direct_Single_Datum(g_handle, item, speedmode));
            }
            int result = axisListCode.Where(x=>x != 0).FirstOrDefault();
            if(result != 0)
            {
                return ErrorHandler(result);
            }

            return ApiResult<bool>.creatSuccess();

        }

        public override ApiResult<bool> StraightLine(int[] axisList, string mode, float[] distanse)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            //设置控制器运动的缺省轴号
            zmcaux.ZAux_Direct_Base(g_handle, axisList.Length, axisList); //选择运动轴列表

            //插补运动使用的是主轴参数，及BASE的第一个轴
            zmcaux.ZAux_Direct_SetSpeed(g_handle, axisList[0], config.TextBox_speed);
            zmcaux.ZAux_Direct_SetAccel(g_handle, axisList[0], config.TextBox_accel);
            zmcaux.ZAux_Direct_SetDecel(g_handle, axisList[0], config.TextBox_decel);
            zmcaux.ZAux_Direct_MoveAbs(g_handle, axisList.Length, axisList,distanse);

            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> Circular(int[] axisList, string mode, float[] midlist, float[] distanse)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();
            zmcaux.ZAux_Direct_Base(g_handle, axisList.Length, axisList); //选择运动轴列表

            //插补运动使用的是主轴参数，及BASE的第一个轴
            zmcaux.ZAux_Direct_SetSpeed(g_handle, axisList[0], config.TextBox_speed);
            zmcaux.ZAux_Direct_SetAccel(g_handle, axisList[0], config.TextBox_accel);
            zmcaux.ZAux_Direct_SetDecel(g_handle, axisList[0], config.TextBox_decel);
            //三点圆弧：当前位置(起点) → 中间点(midlist) → 终点(distanse)
            zmcaux.ZAux_Direct_MoveCirc2Abs(g_handle, axisList.Length, axisList,midlist[0], midlist[1], distanse[0], distanse[1]);

            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> CircularCenter(int[] axisList, string mode, float[] startlist, float[] centerlist, float[] distance)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }
            SpeedConfigEntity config = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().Where(x => x.mode == mode).First();

            if(config == null)
            {
                return ApiResult<bool>.creatFail("请先设置运动参数");
            }

            zmcaux.ZAux_Direct_Base(g_handle, axisList.Length, axisList);
            zmcaux.ZAux_Direct_SetSpeed(g_handle, axisList[0], config.TextBox_speed);
            zmcaux.ZAux_Direct_SetAccel(g_handle, axisList[0], config.TextBox_accel);
            zmcaux.ZAux_Direct_SetDecel(g_handle, axisList[0], config.TextBox_decel);

            zmcaux.ZAux_Direct_MoveCirc(g_handle, axisList.Length, axisList, startlist[0], startlist[1], centerlist[0], centerlist[1], 1);

            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<int> GetAxisStatus(int axis)
        {
            if (!isOpen)
            {
                return ApiResult<int>.creatFail("请先连接轴卡");
            }
            int status = 0;// 用来接收状态码
            //读轴状态
            int result = zmcaux.ZAux_Direct_GetAxisStatus(g_handle, axis,ref status);
            if (result != 0)
            {
                return ApiResult<int>.creatFail(ErrorHandler(result).message);
            }
            // 读成功：把状态码装进成功结果返回
            return ApiResult<int>.creatSuccess(status);
        }

        public override ApiResult<bool> ClearAxisStatus(int axis)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            int result =zmcaux.ZAux_BusCmd_DriveClear(g_handle, (uint)axis, 0);
            if (result != 0)
            {
                return ApiResult<bool>.creatFail(ErrorHandler(result).message);
            }
            return ApiResult<bool>.creatSuccess();
        }

        public override ApiResult<bool> GetaxisEnable(int axis)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }
            int on_off = 0; //1 = 使能，0 = 未使能
            int result =  zmcaux.ZAux_Direct_GetAxisEnable(g_handle, axis, ref on_off);
            if (result != 0)
            {
                return ErrorHandler(result);
            }
            //返回轴使能状态
            return ApiResult<bool>.creatSuccess(on_off == 1);//int转bool —— on_off==1成立就是true，否则false
        }

        public override ApiResult<bool> SetaxisEnable(int axis,bool on_off)
        {
            if (!isOpen)
            {
                return ApiResult<bool>.creatFail("请先连接轴卡");
            }

            int result = zmcaux.ZAux_Direct_SetAxisEnable(g_handle, axis, on_off?1:0);
            if (result != 0)
            {
                return ErrorHandler(result);
            }
            //返回轴使能状态
            return ApiResult<bool>.creatSuccess();
        }
    }
}
