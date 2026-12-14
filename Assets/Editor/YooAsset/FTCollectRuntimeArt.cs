#if USE_YOOASSET
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using YooAsset.Editor;

namespace FTProject.EditorTools
{
    /// <summary>Platform icons are already included by PlayerSettings. Keep the addressable in-game logo.</summary>
    [DisplayName("塔防游戏内美术")]
    public sealed class FTCollectRuntimeArt : IAssetFilterRule
    {
        const string OldBackground = "Assets/_UIAssets/UI/TacticalForge/Backgrounds/";
        const string Portraits = "Assets/_UIAssets/UI/TacticalForge/Portraits/";
        static readonly HashSet<string> Registered = new HashSet<string>(
            ResTable.All.Select(pair => pair.Value.EditorPath), StringComparer.OrdinalIgnoreCase);

        public string FindAssetType => EAssetFilterType.All.ToString();

        public bool IsCollectAsset(AssetFilterRuleData data)
        {
            string path = data.AssetPath.Replace('\\', '/');
            if (Registered.Contains(path)) return true;
            // The reserve 2D families have no current 3D model. Leave those editor images out of the codex.
            if (path.StartsWith(Portraits + "Enemy_", StringComparison.OrdinalIgnoreCase) &&
                path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return ResTable.TryGet(BattleModelCatalog.Key(Path.GetFileNameWithoutExtension(path)), out _);
            if (path == Portraits + "portrait-source-version.txt") return false;
            // Other prefab dependencies follow the standard YooAsset rules.
            return !path.StartsWith("Assets/Art/Logo/app_icon_", StringComparison.OrdinalIgnoreCase)
                && path != OldBackground + "keyart.png" && path != OldBackground + "command-backdrop.png";
        }
    }
}
#endif
