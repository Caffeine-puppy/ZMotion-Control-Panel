using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZmotionProject.Help
{
    public class SqlHelp
    {
        private SqlHelp()
        {
        }

        private static SqlSugarClient Instance;

        private static object obj = new object();

        public static SqlSugarClient GetInstance()
        {
            if (Instance == null)
            {
                lock (obj)
                {
                    if (Instance == null)
                    {
                        // 创建数据库对象(用法和EF Dappper一样通过new保证线程安全)
                        Instance = new SqlSugarClient(new ConnectionConfig()
                        {
                            //数据库连接字符串
                            ConnectionString = Environment.GetEnvironmentVariable("ZMOTION_CONNECTION_STRING")
                                ?? "Server=localhost;Database=zmotion;Integrated Security=True;",
                            DbType = DbType.SqlServer,//数据库类型
                            IsAutoCloseConnection = true //自动关闭连接
                        },
                        db =>
                        {

                            db.Aop.OnLogExecuting = (sql, pars) =>
                            {

                                //获取原生SQL推荐 5.1.4.63  性能OK
                                Console.WriteLine(UtilMethods.GetNativeSql(sql, pars));

                                //获取无参数化SQL 对性能有影响，特别大的SQL参数多的，调试使用
                                //Console.WriteLine(UtilMethods.GetSqlString(DbType.SqlServer,sql,pars))


                            };

                            //注意多租户 有几个设置几个
                            //db.GetConnection(i).Aop

                        });
                    }
                }
            }

            return Instance;
        }
    }
}
