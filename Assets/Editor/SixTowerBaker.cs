using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    // Rebuild the rigged, vertex-painted towers and their matching interface portraits.
    public static class SixTowerBaker
    {
        [MenuItem("Tools/塔防/3D/六塔模型与界面")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            for (int type = 1; type <= TowerPresentation.KindCount; type++)
                for (int rank = 0; rank < TowerPresentation.GradeCount; rank++)
                    Model(type, rank);
            CourtyardTowerArt.BakeFlights();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BattlePortraitBaker.SyncTowers();
            for (int type = 1; type <= TowerPresentation.KindCount; type++)
                for (int rank = 0; rank < TowerPresentation.GradeCount; rank++)
                    Fallback(type, rank);
        }

        static void Model(int type, int rank) =>
            CourtyardTowerArt.Bake(type, rank, "B3D_Tower_" + TowerCodexItem.IconSuffix(type) + rank);

        static void Fallback(int type,int rank)
        {
            var name="Tower_"+TowerCodexItem.IconSuffix(type)+rank;
            var root=PrefabUtility.LoadPrefabContents(ResTable.Get("Tower_Normal"+rank).EditorPath);
            try
            {
                root.name=name;
                var barrel=root.transform.Find("barbette/Img_gun");
                foreach(var r in root.GetComponentsInChildren<SpriteRenderer>()) r.enabled=false;
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(BattlePortraitBaker.PortraitPath(type,rank+1));
                var display=root.transform.Find("Portrait");
                if (!display)
                {
                    display=new GameObject("Portrait",typeof(SpriteRenderer)).transform;
                    display.SetParent(root.transform,false);
                }
                var image=display.GetComponent<SpriteRenderer>();
                image.enabled=true;
                image.sprite=sprite;
                image.sortingOrder=barrel.GetComponent<SpriteRenderer>().sortingOrder;
                display.localScale=Vector3.one*(1.45f/sprite.bounds.size.x);
                PrefabUtility.SaveAsPrefabAsset(root,ResTable.Get(name).EditorPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        internal static void ExpandHud(GameObject root)
        {
            foreach (string prefix in new[]{"Btn_Tower_","TowerBuildMenu/BuildBtn_"})
            {
                var template=root.transform.Find(prefix+"Normal");
                for(int i=4;i<=TowerPresentation.KindCount;i++)
                {
                    string path=prefix+TowerCodexItem.IconSuffix(i);
                    if(root.transform.Find(path)) continue;
                    var clone=Object.Instantiate(template,template.parent,false);
                    clone.name=path.Substring(path.LastIndexOf('/')+1);
                    ((RectTransform)clone).anchoredPosition=prefix.StartsWith("Btn") ?
                        new Vector2(113+174*(i-1),88) : new Vector2(166*(i-5),-91);
                }
            }
        }
    }
}
