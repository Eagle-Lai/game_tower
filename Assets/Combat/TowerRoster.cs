using System;

namespace FTProject
{
    // 数值对应 Luban 的 attackMode，零只表示未指定攻击。
    public enum AttackMode { None, Gatling, Missile, Glue, Tesla, Flame, Mortar }

    public static class TowerRoster
    {
        public const int Count = (int)AttackMode.Mortar;
        public const int MaxGrade = 3;

        static readonly string[] Codes = { "GA", "MI", "GL", "TE", "FL", "MO" };
        static readonly string[] Models = { "Normal", "Power", "Retard", "Tesla", "Flame", "Mortar" };

        public static string[] AllCodes() => (string[])Codes.Clone();
        public static AttackMode FromCode(string code) => (AttackMode)(Array.IndexOf(Codes, code) + 1);
        public static string Code(AttackMode mode) => Codes[mode.Slot()];
        public static AttackMode At(int slot) => (AttackMode)(slot + 1);
        public static int Slot(this AttackMode mode) => (int)mode - 1;
        public static string Suffix(int type) => Models[type >= 1 && type <= Count ? type - 1 : 0];
        public static string Model(int type, int grade) => Suffix(type) + (grade - 1);
        public static string Resource(int type, int grade) => "Tower_" + Model(type, grade);
        public static string Icon(int type) => "UI_TowerIcon_" + Suffix(type);

        // 同一座导弹塔或迫击炮同一时间只有一发在途，守城另有连续弹道规则。
        public static bool HasFlight(this AttackMode mode) =>
            mode == AttackMode.Missile || mode == AttackMode.Mortar;
    }
}
