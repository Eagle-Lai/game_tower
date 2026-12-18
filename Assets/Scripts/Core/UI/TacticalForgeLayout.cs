using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Shared production layout for authored Tactical Forge prefabs. No visual objects are created at runtime.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class TacticalForgeLayout : MonoBehaviour
    {
        public const float BattleSideInset = 56;
        public const float BattleVerticalInset = 164;
        [SerializeField] private bool useSongfeng;
        public bool UseSongfeng { get => useSongfeng; set => useSongfeng = value; }
        private Vector2 _size;
        private RectTransform _root;
        private string _page;
        private Rect _safeArea;
        private bool _sidePanel;

        internal void SetBattleSidePanel(bool visible)
        {
            if (_sidePanel == visible) return;
            _sidePanel = visible;
            Refresh();
        }
        private void OnEnable() { Refresh(true); }
        private void OnDisable()
        {
            if (Application.isPlaying && _page == "HudView" && CameraController.Instance != null)
                CameraController.Instance.SetDisplayArea(new Rect(0, 0, 1, 1));
        }
        private void LateUpdate() { Refresh(false); }
        public void Refresh(bool force = true)
        {
            if (_root == null) _root = transform as RectTransform;
            if (_root == null || _root.rect.width <= 0 || _root.rect.height <= 0) return;
            Vector2 size = _root.rect.size;
            if (force || _page == null) _page = gameObject.name.Replace("(Clone)", "");
            if (!force && size == _size && Screen.safeArea == _safeArea) return;
            _size = size;
            _safeArea = Screen.safeArea;
            float w = size.x, h = size.y;
            if (useSongfeng)
            {
                if (_page == "HudView") FitBattleDisplay(w, h);
                SongfengLayout.Refresh(_root, _page);
                return;
            }
            bool narrow = w / h < 1.5f;
            switch (_page)
            {
                case "SelectView":
                    Header(w,"Title");
                    float gridW = (w-160)*.5f;
                    Put("Panel/Summary",64,175,gridW,60);
                    Put("Panel/Grid",64,255,gridW,h-350);
                    Put("Panel/Preview",w*.5f+16,204,gridW,h-284);
                    float pw = gridW;
                    Put("Panel/Preview/Name",12,0,pw-24,65);
                    float mapHeight = Mathf.Clamp((h-520)*.65f,180,380);
                    float actionY = h-402;
                    Put("Panel/Preview/Map",12,85,pw-24,mapHeight);
                    Put("Panel/Preview/Stats",12,mapHeight+105,pw-24,Mathf.Max(72,actionY-mapHeight-125));
                    Put("Panel/Preview/BriefingBtn",12,actionY,pw-24,96);
                    Transform content = transform.Find("Panel/Grid/Viewport/Content");
                    if (content != null)
                    {
                        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
                        int columns = narrow ? 4 : 5;
                        grid.constraintCount = columns;
                        grid.cellSize = new Vector2((gridW-16*(columns-1)-8)/columns,140);
                    }
                    break;
                case "LevelDetailView":
                    Header(w,"DetailTitle");
                    float left = (w-160)*.5f, rightX = w*.5f+16, rightW = left;
                    float bodyHeight = h-369;
                    float detailScale = Mathf.Min(1,bodyHeight/650);
                    float mapH = bodyHeight*.60f;
                    Put("Panel/LevelName",245,114,w-400,42);
                    Put("Panel/Map",64,200,left,mapH);
                    Put("Panel/RatingTarget",64,220+mapH,left,bodyHeight-mapH-20);
                    for(int i=0;i<5;i++) Put("Panel/Star"+(i+1),rightX+16+i*56*detailScale,200,44*detailScale,44*detailScale);
                    Put("Panel/BestStarText",rightX,200+60*detailScale,rightW,64*detailScale);
                    for(int i=0;i<6;i++) Put("Panel/Info"+(i+1),rightX+(i%2)*(rightW+16)/2,200+(140+(i/2)*66)*detailScale,(rightW-16)/2,60*detailScale);
                    Put("Panel/EnemyLabel",rightX,200+350*detailScale,rightW,52*detailScale);
                    Put("Panel/EnemyIcons",rightX,200+404*detailScale,rightW,156*detailScale);
                    Put("Panel/EnemyPortraits",rightX,200+404*detailScale,rightW,156*detailScale);
                    var enemyGrid=transform.Find("Panel/EnemyPortraits/Viewport/Content").GetComponent<GridLayoutGroup>();
                    enemyGrid.cellSize=new Vector2(156*detailScale,140*detailScale);
                    enemyGrid.spacing=new Vector2(12*detailScale,0);
                    Put("Panel/PlayBtn",rightX,h-145,rightW,96);
                    Put("Panel/ReplayBtn",64,h-145,left*.49f,90);
                    Put("Panel/IntroBtn",64+left*.51f,h-145,left*.49f,90);
                    Put("Panel/LockReason",rightX,200+574*detailScale,rightW,65*detailScale);
                    break;
                case "HudView":
                    float toolsX = w - 732;
                    float statusScale = Mathf.Min(1, (toolsX - 104) / 620);
                    Put("Bg_Gold",56,40,200*statusScale,72);
                    Put("Bg_Hp",72+200*statusScale,40,220*statusScale,72);
                    float roundLeft = 88+420*statusScale;
                    float roundWidth = Mathf.Min(320, toolsX-24-roundLeft);
                    float roundX = Mathf.Clamp(w*.5f-roundWidth*.5f,roundLeft,toolsX-24-roundWidth);
                    Put("Bg_Round",roundX,40,roundWidth,72);
                    Put("Btn_Pause",toolsX,36,140,78);
                    Put("Btn_RestartWave",toolsX+152,36,168,78);
                    Put("Btn_PreviousWave",toolsX+332,36,188,78);
                    Put("Btn_Intro",w-200,36,144,78);
                    for(int i=0;i<3;i++)
                        Put(new[]{"Btn_Tower_Normal","Btn_Tower_Power","Btn_Tower_Retard"}[i],56+i*164,h-152,148,104);
                    Put("SpeedButton",w-390,h-136,144,88); Put("StartButton",w-230,h-136,174,88);
                    FitBattleDisplay(w,h);
                    break;
                case "TowerInfoView":
                    // Details are an explicit modal opened by More, never a reserved battle rail.
                    float tw = Mathf.Min(940,w-96), th = Mathf.Min(650,h-96);
                    Put("Panel",(w-tw)*.5f,(h-th)*.5f,tw,th);
                    Put("Panel/Title",36,30,tw-220,72);
                    Put("Panel/TowerIcon",40,142,220,220);
                    Put("Panel/Stats",300,142,tw-340,150);
                    Put("Panel/UpgradeInfo",300,302,tw-340,198);
                    Put("Panel/UpgradeBtn",36,th-124,(tw-88)*.5f,88);
                    Put("Panel/SellBtn",tw*.5f+8,th-124,(tw-88)*.5f,88);
                    Put("Panel/RangeBtn",40,390,220,76);
                    Put("Panel/CloseBtn",tw-172,30,136,72);
                    break;
                case "LevelClearView":
                    float contentW = Mathf.Min(w-144,1440); float cx=(w-contentW)/2;
                    Put("Panel/ResultSurface",cx,56,contentW,h-112);
                    Put("Panel/Title",cx+48,82,contentW-96,84);
                    transform.Find("Panel/Title").GetComponent<TMP_Text>().alignment=TextAlignmentOptions.Center;
                    Put("Panel/ForgeHeaderLine",cx+48,182,contentW-96,2);
                    Put("Panel/LevelName",cx+48,198,contentW-96,50);
                    // Reserve the footer first; scale row allocation, never let content enter it.
                    float footerY = h - 180, resultY = 262;
                    float rowScale = Mathf.Min(1, Mathf.Max(.01f, (footerY - 24 - resultY) / 578f));
                    float rowGap = 12 * rowScale;
                    Put("Panel/Stars",cx,resultY,contentW,90*rowScale); resultY += 90*rowScale+rowGap;
                    Put("Panel/StarDetail",cx,resultY,contentW,48*rowScale); resultY += 48*rowScale+rowGap;
                    Put("Panel/RecordTip",cx,resultY,contentW,48*rowScale); resultY += 48*rowScale+rowGap;
                    Put("Panel/Stats",cx,resultY,contentW,60*rowScale); resultY += 60*rowScale+rowGap;
                    Put("Panel/RatingTimes",cx,resultY,contentW,52*rowScale); resultY += 52*rowScale+rowGap;
                    Put("Panel/RatingContext",cx,resultY,contentW,78*rowScale); resultY += 78*rowScale+rowGap;
                    Put("Panel/RatingReasons",cx,resultY,contentW,Mathf.Max(1,footerY-24-resultY));
                    float buttonW=(contentW-144)/3;
                    Put("Panel/RetryBtn",cx+48,footerY,buttonW,88);
                    Put("Panel/SelectBtn",cx+72+buttonW,footerY,buttonW,88);
                    Put("Panel/NextBtn",cx+96+buttonW*2,footerY,buttonW,88);
                    break;
            }
            var surfaces=GetComponent<UIContentSurfaces>();
            if(surfaces!=null)surfaces.Refresh();
        }
        private void FitBattleDisplay(float width,float height)
        {
            if (!Application.isPlaying || CameraController.Instance == null) return;
            // Equal top/bottom gutters keep the board centered. Selection never changes framing.
            var canvas=GetComponentInParent<Canvas>();
            Camera uiCamera=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            float k = useSongfeng ? Mathf.Min(width / 1920, height / 1080, 1) : 1;
            float top = BattleVerticalInset * k;
            float right = (_sidePanel ? 510 : BattleSideInset) * k;
            Vector3 a=_root.TransformPoint(new Vector3(_root.rect.xMin+BattleSideInset*k,_root.rect.yMin+top,0));
            Vector3 b=_root.TransformPoint(new Vector3(_root.rect.xMax-right,_root.rect.yMax-top,0));
            Vector2 low=RectTransformUtility.WorldToScreenPoint(uiCamera,a);
            Vector2 high=RectTransformUtility.WorldToScreenPoint(uiCamera,b);
            if(Screen.width>0 && Screen.height>0)
                CameraController.Instance.SetDisplayArea(Rect.MinMaxRect(low.x/Screen.width,low.y/Screen.height,high.x/Screen.width,high.y/Screen.height),true);
        }
        private void Header(float w,string title)
        {
            Put("Panel/CloseBtn",64,40,148,76);
            Put("Panel/"+title,245,45,w-480,76);
            Put("Panel/ForgeHeaderLine",64,164,w-128,2);
        }
        private void Put(string path,float x,float y,float w,float h)
        {
            RectTransform rect=transform.Find(path) as RectTransform;
            if(rect==null)return;
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(Mathf.Max(1,w),Mathf.Max(1,h));rect.localScale=Vector3.one;
        }
    }
}
