using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZmotionProject.Entity
{
    public class ApiResult<T>
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool isSuccess { get; set; }

        /// <summary>
        /// 错误信息/成功信息
        /// </summary>
        public string message { get; set; }

        /// <summary>
        /// 数据 通用类型
        /// </summary>
        public T data { get; set; }

        public static ApiResult<T> creatSuccess(T data)
        {
            return new ApiResult<T>()
            {
                isSuccess = true,
                message = "成功",
                data = data
            };
        }

        public static ApiResult<T> creatSuccess()
        {
            return new ApiResult<T>()
            {
                isSuccess = true,
                message = "成功",

            };
        }

        public static ApiResult<T> creatFail()
        {
            return new ApiResult<T>()
            {
                isSuccess = false,
                message = "失败"
            };
        }
        public static ApiResult<T> creatFail(string message)
        {
            return new ApiResult<T>()
            {
                isSuccess = false,
                message = message

            };
        }
    }
}
