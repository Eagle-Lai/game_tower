using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.EditorTools
{
    /// <summary>Authors the existing prefabs in place. All graphics and type are serialized uGUI components.</summary>
    public sealed partial class SongfengSkin
    {
        static readonly string[] Views = {
            "MainMenuView", "SplashView", "LoadingView", "HotUpdateView",
            "SelectLevelItem", "TacticalLevelItem", "TacticalBriefingEnemyItem", "SelectView", "LevelDetailView", "GameIntroView",
            "TowerCodexItem", "TowerCodexView", "TacticalMonsterItem", "MonsterCodexView",
            "HudView", "TowerInfoView", "SellConfirmView", "ConfirmView", "TipsView",
            "PauseView", "SettingView", "LevelClearView"
        };
        static readonly Color Ink = Hex("153F37"), Cream = Hex("FFF1C9"), Gold = Hex("FFDD7B"),
            Rust = Hex("AA351C"), Line = Hex("D7AF61"), Brown = Hex("694528");
        static readonly Vector2 TopLeft = new Vector2(0,1), Center = new Vector2(.5f,.5f);
        readonly Transform root;
        readonly TMP_FontAsset font;
        readonly string page;
        float width, height;

        SongfengSkin(GameObject go)
        {
            root = go.transform;
            page = go.name.Replace("(Clone)","");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TacticalForgePrefabBuilder.Art + "/Fonts/TacticalSans.asset");
            if (!font) throw new InvalidDataException("Missing the localized UI font.");
        }

        public static string PathOf(string name)
        {
            if (name == "HotUpdateView") return "Assets/Resources/BootUI/HotUpdateView.prefab";
            string dir = name == "SplashView" || name == "LoadingView" ? "Assets/HotUpdateUI/" : "Assets/Prefabs/UI/";
            return dir + name + ".prefab";
        }

        [MenuItem("Tools/塔防/松风别苑/同步全部界面")]
        public static void Rebuild()
        {
            RequireEditMode();
            SongfengArt.Import();
            UpdateViews(Views);
        }

        static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                BuildPipeline.isBuildingPlayer || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Run the UI authoring tool in Edit Mode outside Prefab Mode.");
        }

        public static void UpdateViews(params string[] names)
        {
            RequireEditMode();
            foreach (string name in names)
            {
                string path = PathOf(name);
                if (!File.Exists(path)) throw new FileNotFoundException(path);
                var go = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!Apply(go)) throw new InvalidOperationException("Unsupported UI " + name);
                    PrefabUtility.SaveAsPrefabAsset(go,path,out bool saved);
                    if (!saved) throw new IOException("Could not save " + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(go); }
            }
            Debug.Log("[Songfeng] Updated " + names.Length + " UI prefabs.");
        }

        public static bool Apply(GameObject go)
        {
            var skin = new SongfengSkin(go);
            if (!Views.Contains(skin.page)) return false;
            skin.Compose();
            return true;
        }

        void Compose()
        {
            var surfaces = root.GetComponent<UIContentSurfaces>();
            if (surfaces) { surfaces.Clear(); surfaces.enabled = false; }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("Backing") || t.name == "ForgeHeaderLine") t.gameObject.SetActive(false);
                var outline = t.GetComponent<Outline>();
                if (outline) outline.enabled = false;
            }
            switch (page)
            {
                case "MainMenuView": Menu(); break;
                case "SplashView": Splash(); break;
                case "HotUpdateView": Loading(true); break;
                case "LoadingView": Loading(false); break;
                case "TacticalLevelItem": LevelCard(); break;
                case "TacticalBriefingEnemyItem": EnemyChip(); break;
                case "SelectView": Selection(); break;
                case "LevelDetailView": Briefing(); break;
                case "GameIntroView": Tutorial(); break;
                case "TowerCodexItem": TowerCard(); break;
                case "TowerCodexView": TowerBook(); break;
                case "TacticalMonsterItem": MonsterCard(); break;
                case "MonsterCodexView": MonsterBook(); break;
                case "HudView": Battle(); break;
                case "TowerInfoView": Details(); break;
                case "SellConfirmView": Sell(); break;
                case "ConfirmView": Confirm(); break;
                case "TipsView": Tips(); break;
                case "PauseView": Pause(); break;
                case "SettingView": Settings(); break;
                case "LevelClearView": Outcome(); break;
                case "SelectLevelItem": LegacyLevelCard(); break;
                default: throw new InvalidOperationException(page);
            }
            if (page.EndsWith("View") && page != "HotUpdateView" && page != "TipsView")
            {
                var layout = Need<TacticalForgeLayout>(root);
                layout.UseSongfeng = true;
                layout.Refresh();
            }
        }

        static T Need<T>(Transform tr) where T:Component
        {
            var value = tr.GetComponent<T>();
            return value ? value : tr.gameObject.AddComponent<T>();
        }

        RectTransform Node(string path)
        {
            var existing = root.Find(path) as RectTransform;
            if (existing) return existing;
            int slash = path.LastIndexOf('/');
            Transform parent = slash < 0 ? root : Node(path.Substring(0,slash));
            var go = new GameObject(path.Substring(slash+1),typeof(RectTransform));
            go.layer = root.gameObject.layer;
            go.transform.SetParent(parent,false);
            return (RectTransform)go.transform;
        }

        RectTransform Box(string path,float x,float y,float w,float h)
        {
            var tr = Node(path);
            tr.anchorMin = tr.anchorMax = TopLeft;
            tr.pivot = Center;
            tr.sizeDelta = new Vector2(w,h);
            tr.anchoredPosition3D = new Vector3(x+w*.5f,-y-h*.5f,0);
            tr.localScale = Vector3.one;
            tr.localRotation = Quaternion.identity;
            return tr;
        }

        static void Fill(RectTransform tr,float left=0,float top=0,float right=0,float bottom=0)
        {
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = Center;
            tr.offsetMin = new Vector2(left,bottom); tr.offsetMax = new Vector2(-right,-top);
            tr.localScale = Vector3.one;
        }

        static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex,out var c)) throw new ArgumentException(hex);
            return c;
        }

        void Hide(params string[] paths)
        {
            foreach (var path in paths)
            {
                var node = root.Find(path);
                if (node) node.gameObject.SetActive(false);
            }
        }

        void ClearImage(string path)
        {
            var img = Node(path).GetComponent<Image>();
            if (!img) return;
            img.sprite = null; img.color = Color.clear;
        }

        static void Shadow(Image img,float dy=5)
        {
            // Use an ordinary single shadow, never a four-copy Outline on a sliced image.
            var sh = img.GetComponents<Shadow>().FirstOrDefault(c=>!(c is Outline));
            if (!sh) sh = img.gameObject.AddComponent<Shadow>();
            sh.enabled = true;
            sh.effectColor = new Color(.16f,.055f,.012f,.28f);
            sh.effectDistance = new Vector2(0,-dy);
        }

        Image Paint(string path,string key,bool hit = false,float density = 1)
        {
            var tr = Node(path);
            var img = Need<Image>(tr);
            img.enabled = true;
            img.sprite = key == null ? null : SongfengArt.Get(key);
            img.material = null;
            img.color = Color.white;
            img.raycastTarget = hit;
            img.type = img.sprite && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = density;
            img.preserveAspect = false;
            img.fillCenter = true;
            return img;
        }

        Image Art(string path,string key,float x,float y,float w,float h,bool fit = true)
        {
            Box(path,x,y,w,h);
            var img = Paint(path,key);
            img.preserveAspect = fit;
            return img;
        }

        Image Plate(string path,string key,float x,float y,float w,float h,bool hit = false,bool shadow = false)
        {
            Box(path,x,y,w,h);
            float density = key == "meter" ? 145/h : key == "tile" || key == "selected"
                ? Mathf.Clamp(550/Mathf.Min(w,h),1.25f,10) : 226/h;
            var img = Paint(path,key,hit,density);
            if (shadow) Shadow(img,Mathf.Clamp(h*.05f,2,8));
            return img;
        }

        void Divider(string path,float x,float y,float w,float h)
        {
            Art(path,null,x,y,w,h,false).color = Line;
        }

        TMP_Text TextAt(string path,float x,float y,float w,float h,float size,Color color,
            string text=null,TextAlignmentOptions alignment = TextAlignmentOptions.Center,bool wrap=false)
        {
            var tr = Box(path,x,y,w,h);
            var label = Need<TextMeshProUGUI>(tr);
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.enabled = true;
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            // Keep the signed-distance glyph padding inside each label, even in bold Latin text.
            float inset = Mathf.Clamp(size * .14f, 3f, 14f);
            label.margin = new Vector4(inset, 0, inset, 0);
            label.enableAutoSizing = true;
            label.fontSize = size;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(size,Mathf.Max(18,size*.48f));
            label.alignment = alignment;
            label.characterSpacing = 0;
            label.lineSpacing = 0;
            label.color = color;
            label.enableWordWrapping = wrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (text != null) label.text = text;
            return label;
        }

        static Button Click(Image img)
        {
            img.raycastTarget = true;
            var button = Need<Button>(img.transform);
            button.targetGraphic = img;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = Colors();
            return button;
        }

        static ColorBlock Colors()
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1,.96f,.86f,1);
            colors.pressedColor = Hex("E2B576");
            colors.disabledColor = new Color(.63f,.58f,.52f,.83f);
            colors.fadeDuration = .08f;
            return colors;
        }

        Button Action(string path,string key,float x,float y,float w,float h,float size,string icon=null,Color? tint=null)
        {
            var img = Plate(path,key,x,y,w,h,true,true);
            var button = Click(img);
            float pad = Mathf.Min(w*.13f,h*.65f), space = 0;
            if (!string.IsNullOrEmpty(icon))
            {
                space = h*.62f;
                Art(path+"/Symbol",icon,pad*.88f,(h-space)*.46f,space,space);
            }
            var label = TextAt(path+"/Label",pad+space,-h*.025f,w-pad*2-space,h,size,tint ?? (key=="cream"?Ink:Cream));
            label.transform.SetAsLastSibling();
            return button;
        }

        Button Round(string path,string key,float x,float y,float size)
        {
            var img = Art(path,key,x,y,size,size);
            Shadow(img,4);
            Hide(path+"/Label");
            return Click(img);
        }

        void Backdrop(string key)
        {
            var bg = Paint("Bg",key,true);
            Fill(bg.rectTransform);
            if (page != "HotUpdateView")
                Need<UIFullScreenBackground>(bg.transform).CropAnchor = key == "menu" ? new Vector2(.31f, .29f)
                    : key == "loading" ? CanvasArtwork.LoadingAnchor : Center;
            if (key == "courtyard") bg.color = Hex("959A8F");
            if (key == null) bg.color = new Color(.016f,.068f,.047f,.64f);
            var btn = bg.GetComponent<Button>();
            if (btn) btn.transition = Selectable.Transition.None;
            bg.transform.SetAsFirstSibling();
        }

        void CanvasPanel(float w,float h,float offsetY=0)
        {
            width=w; height=h;
            var tr=Node("Panel");
            tr.anchorMin=tr.anchorMax=tr.pivot=Center;
            tr.sizeDelta=new Vector2(w,h);
            tr.anchoredPosition3D=new Vector3(0,-offsetY,0);
            tr.localScale=Vector3.one;
            ClearImage("Panel");
            var fit=tr.GetComponent<UIFitInParent>();
            if (fit) fit.enabled=false;
        }

        void Frame(string title, float w=1824,float h=934,bool modal=false,bool close=true)
        {
            Backdrop(modal?null:"courtyard");
            CanvasPanel(w,h,54);
            var panel = Paint("Panel","panel",true,h>850?1.95f:2.35f);
            Shadow(panel,10);
            if (title!="Title") Hide("Panel/Title");
            float roofW = Mathf.Min(w*.73f,760);
            float roofH = Mathf.Min(roofW*.35f,236);
            float centerY = 29;
            var roof=Art("Panel/Roof","roof",(w-roofW)/2,centerY-roofH*.60f,roofW,roofH,false);
            Shadow(roof,5);
            roof.transform.SetAsFirstSibling();
            if (title.StartsWith("TopBar/"))
            {
                ClearImage("Panel/TopBar");
                Box("Panel/TopBar",0,0,w,90);
            }
            var label=TextAt("Panel/"+title,(w-roofW*.505f)*.5f,centerY-44,roofW*.505f,82,66,Cream);
            label.characterSpacing=4;
            if (close)
            {
                Round("Panel/CloseBtn","close",w-172,-16,124);
                Node("Panel/CloseBtn").SetAsLastSibling();
            }
        }

        void Grid(string path,int columns,float cw,float ch,float sx,float sy)
        {
            var scroll = Node(path).GetComponent<ScrollRect>();
            scroll.horizontal=scroll.vertical=false;
            scroll.inertia=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            ClearImage(path);
            Fill(Node(path+"/Viewport"));
            var items=Node(path+"/Viewport/Content");
            var fitter=items.GetComponent<ContentSizeFitter>();
            if(fitter)fitter.enabled=false;
            Fill(items);
            var grid=Need<GridLayoutGroup>(items);
            grid.enabled=true;
            grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount=columns;
            grid.cellSize=new Vector2(cw,ch);
            grid.spacing=new Vector2(sx,sy);
            grid.startCorner=GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis=GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment=TextAnchor.UpperCenter;
            grid.padding=new RectOffset(0,0,0,0);
        }
    }
}
