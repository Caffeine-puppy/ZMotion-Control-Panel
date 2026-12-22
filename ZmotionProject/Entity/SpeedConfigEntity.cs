using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZmotionProject.Entity
{
    [SugarTable("zmotionConfig")]//当和数据库名称不一样可以设置表别名 指定表明
    public class SpeedConfigEntity
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]//数据库是自增才配自增
        public int   id {get;set;}
         public float   TextBox_lspeed {get;set;}
         public string   mode {get;set;}
         public float   TextBox_speed {get;set;}
         public float   TextBox_accel {get;set;}
         public float   TextBox_decel {get;set;}
         public float   TextBox_sramp {get;set;}
         public float TextBox_fast { get; set; }
    }
}
