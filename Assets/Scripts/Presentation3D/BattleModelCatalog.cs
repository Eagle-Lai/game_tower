using System.Collections.Generic;

namespace FTProject
{
    /// <summary>Model ownership is independent from the save and content-signature tables.</summary>
    public static class BattleModelCatalog
    {
        public const string Surface = "B3D_Surface";
        public const string Effects = "CourtVfx";
        public const string Rocket = "SkyArrow";
        public const string Shell = "EmberShell";
        public const string Drop = "JadeDrop";
        public const string Tile = "B3D_Tile_Ground";
        public const string Garden = "B3D_GardenKit";
        public const string Grass = "GardenGrass";
        public const string Leaves = "GardenLeaves";
        public const string Meadow = "GardenMeadow";
        public const string Paint = "GardenPaint";
        public const string Shade = "GardenShade";
        public const string Material = "B3D_PaletteMaterial";
        public const string Art = "Assets/Art/Battle3D/";
        public const string Prefabs = "Assets/Prefabs/Battle3D/";
        const string Common = "battle3d_common";

        public static string Key(string logical) => "B3D_" + logical;

        internal static void Register(Dictionary<string, ResAddress> addresses)
        {
            addresses.Add(Surface, new ResAddress(Common, "BattleSurface", Art + "Shaders/BattleSurface.shader"));
            addresses.Add(Material, new ResAddress(Common, "BattlePalette", Art + "Materials/BattlePalette.mat"));
            addresses.Add("B3D_Palette", new ResAddress(Common, "Palette", Art + "Textures/Palette.png"));
            addresses.Add(Effects, new ResAddress(Common, Effects, Art + "Shaders/" + Effects + ".shader"));
            foreach (var name in new[] { Rocket, Shell, Drop })
                addresses.Add(name, new ResAddress(Common, name, Art + "Models/Towers/" + name + ".asset"));
            const string garden = Art + "Garden/";
            addresses.Add(Garden, new ResAddress(Common, Garden, garden + Garden + ".fbx"));
            foreach (var name in new[] { Grass, Leaves })
                addresses.Add(name, new ResAddress(Common, name, garden + name + ".png"));
            foreach (var name in new[] { Meadow, Paint, Shade })
                addresses.Add(name, new ResAddress(Common, name, garden + name + ".shader"));
            Model(addresses, Tile, "Board", Common);
            Model(addresses, "B3D_Meter", "Board", Common);
            for (int kind = 1; kind <= TowerRoster.Count; kind++)
                for (int grade = 1; grade <= TowerRoster.MaxGrade; grade++)
                {
                    string type = TowerRoster.Suffix(kind);
                    string key = Key(TowerRoster.Resource(kind, grade));
                    string bundle = "battle3d_" + type.ToLowerInvariant();
                    addresses.Add(key + "_Mesh", new ResAddress(bundle, key, Art + "Models/Towers/" + key + ".asset"));
                    addresses.Add(key, new ResAddress(bundle, key, Prefabs + "Towers/" + key + ".prefab"));
                }

            // Keep unused legacy entries in their original family atlases.
            var reserve = new HashSet<string>
            {
                "BlackBear", "BoarMounted", "BullyRooster", "GreenScorpion", "LittleBunny",
                "MossQueenMounted", "PossessedWarg", "PossessedWolf", "ShardLizard",
                "TreasureChest", "WildGoat", "WolfMounfed"
            };
            for (int i = 0; i < MonsterCatalog.Count; i++)
                if (!reserve.Contains(MonsterCatalog.Names[i]))
                    Model(addresses, Key(MonsterCatalog.LogicalName(i)), "Enemies",
                        "battle3d_" + MonsterCatalog.BundleOf(i));
        }

        static void Model(Dictionary<string, ResAddress> addresses, string key, string folder, string bundle)
        {
            addresses.Add(key, new ResAddress(bundle, key, Prefabs + folder + "/" + key + ".prefab"));
            addresses.Add(key + "_Mesh", new ResAddress(bundle, key, Art + "Models/" + folder + "/" + key + ".fbx"));
        }

        internal static HashSet<string> TowerKeys(bool spatial = true)
        {
            var keys = new HashSet<string>();
            foreach (var tower in Configs.GetBaseTowers())
                for (var grade = tower; grade != null; grade = Configs.GetNextLevel(grade))
                    keys.Add(spatial ? Key(grade.ResName) : grade.ResName);
            return keys;
        }

        public static HashSet<string> LevelKeys(LevelConfig level, bool spatial = true)
        {
            var keys = TowerKeys(spatial);
            var visited = new HashSet<int>();
            if (level.RoundIds == null) return keys;
            foreach (int roundId in level.RoundIds)
            {
                var groups = Configs.GetRound(roundId)?.WaveIds;
                if (groups == null) continue;
                foreach (int groupId in groups)
                {
                    var ids = Configs.GetWaveGroup(groupId)?.EnemyIds;
                    if (ids == null) continue;
                    foreach (int id in ids)
                    {
                        if (!visited.Add(id)) continue;
                        var name = Configs.GetEnemy(id)?.ResName;
                        if (!string.IsNullOrEmpty(name)) keys.Add(spatial ? Key(name) : name);
                    }
                }
            }
            return keys;
        }
    }
}
