using Sunny.UI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZmotionProject.Entity;
using ZmotionProject.Help;
using ZmotionProject.Motion;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace ZmotionProject
{
    public partial class Form1 : Form
    {
        public BaseMotion motion;

        private static readonly Dictionary<int, string> axisStatusMessages = new Dictionary<int, string>()
        {
             { 2, "随动误差超限告警" },
             { 4, "与远程轴通讯出错" },
             { 8, "远程驱动器报错" },
             { 16, "正向硬限位" },
             { 32, "反向硬限位" },
             { 64, "找原点中" },
             { 128, "HOLD速度保持信号输入" },
             { 256, "随动误差超限出错" },
             { 512, "超过正向软限位" },
             { 1024, "超过负向软限位" },
             { 2048, "CANCEL执行中" },
             { 4096, "脉冲频率超过MAX_SPEED限制，请降低速度或检查MAX_SPEED" },
             { 16384, "机械手指令坐标错误" },
             { 262144, "电源异常" },
             { 1048576, "轴速度保护" },
             { 2097152, "运动中触发特殊运动指令失败" },
             { 4194304, "告警信号输入" },
             { 8388608, "轴进入了暂停状态" }
        };

        public Form1()
        {
            InitializeComponent();
            this.AutoScaleMode = AutoScaleMode.None;


            //读取运动参数设置
            InitParmMotionConfig();
            //读取限位原点参数设置
            InitLimitHomeConfig();

            //初始化轴轴编号
            axisMap.Add("y", Convert.ToInt32(this.uiTextBox30.Text));
            axisMap.Add("x", Convert.ToInt32(this.uiTextBox19.Text));
            axisMap.Add("z", Convert.ToInt32(this.uiTextBox57.Text));

            //初始化图表参数
            InitChar();

            #region 检索ip地址
            motion = new ZMotion();
            ApiResult<List<string>> result = motion.GetIp();
            if (!result.isSuccess)
            {
                this.ShowWarningTip(result.message);
                return;
            }

            //赋值给下拉框
            cmbIp.DataSource = result.data;
            cmbIp.SelectedIndex = 0;//0 为默认选中项,-1为不选中
            #endregion




        }

        private void InitChar()
        {
            //初始化图表 拿到绘图区
            var area = chartXy.ChartAreas[0];// 获取图表第一个绘图区域
            area.AxisX.Title = "X轴位置";
            area.AxisY.Title = "Y轴位置";

            area.AxisX.LabelStyle.Format = "0.##";
            area.AxisY.LabelStyle.Format = "0.##";

            //使用灰色网格线
            area.AxisX.MajorGrid.LineColor = Color.LightGray;
            area.AxisY.MajorGrid.LineColor = Color.LightGray;

            //清除之前的一个数据
            chartXy.Series["Trajectory"].Points.Clear();// 清空轨迹系列里旧的坐标点
            chartXy.Series["Trajectory"].IsVisibleInLegend = false;// Trajectory 的曲线，不在图例里面显示它的名字
        }


        public void refreshAxisStatus()
        {
            int[] axislist = new int[] {2,3,4};
            //创建一个textbox数组 里面是对应轴状态的文本框
            UITextBox[] textBoxes = new UITextBox[] { uiTextBox1, uiTextBox4, uiTextBox6 };
            //创建一个label数组 轴的中文状态
            UILabel[] labels = new UILabel[] { uiLabel2, uiLabel5, uiLabel8 };

            for (int i = 0; i < axislist.Length; i++)
            {
                //获取轴状态码
                ApiResult<int> result= motion.GetAxisStatus(axislist[i]);
                labels[i].ForeColor = Color.Black;
                //获取失败显示错误信息
                if (!result.isSuccess)
                {
                    textBoxes[i].Text ="读取失败";
                    labels[i].Text = "读取错误："+result.message;
                    labels[i].BackColor = Color.LightCoral;
                    continue;
                }
                //显示状态
                int status = result.data;
                textBoxes[i].Text = status.ToString();// 显示原始数字
                //获取中文说明
                labels[i].Text = GetAxisStatusMessage(status);

                if (status == 0)
                {
                    labels[i].BackColor = Color.LightGreen;
                }
                else
                {
                    labels[i].BackColor = Color.Orange;
                }
            }
        }
        /// <summary>
        /// 获取轴状态信息
        /// </summary>
        /// <param name="status"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private string GetAxisStatusMessage(int status)
        {
            if (status == 0)
            {
                return "正常";
            }
            //中文说明
            List<string> message = new List<string>();
            //记录当前状态
            int remaining = status;
            //遍历字典
            foreach (KeyValuePair<int,string> item in axisStatusMessages)
            {
                if((status & item.Key) != 0)
                {
                    //添加中文说明
                    message.Add(item.Value);
                    remaining = remaining - item.Key;
                }
            }

            if (remaining != 0)
            {
                message.Add("其他状态:"+remaining);
            }
            //集合转字符串
            return string.Join(";",message);

        }


        /// <summary>
        /// 初始化限位原点配置
        /// </summary>
        private void InitLimitHomeConfig()
        {
            try
            {
                //查询我需要的轴
                List<LimitHomeConfig> configs = SqlHelp.GetInstance().Queryable<LimitHomeConfig>()
                    .Where(x => x.axisNum == 2 || x.axisNum == 3 || x.axisNum == 4).ToList();

                //确保轴号唯一
                var duplicate = configs.GroupBy(x => x.axisNum).FirstOrDefault(x => x.Count() > 1);
                if (duplicate != null)
                {
                    this.ShowWarningTip($"存在多条限位原点配置:{duplicate.Key}");
                    return;
                }

                //找不到配置时保留设计器默认值， 轴号已在设计器中固定并且设为只读
                FillLimitHomeConfig(uiGroupBox7, configs.FirstOrDefault(x => x.axisNum == 2));//X
                FillLimitHomeConfig(uiGroupBox8, configs.FirstOrDefault(x => x.axisNum == 3));//Y
                FillLimitHomeConfig(uiGroupBox9, configs.FirstOrDefault(x => x.axisNum == 4));//Z

            }
            catch (Exception)
            {

                throw;
            }
        }

        private void FillLimitHomeConfig(UIGroupBox container, LimitHomeConfig config)
        {
            if (config == null)
            {
                return;
            }

            Type configType = typeof(LimitHomeConfig);
            foreach (UITextBox textBox in container.Controls.OfType<UITextBox>())
            {
                string propertyName = textBox.Tag as string;
                if (string.IsNullOrEmpty(propertyName))
                {
                    continue;
                }

                //通过反射找到同名属性，避免每个编写文本赋值语句
                var property = configType.GetProperty(propertyName);
                if (property == null)
                {
                    throw new InvalidOperationException("未找到属性：" + propertyName);
                }

                object value = property.GetValue(config);

                textBox.Text = value == null ? string.Empty : value.ToString();
            }

            //限位是否需要反转
            foreach (UICheckBox checkBox in container.Controls.OfType<UICheckBox>())
            {
                switch (checkBox.Tag.ToString())
                {
                    case "forwardReversed":
                        checkBox.Checked = config.forwardReversed;
                        break;
                    case "negativeReversed":
                        checkBox.Checked = config.negativeReversed;
                        break;
                    case "homeReversed":
                        checkBox.Checked = config.homeReversed;
                        break;
                    default:
                        throw new Exception($"复选框{checkBox.Name} 未定义 的 Tag 配置错误,{checkBox.Tag}");
                }
            }
        }

        private void InitParmMotionConfig()
        {
            //一次查询所有数据
            List<SpeedConfigEntity> list = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().ToList();

            SpeedConfigEntity slowMode = list.Where(x => x.mode == "慢速").FirstOrDefault();
            SpeedConfigEntity interMediateMode = list.Where(x => x.mode == "中速").FirstOrDefault();
            SpeedConfigEntity fastMode = list.Where(x => x.mode == "高速").FirstOrDefault();

            FillConfig(GpB_SlowMode, slowMode);
            FillConfig(GpB_interMediateMode, interMediateMode);
            FillConfig(GpB_fastMode, fastMode);



        }

        /// <summary>
        /// 根据文本框得Tag, 读取配置中得同名属性并显示文本框中
        /// </summary>
        /// <param name="container"></param>
        /// <param name="slowMode"></param>
        /// <exception cref="NotImplementedException"></exception>
        private void FillConfig(Control container, SpeedConfigEntity config)
        {
            if (container == null)
            {
                return;
            }
            //获取配置类型
            Type configType = typeof(SpeedConfigEntity);
            //获取所有文本框
            foreach (UITextBox textBox in container.Controls.OfType<UITextBox>())
            {
                string propertyName = textBox.Tag as string;
                if (string.IsNullOrEmpty(propertyName))
                {
                    continue;
                }

                //通过反射找到同名属性，避免每个编写文本赋值语句
                var property = configType.GetProperty(propertyName);
                if (property == null)
                {
                    throw new InvalidOperationException("未找到属性：" + propertyName);
                }

                object value = property.GetValue(config);

                textBox.Text = value == null ? string.Empty : value.ToString();
            }
        }

        private void uiPanel4_Click(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// 连接轴卡
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btn_Connect_Click(object sender, EventArgs e)
        {
            if (cmbIp.SelectedItem == null || string.IsNullOrEmpty(cmbIp.SelectedItem.ToString()))
            {
                this.ShowWarningTip("请选择IP");
                return;
            }

            ApiResult<bool> result = motion.ConnectCard(cmbIp.SelectedItem.ToString());


            if (!result.isSuccess)
            {
                this.ShowWarningTip(result.message);
                return;
            }

            AddLog("连接成功");
            motion.SetLimit();
            //连接成功变为绿色
            toolStripStatusLabel2.BackColor = Color.Green;
            timer1.Start();
        }

        private void uiButton1_Click(object sender, EventArgs e)
        {
            //一次查询所有数据
            List<SpeedConfigEntity> list = SqlHelp.GetInstance().Queryable<SpeedConfigEntity>().ToList();

            SpeedConfigEntity slowMode = list.Where(x => x.mode == "慢速").FirstOrDefault();
            SpeedConfigEntity interMediateMode = list.Where(x => x.mode == "中速").FirstOrDefault();
            SpeedConfigEntity fastMode = list.Where(x => x.mode == "高速").FirstOrDefault();


            string errorMessage;
            //先校验全部数据，任何一项不合法，都不执行数据库写入
            if (!TRyReadConfig(GpB_SlowMode, slowMode, out errorMessage) ||
                !TRyReadConfig(GpB_interMediateMode, interMediateMode, out errorMessage) ||
                !TRyReadConfig(GpB_fastMode, fastMode, out errorMessage))
            {
                this.ShowWarningTip(errorMessage);
                return;
            }
            //开启事务，要么全部成功，或者全部失败
            SqlHelp.GetInstance().BeginTran();
            var Db = SqlHelp.GetInstance();
            try
            {
                foreach (var config in new[] { slowMode, interMediateMode, fastMode })
                {
                    // 从之前查好的list里面，查找数据库里有没有当前mode对应的旧数据
                    var oldConfig = Db.Queryable<SpeedConfigEntity>().Where(x => x.mode == config.mode).ToList().SingleOrDefault();

                    if (oldConfig == null)
                    {
                        // 数据库没有这条记录 → 执行新增
                        Db.Insertable(config).ExecuteCommand();
                    }
                    else
                    {
                        // 数据库已有这条记录 → 执行更新
                        // IgnoreColumns(x => new { x.mode }) 意思：更新的时候，mode字段不更新
                        Db.Updateable(config).IgnoreColumns(x => new { x.mode }).ExecuteCommand();
                    }
                }
                //提交事务
                Db.CommitTran();
                this.ShowSuccessTip("保存成功");
            }
            catch (Exception ex)
            {
                // 只要上面代码抛出异常 → 回滚事务，所有数据库操作全部作废
                Db.RollbackTran();
                this.ShowWarningTip("保存失败" + ex.Message);
            }

        }

        /// <summary>
        /// 读取区域参数
        /// </summary>
        /// <param name="gpB_SlowMode"></param>
        /// <param name="slowMode"></param>
        /// <param name="errorMessage"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private bool TRyReadConfig(UIGroupBox gpB_SlowMode, SpeedConfigEntity slowMode, out string errorMessage)
        {
            errorMessage = string.Empty;
            //获取类型
            Type configType = typeof(SpeedConfigEntity);

            foreach (UITextBox textbox in gpB_SlowMode.Controls.OfType<UITextBox>())
            {
                // 取出文本框的Tag，里面存的是属性名
                string propertyName = textbox.Tag as string;
                // 文本框没设Tag（null或空串）→ 不归我管，跳过看下一个
                if (string.IsNullOrEmpty(propertyName))
                {
                    continue;
                }
                // 拿着这个名字，去类里找同名属性
                var property = configType.GetProperty(propertyName);
                // 三道检查：属性存在吗？能写吗（不是只读）？类型是 float 吗？
                // 任何一条不满足 = Tag 配错了，报错返回 false
                if (property == null || !property.CanWrite || property.PropertyType != typeof(float))
                {
                    errorMessage = $"文本框{textbox.Name}的Tag 配置错误：{propertyName}";
                    return false;
                }

                float value;
                // TryParse：试着把文本框里的文字转成float
                if (!float.TryParse(textbox.Text, out value))
                {
                    errorMessage = $"文本框{textbox.Text} 区域的 {propertyName} 请输入有效值！！！";
                    textbox.Focus();//获取焦点
                    return false;
                }

                property.SetValue(slowMode, value);
            }

            return true;

        }

        private void uiButton13_Click(object sender, EventArgs e)
        {
            LimitHomeConfig zconfig = new LimitHomeConfig() { axisNum = Convert.ToInt32(this.uiTextBox57.Text) };
            LimitHomeConfig xconfig = new LimitHomeConfig() { axisNum = Convert.ToInt32(this.uiTextBox19.Text) };
            LimitHomeConfig yconfig = new LimitHomeConfig() { axisNum = Convert.ToInt32(this.uiTextBox30.Text) };

            string errorMessage;

            if (zconfig.axisNum == xconfig.axisNum || zconfig.axisNum == yconfig.axisNum || xconfig.axisNum == yconfig.axisNum)
            {
                this.ShowWarningTip("三个轴的轴号不能相同");
                return;
            }
            if (!TryReadLimitHomeConfig(uiGroupBox9, zconfig, Convert.ToInt32(this.uiTextBox57.Text), out errorMessage)
                || !TryReadLimitHomeConfig(uiGroupBox7, xconfig, Convert.ToInt32(this.uiTextBox19.Text), out errorMessage)
                || !TryReadLimitHomeConfig(uiGroupBox8, yconfig, Convert.ToInt32(this.uiTextBox30.Text), out errorMessage))

            {
                this.ShowWarningTip(errorMessage);
                return;
            }

            //开启事务，要么全部成功，或者全部失败
            SqlHelp.GetInstance().BeginTran();
            try
            {
                foreach (var item in new[] { zconfig, xconfig, yconfig })
                {
                    var oldLimitHomeConfig = SqlHelp.GetInstance().Queryable<LimitHomeConfig>().Where(x => x.axisNum == item.axisNum).ToList().SingleOrDefault();
                    if (oldLimitHomeConfig == null)
                    {
                        SqlHelp.GetInstance().Insertable(item).ExecuteCommand();
                    }
                    else
                    {
                        item.id = oldLimitHomeConfig.id;
                        SqlHelp.GetInstance().Updateable(item).ExecuteCommand();
                    }
                    
                    motion.SetLimit();
                }

                //提交事务
                SqlHelp.GetInstance().CommitTran();
                this.ShowSuccessTip("保存成功");
            }
            catch (Exception)
            {

                //回滚事务
                SqlHelp.GetInstance().RollbackTran();
                this.ShowWarningTip("保存失败");
            }
        }

        private bool TryReadLimitHomeConfig(UIGroupBox container, LimitHomeConfig config, int axisNum, out string errorMessage)
        {
            errorMessage = string.Empty;

            //文本框赋值
            foreach (UITextBox textBox in container.Controls.OfType<UITextBox>())
            {
                if (string.IsNullOrEmpty(textBox.Text))
                {
                    errorMessage = $"请填写{textBox.Name}内容";
                    textBox.Focus();
                    return false;
                }
                switch (textBox.Tag.ToString())
                {
                    case "axisNum":
                        config.axisNum = Convert.ToInt32(textBox.Text);
                        break;
                    case "pulseNum":
                        config.pulseNum = Convert.ToInt32(textBox.Text);
                        break;
                    case "forwardLimitIo":
                        config.forwardLimitIo = Convert.ToInt32(textBox.Text);
                        break;
                    case "negativeLimitIo":
                        config.negativeLimitIo = Convert.ToInt32(textBox.Text);
                        break;
                    case "homeIo":
                        config.homeIo = Convert.ToInt32(textBox.Text);
                        break;
                    case "axisType":
                        config.axisType = Convert.ToInt32(textBox.Text);
                        break;
                    default:
                        errorMessage = $"文本框{textBox.Name} 未定义 的 Tag 配置错误, {textBox.Tag}";
                        return false;

                }
            }

            if (axisNum != config.axisNum)
            {
                errorMessage = $"轴编号不一致";
                return false;
            }
            //文本框赋值
            foreach (UICheckBox checkBox in container.Controls.OfType<UICheckBox>())
            {

                switch (checkBox.Tag.ToString())
                {
                    case "forwardReversed":
                        config.forwardReversed = checkBox.Checked;
                        break;
                    case "negativeReversed":
                        config.negativeReversed = checkBox.Checked;
                        break;
                    case "homeReversed":
                        config.homeReversed = checkBox.Checked;
                        break;
                    default:
                        errorMessage = $"复选框{checkBox.Name} 未定义 的 Tag 配置错误, {checkBox.Tag}";
                        return false;

                }
            }
            return true;
        }

        public Dictionary<string, int> axisMap = new Dictionary<string, int>();

        //六个方向键共同按下事件
        private void button1_MouseDown(object sender, MouseEventArgs e)
        {
            //如果不是鼠标左键按下
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            System.Windows.Forms.Button btn = sender as System.Windows.Forms.Button;
            string[] tags = btn.Tag.ToString().Split(",");
            //方向
            int dir = Convert.ToInt32(tags[1]);

            //轴号  tag[0] x y z value 2 3 4
            int axis = axisMap[tags[0]];

            if(axis==4)
            {
                motion.SetOutput(1, 1);//打开Z轴抱闸
            }

            //获取模式
            string model = GetModel();
            motion.ContinousMovement(axis, dir, model);
        }

        public string GetModel()
        {
            if (uiRadioButton6.Checked)
            {
                return "中速";
            }
            else if (uiRadioButton7.Checked)
            {
                return "高速";
            }
            else
            {
                return "慢速";
            }
        }

        //轴停止
        private void button7_MouseUp(object sender, MouseEventArgs e)
        {
            //如果不是鼠标左键按下
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            System.Windows.Forms.Button btn = sender as System.Windows.Forms.Button;
            string[] tags = btn.Tag.ToString().Split(",");
            //方向
            int dir = Convert.ToInt32(tags[1]);

            //轴号
            int axis = axisMap[tags[0]];

            if (axis == 4)
            {
                motion.SetOutput(1, 0);//关闭Z轴抱闸
            }

            motion.Stop(axis);
        }

        /// <summary>
        /// 添加日志
        /// </summary>
        /// <param name="message">具体的日志信息</param>
        /// <param name="level">信息，还是警告，还是报警</param>
        private void AddLog(string message, string level = "信息")
        {
            //窗体正在关闭时，不再添加日志
            if (IsDisposed || Disposing) { return; }

            //后台线程也添加不了日志
            if (InvokeRequired)
            {
                //是否是后台线程
                BeginInvoke(new Action(() =>
                {
                    AddLog(message, level);
                }));
                return;
            }

            string log = $"[{DateTime.Now.ToString("HH:mm:ss")}] [{level}]      {message}";
            uiListBox1.Items.Add(log);

            //界面最多保留1000条，超过后删除最早的一条
            if (uiListBox1.Items.Count > 1000)
            {
                uiListBox1.Items.RemoveAt(0);
            }
            //自动滚动最新日志
            uiListBox1.TopIndex = uiListBox1.Items.Count - 1;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            motion.EmerengencyStop();
        }

        List<int> arrayList = new List<int>() { 2, 3, 4 };
        bool zWaiting = false; //Z轴在等回原结束
        bool zMoving = false;  //已经看到"找原点中"
        private void timer1_Tick(object sender, EventArgs e)
        {

            #region Z轴抱闸判断回原
            if (zWaiting)
            {
                int idle = 0;
                //直接调库函数，和你timer里GetDpos的写法一样，不用加封装
                if (zmcaux.ZAux_Direct_GetIfIdle(motion.g_handle, 4, ref idle) == 0)
                {
                    if (idle == 0) zMoving = true;   //运动中（回原/相对/绝对都算）
                    else if (zMoving)                //之前还在动，现在停了
                    {
                        motion.SetOutput(1, 0);      //锁抱闸
                        zWaiting = false; zMoving = false;
                    }
                }
            }


            #endregion

            #region 采集轴卡位置 画折线图
            //标记：X轴是否读取成功、Y轴是否读取成功
            bool xReadSucess = false;
            bool yReadSucess = false;

            //当前x位置
            float xpos = 0;
            float ypos = 0;


            for (int i = 0; i < arrayList.Count; i++)
            {
                //当前轴卡位置
                float curpos = 0;
                //获取当前轴坐标
                int code = zmcaux.ZAux_Direct_GetDpos(motion.g_handle, arrayList[i], ref curpos);
                if (code != 0)
                {
                    continue;
                }
                if (arrayList[i] == 0)
                {

                }
                if (arrayList[i] == 2)
                {
                    xpos = curpos;
                    xReadSucess = true;
                }
                else if (arrayList[i] == 3)
                {
                    ypos = curpos;
                    yReadSucess = true;
                }

            }
            if (xReadSucess && yReadSucess)
            {
                if (chartXy.Series["Trajectory"].Points.Count > 2000)
                {
                    chartXy.Series["Trajectory"].Points.RemoveAt(0);
                }
                //横坐标是X轴，纵坐标是Y轴
                chartXy.Series["Trajectory"].Points.AddXY(xpos, ypos);
            }
            #endregion


            #region 采集限位显示信息
            foreach (PictureBox item in gbx_inputIO.Controls.OfType<PictureBox>())
            {
                //判断Tag 是否为空
                if (string.IsNullOrEmpty(item.Tag.ToString()))
                {
                    Debug.WriteLine("未定义的Tag Name 名称是:" + item.Name);
                    continue;
                }
                //判断Tag 能否转成整数，成功则编号存入 io
                if (!int.TryParse(item.Tag.ToString(), out int io))
                {
                    Debug.WriteLine("请检查IO是否是值类型 Name 名称是:" + item.Name);
                    continue;
                }
                // 读运动控制卡第 io 号输入点的信号，结果存入 on_off（true=有信号，false=无信号）
                motion.GetInput(io, out bool on_off);
                // 根据信号刷新标签背景色：有信号=绿色，无信号=红色
                item.BackColor = on_off ? Color.Green : Color.Red;
            }
            #endregion

            #region 获取当前轴位置
            foreach (int item in arrayList)
            {
                //当前轴卡位置
                float curpos = 0;
                //获取当前轴坐标
                int code = zmcaux.ZAux_Direct_GetDpos(motion.g_handle, item, ref curpos);
                //tssl_pos_1
                statusStrip1.Items["tssl_pos_" + item].Text = curpos.ToString();
            }
            #endregion

            #region 采集输出
            foreach (PictureBox item in uiGroupBox16.Controls.OfType<PictureBox>())
            {
                //判断Tag 是否为空
                if (string.IsNullOrEmpty(item.Tag.ToString()))
                {
                    Debug.WriteLine("未定义的Tag Name 名称是:" + item.Name);
                    continue;
                }
                //判断Tag 能否转成整数，成功则编号存入 io
                if (!int.TryParse(item.Tag.ToString(), out int io))
                {
                    Debug.WriteLine("请检查IO是否是值类型 Name 名称是:" + item.Name);
                    continue;
                }
                // 读运动控制卡第 io 号输入点的信号，结果存入 on_off（true=有信号，false=无信号）
                motion.GetOutput(io, out bool on_off);
                // 根据信号刷新标签背景色：有信号=绿色，无信号=红色
                item.BackColor = on_off ? Color.Green : Color.Red;
            }
            #endregion


            #region 刷新轴状态
            refreshAxisStatus();
            #endregion

            #region 获取使能
            RefreshAxisStatus();
            #endregion

        }

        private void uiButton3_Click(object sender, EventArgs e)
        {
            chartXy.Series["Trajectory"].Points.Clear();
        }



        private void uiButton2_Click(object sender, EventArgs e)
        {
            int homeModel = 0;
            foreach (UIRadioButton item in uiGroupBox11.Controls.OfType<UIRadioButton>().Where(x => x.Checked))
            {
                if (item.Tag != null)
                {
                    if (!int.TryParse(item.Tag.ToString(), out homeModel))
                    {
                        this.ShowWarningTip("请选择回原点模式");
                        return;
                    }
                }
            }
            motion.SetOutput(1, 1);          //松Z轴抱闸
           zWaiting = true; zMoving = false;
            motion.BackTOZero(new int[] { 2, 3, 4 }, homeModel, GetModel());
            AddLog("一键回原点", "报警");
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            PictureBox Pic = sender as PictureBox;
            if (Pic == null || Pic.Tag == null || string.IsNullOrEmpty(Pic.Tag.ToString()))
            {
                this.ShowWarningTip("请选择IO");
                return;
            }
            motion.GetOutput(Convert.ToInt32(Pic.Tag), out bool on_off);
            motion.SetOutput(Convert.ToInt32(Pic.Tag), (uint)(on_off ? 0 : 1));
        }

        //相对运动
        private void uiButton14_Click(object sender, EventArgs e)
        {
            int axis = 2;
            if (uiCheckBox1.Checked)
            {
                //x轴
                axis = 2;
            }
            else if (uiCheckBox2.Checked)
            {
                //y轴
                axis = 3;
            }
            else if (uiCheckBox3.Checked)
            {
                //z轴
                axis = 4;
                motion.SetOutput(1, 1);//打开Z轴抱闸
                zWaiting = true; zMoving = false; //开始等
            }

            motion.SingleAxisMove(axis, Convert.ToInt32(uiTextBox58.Text), GetModel());
            //motion.SetOutput(1, 0);//关闭Z轴抱闸
        }

        //绝对运动
        private void uiButton8_Click(object sender, EventArgs e)
        {
            int axis = 2;
            if (uiCheckBox1.Checked)
            {
                //x轴
                axis = 2;
            }
            else if (uiCheckBox2.Checked)
            {
                //y轴
                axis = 3;

            }
            else if (uiCheckBox3.Checked)
            {
                //z轴
                axis = 4;
                motion.SetOutput(1, 1);//打开Z轴抱闸
                zWaiting = true; zMoving = false; //开始等
            }

            motion.SingleAxisMoveABS(axis, Convert.ToInt32(uiTextBox58.Text), GetModel());
            //motion.SetOutput(1, 0);//关闭Z轴抱闸
        }


        /// <summary>
        /// 回原点
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private  void uiButton10_Click(object sender, EventArgs e)
        {
            int homeModel = 0;
            foreach (UIRadioButton item in uiGroupBox11.Controls.OfType<UIRadioButton>().Where(x => x.Checked))
            {
                if (item.Tag != null)
                {
                    if (!int.TryParse(item.Tag.ToString(), out homeModel))
                    {
                        this.ShowWarningTip("请选择回原点模式");
                        return;
                    }
                }
            }

            int axis = 2;
            if (uiCheckBox1.Checked)
            {
                //x轴
                axis = 2;
            }
            else if (uiCheckBox2.Checked)
            {
                //y轴
                axis = 3;
            }
            else if (uiCheckBox3.Checked)
            {
                //z轴
                axis = 4;
                motion.SetOutput(1, 1);//打开Z轴抱闸
                zWaiting = true; zMoving = false; //开始等
            }

            motion.BackTOZero(new int[] { axis }, homeModel, GetModel());
            

           // motion.SetOutput(1, 0);//关闭Z轴抱闸
        }

        //直线插补
        private void uiButton15_Click(object sender, EventArgs e)
        {
            motion.StraightLine(new int[] { Convert.ToInt32(txt_x.Tag.ToString()), Convert.ToInt32(txt_y.Tag.ToString()) }//轴号
            , GetModel()//速度模式
            , new float[] { Convert.ToSingle(txt_x.Text), Convert.ToSingle(txt_y.Text) }//目标坐标
            );
        }
        ///圆弧插补
        private void uiButton11_Click(object sender, EventArgs e)
        {
            motion.Circular(new int[] { Convert.ToInt32(txt_x_start.Tag.ToString()), Convert.ToInt32(txt_y_start.Tag.ToString()) }//轴号
                , GetModel()//速度模式
            , new float[] { Convert.ToSingle(txt_x_centen.Text), Convert.ToSingle(txt_y_centen.Text) }//中点
            , new float[] { Convert.ToSingle(txt_x_distance.Text), Convert.ToSingle(txt_y_distance.Text) }//圆弧半径
                );
        }

        private void uiButton12_Click(object sender, EventArgs e)
        {
            UITextBox[] textBoxes = new UITextBox[] {
            uiTextBox13,uiTextBox16,
            uiTextBox14,uiTextBox17,
            uiTextBox15,uiTextBox18
            };
            // 建一个长度6的float数组，用来存转换出来的数字
            float[] values = new float[textBoxes.Length];
            for (int i = 0; i < textBoxes.Length; i++)
            {
                if (!float.TryParse(textBoxes[i].Text, out values[i]))
                {
                    this.ShowWarningTip("请输入正确的数据");
                    textBoxes[i].Focus();
                    return;
                }
            }

            motion.CircularCenter(new int[] { 2, 3 }, GetModel()
                , new float[] { values[0], values[1] }
                , new float[] { values[2], values[3] }
                , new float[] { values[4], values[5] }

            );
        }

        /// <summary>
        /// 清除轴状态
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void uiButton7_Click(object sender, EventArgs e)
        {
            UIButton btn = sender as UIButton;
            int axis = Convert.ToInt32(btn.Tag);

            uiButton1.Enabled = false;
            uiButton4.Enabled = false;
            uiButton6.Enabled = false;

            try
            {
              ApiResult<bool> result =  motion.ClearAxisStatus(axis);
                if (result.isSuccess)
                {
                    this.ShowSuccessTip("清除轴状态成功");
                    AddLog("清除轴状态成功","提示");
                }
                else
                {
                    this.ShowErrorTip( result.message);
                    AddLog("清除轴状态失败：" + result.message,"提示");
                }
            }
            catch (Exception)
            {

                throw;
            }
            finally
            {
                uiButton1.Enabled = true;
                uiButton4.Enabled = true;
                uiButton6.Enabled = true;
            }
        }

        private void uiButton5_Click(object sender, EventArgs e)
        {
            UIButton btn = sender as UIButton;
            int axis = Convert.ToInt32(btn.Tag);

            ApiResult<bool> result = motion.GetaxisEnable(axis);
            if (!result.isSuccess)
            {
                this.ShowErrorTip(result.message);
                return;
            }
            bool on_off=!result.data;

            result=motion.SetaxisEnable(axis, on_off);
            if (!result.isSuccess)
            {
                this.ShowErrorTip(result.message);
                return ;
            }
            //刷新轴使能状态
            RefreshAxisStatus();
        }


        private void RefreshAxisStatus()
        {
            foreach( UIGroupBox iGroupBox in new UIGroupBox[] { uiGroupBox1, uiGroupBox2, uiGroupBox3 })
            {
                foreach(UITextBox textBox in iGroupBox.Controls.OfType<UITextBox>())
                {
                    if(textBox.Tag == null)
                    {
                        continue;
                    }

                    int axis = Convert.ToInt32(textBox.Tag);
                    ApiResult<bool> result = motion.GetaxisEnable(axis);
                    if(!result.isSuccess)
                    {
                        textBox.Text = "获取失败";
                        return;
                    }

                    textBox.Text = result.data ? "已使能" : "未使能";
                }
            }
        }
    }

}
