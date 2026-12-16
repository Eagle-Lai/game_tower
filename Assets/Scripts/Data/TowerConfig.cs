using UnityEngine;
using cfg;

namespace FTProject
{
    /// <summary>索敌策略（对应 TBTowerInfo.targetMode）</summary>
    public enum TargetMode
    {
        /// <summary>路径进度最靠前（最危险）优先 —— 塔防标准策略，默认</summary>
        FurthestAlongPath = 0,
        /// <summary>距离自身最近优先</summary>
        Nearest = 1,
        /// <summary>当前血量最高优先</summary>
        HighestHp = 2,
    }

    /// <summary>
    /// 防御塔配置视图（TBTowerInfo 的一行 = 某个塔的某个等级）。
    /// </summary>
    public class TowerConfig
    {
        private readonly TowerInfo _t;

        public TowerConfig(TowerInfo t)
        {
            _t = t;
        }

        public TowerInfo Raw { get { return _t; } }

        public int Id { get { return _t.Id; } }

        public int Type { get { return _t.Type; } }

        public string Name { get { return _t.Name; } }

        /// <summary>
        /// 给玩家看的塔名（2026-10-16 多语言审计新增）。
        /// 数据里的 Name 是英文原文（"Gatling Tower"）→ 过滤多语言表（"加特林塔"）；
        /// 表缺条目时回退原文（零破坏）。**所有面向玩家的塔名显示都应走这里**；
        /// 内部日志/排查仍可用 Name 原文。
        /// </summary>
        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(Name))
                {
                    return Localization.Get("Tower {0}", Type) ?? ("塔 " + Type);
                }
                return Localization.Get(Name) ?? Name;
            }
        }

        /// <summary>AB 资源名（对应 ResTable 逻辑名）</summary>
        public string ResName { get { return _t.ResName; } }

        public int Level { get { return _t.Level; } }

        /// <summary>攻击半径（格）</summary>
        public float RadiusGrid { get { return _t.Radius; } }

        /// <summary>攻击半径（世界单位）。塔是圆形判定，用格数 × 格子尺寸。</summary>
        public float RadiusWorld { get { return _t.Radius * Configs.Global.CellSize; } }

        /// <summary>攻击力（每次命中的基础伤害）</summary>
        public float Power { get { return _t.Power; } }

        /// <summary>攻击间隔（秒）。表里单位是毫秒，此处已换算。</summary>
        public float CooldownSec { get { return Mathf.Max(0.01f, _t.CD / 1000f); } }

        /// <summary>本等级的建造/升级价格（增量价：level1 为建造价，level2/3 为升级价）</summary>
        public int Prices { get { return _t.Prices; } }

        /// <summary>出售返还金币</summary>
        public int SellPrice { get { return _t.SellPrice; } }

        public int BulletId { get { return _t.BulletId; } }

        public TargetMode TargetMode { get { return (TargetMode)_t.TargetMode; } }

        /// <summary>索敌间隔（秒），节流用</summary>
        public float SearchIntervalSec
        {
            get
            {
                int ms = _t.SearchIntervalMs > 0 ? _t.SearchIntervalMs : Configs.Global.DefaultSearchIntervalMs;
                return ms / 1000f;
            }
        }

        /// <summary>炮管转向速度（度/秒）</summary>
        public float RotateSpeed { get { return _t.RotateSpeed > 0f ? _t.RotateSpeed : 360f; } }

        /// <summary>下一等级 id，0 表示满级（M2 接升级链用）</summary>
        public int UpgradeTo { get { return _t.UpgradeTo; } }

        public bool IsMaxLevel { get { return _t.UpgradeTo <= 0; } }

        /// <summary>
        /// 塔的招牌效果（与子弹共用 EffectType 编号，见该枚举注释）。
        /// 【为什么这里没有 int EffectType 属性】同名属性会**遮蔽枚举类型名**，
        /// 于是在本类内部写 EffectType.Slow 会被解析成"int 的成员"，报 CS1061。
        /// 与其到处写全限定名，不如只留一个语义明确的枚举属性。
        /// </summary>
        public EffectType Effect { get { return (EffectType)_t.EffectType; } }

        public float EffectValue { get { return _t.EffectValue; } }

        public AttackMode Attack => (AttackMode)_t.AttackMode;
        public bool IsGlue => Attack == AttackMode.Glue;
        public bool CanFire => BulletId > 0;
        public bool CanAttackAir => _t.CanAttackAir != 0;
        public bool PreferAir => _t.PreferAir != 0;
        public float MinRadiusWorld => _t.MinRadius * Configs.Global.CellSize;
        public float FlightSeconds => _t.DelayMs * .001f;
        public float AirDamageScale => _t.AirDamageScale > 0 ? _t.AirDamageScale : 1;

        public string Desc { get { return _t.Desc; } }

        public override string ToString()
        {
            return string.Format("TowerConfig(id={0}, name={1}, lv={2}, power={3}, radius={4}格)",
                Id, Name, Level, Power, RadiusGrid);
        }
    }
}
