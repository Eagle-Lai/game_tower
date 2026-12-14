using System.Collections.Generic;

namespace FTProject
{
    /// <summary>Model ownership is independent from the save and content-signature tables.</summary>
    public static class BattleModelCatalog
    {
        public const string Surface = "B3D_Surface";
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
            const string garden = Art + "Garden/";
            addresses.Add(Garden, new ResAddress(Common, Garden, garden + Garden + ".fbx"));
            foreach (var name in new[] { Grass, Leaves })
                addresses.Add(name, new ResAddress(Common, name, garden + name + ".png"));
            foreach (var name in new[] { Meadow, Paint, Shade })
                addresses.Add(name, new ResAddress(Common, name, garden + name + ".shader"));
            Model(addresses, Tile, "Board", Common);
            Model(addresses, "B3D_Meter", "Board", Common);
            foreach (var type in new[] { "Normal", "Power", "Retard" })
                for (int rank = 0; rank < 3; rank++)
                    Model(addresses, Key("Tower_" + type + rank), "Towers", "battle3d_" + type.ToLowerInvariant());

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

        public static HashSet<string> LevelKeys(LevelConfig level)
        {
            var keys = new HashSet<string>();
            for (int type = 1; type <= 3; type++)
                for (int rank = 1; rank <= 3; rank++)
                    keys.Add(Key(Configs.GetTowerByTypeAndLevel(type, rank).ResName));
            var visited = new HashSet<int>();
            foreach (var roundId in level.RoundIds)
                foreach (int groupId in Configs.GetRound(roundId).WaveIds)
                    foreach (int id in Configs.GetWaveGroup(groupId).EnemyIds)
                        if (visited.Add(id)) keys.Add(Key(Configs.GetEnemy(id).ResName));
            return keys;
        }
    }
}
