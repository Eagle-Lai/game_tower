using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.EditorTools
{
    public sealed partial class SongfengSkin
    {
        void Pager(float x,float y,float w)
        {
            Round("Panel/LeftBtn","previous",x,y,104).gameObject.SetActive(true);
            Round("Panel/RightBtn","next",x+w-104,y,104).gameObject.SetActive(true);
            Plate("Panel/PageBand","cream",x+109,y+8,w-218,88).transform.SetAsFirstSibling();
            TextAt("Panel/PageText",x+139,y+6,w-278,86,40,Ink).gameObject.SetActive(true);
        }

        void Map(string path,float x,float y,float w)
        {
            float h=w*9/16;
            var frame = Plate(path+"Frame","selected",x-14,y-14,w+28,h+28,false,true);
            frame.pixelsPerUnitMultiplier=2.8f;
            frame.transform.SetAsFirstSibling();
            var map=Box(path,x,y,w,h).GetComponent<LevelMapPreviewGraphic>();
            map.raycastTarget=false;
            map.CornerRadius=30;
        }

        void LegacyLevelCard()
        {
            Click(Paint("Body","selected",true,1.9f));
            var label=Node("Body/Label").GetComponent<TMP_Text>();
            label.font=font;label.fontSharedMaterial=font.material;label.color=Cream;
            Paint("Body/MapPreview","tile",false,2.4f);
            Paint("Body/MapPreview/Placeholder","courtyard").preserveAspect=true;
        }

        void LevelCard()
        {
            ((RectTransform)root).sizeDelta=new Vector2(253,245);
            var body=Plate("Body","tile",0,0,253,245,true,true);
            Click(body);
            Plate("Body/Selected","selected",0,0,253,245).transform.SetAsFirstSibling();
            Hide("Body/Selected");
            TextAt("Body/Label",17,8,219,140,110,Ink);
            Art("Body/Lock","lock",88,141,77,77);
            Box("Body/Stars",16,152,221,61);
            for (int i=0;i<5;i++) Art("Body/Stars/Star"+i,"star",i*42,0,53,53);
        }

        void Selection()
        {
            Frame("Title");
            Hide("Panel/List");
            Divider("Panel/Divider",894,144,3,683);
            Plate("Panel/StarsBand","meter",131,112,330,92,false,true);
            Art("Panel/StarsBand/Star","star",37,8,71,71);
            TextAt("Panel/TotalStars",243,110,179,88,41,Cream);
            Plate("Panel/SummaryBand","meter",485,112,330,92,false,true).transform.SetAsFirstSibling();
            TextAt("Panel/Summary",515,110,270,88,39,Cream);
            Box("Panel/Grid",82,237,794,527);
            Grid("Panel/Grid",3,253,245,10,14);
            Pager(223,766,501);
            Box("Panel/Preview",929,94,803,800);
            Plate("Panel/Preview/NameBand","jade",186,0,433,88,false,true).transform.SetAsFirstSibling();
            TextAt("Panel/Preview/Name",234,-2,338,84,48,Cream);
            Map("Panel/Preview/Map",24,105,756);
            Plate("Panel/Preview/StatsBand","meter",63,557,677,79).transform.SetAsFirstSibling();
            TextAt("Panel/Preview/Stats",100,555,603,78,33,Cream);
            Action("Panel/Preview/BriefingBtn","red",76,650,652,126,56);
        }

        void EnemyChip()
        {
            ((RectTransform)root).sizeDelta=new Vector2(245,150);
            var bg=Need<Image>(root);
            bg.sprite=SongfengArt.Get("tile");bg.type=Image.Type.Sliced;bg.color=Color.white;
            bg.pixelsPerUnitMultiplier=4.5f;
            bg.raycastTarget=true;
            var icon=Art("Icon",null,37,4,171,108);
            icon.preserveAspect=true;
            Shadow(icon,4);
            TextAt("Label",24,105,197,35,27,Ink);
        }

        void Briefing()
        {
            Frame("DetailTitle");
            Hide("Panel/TopBar","Panel/LevelName");
            Map("Panel/Map",170,113,672);
            Divider("Panel/Divider",920,128,3,407);
            Plate("Panel/BestBand","cream",136,494,741,76).transform.SetAsFirstSibling();
            for(int i=0;i<5;i++) Art("Panel/Star"+(i+1),"star",181+63*i,495,72,72);
            TextAt("Panel/BestStarText",509,493,317,72,31,Ink);
            string[] icons={"wave","time","coin","heart","combat","time"};
            int[] order={5,1,3,4,6,2};
            for(int i=0;i<order.Length;i++)
            {
                string key="Panel/Info"+order[i];
                float y=107+70*i;
                Plate(key+"Band","cream",991,y,686,71).transform.SetAsFirstSibling();
                Art(key+"Icon",icons[order[i]-1],1067,y+4,62,62);
                TextAt(key,1166,y-2,441,68,34,Ink,null,TextAlignmentOptions.Left);
            }
            TextAt("Panel/RatingTarget",955,531,754,58,22,Brown,null,TextAlignmentOptions.Center,true);
            Divider("Panel/Line",138,620,1540,3);
            Plate("Panel/EnemyBand","jade",668,583,486,77);
            TextAt("Panel/EnemyLabel",718,580,386,76,38,Cream).transform.SetAsLastSibling();
            TextAt("Panel/EnemyIcons",165,667,1494,142,30,Ink,null,TextAlignmentOptions.Center,true);
            Box("Panel/EnemyPortraits",148,662,1528,155);
            ClearImage("Panel/EnemyPortraits");
            var scroll=Node("Panel/EnemyPortraits").GetComponent<ScrollRect>();
            scroll.horizontal=true;scroll.vertical=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            Fill(Node("Panel/EnemyPortraits/Viewport"));
            var items=Node("Panel/EnemyPortraits/Viewport/Content");
            items.anchorMin=new Vector2(0,0);items.anchorMax=new Vector2(0,1);
            items.pivot=new Vector2(0,.5f);items.anchoredPosition=Vector2.zero;items.sizeDelta=Vector2.zero;
            var grid=items.GetComponent<GridLayoutGroup>();
            grid.constraint=GridLayoutGroup.Constraint.FixedRowCount;grid.constraintCount=1;
            grid.cellSize=new Vector2(245,150);grid.spacing=new Vector2(11,0);grid.padding=new RectOffset();
            var fit=items.GetComponent<ContentSizeFitter>();
            fit.enabled=true;
            fit.horizontalFit=ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit=ContentSizeFitter.FitMode.Unconstrained;
            Action("Panel/IntroBtn","jade",260,814,376,91,40);
            Action("Panel/PlayBtn","red",674,812,480,96,44);
            Action("Panel/ReplayBtn","cream",1194,814,376,91,38);
            TextAt("Panel/LockReason",685,817,794,80,40,Rust);
        }

        void Tutorial()
        {
            Frame("Title");
            var art=Art("Panel/Guide","guide",74,133,935,623);
            Shadow(art,7);
            for(int i=0;i<4;i++)
            {
                float y=158+150*i;
                var band=Plate("Panel/Step"+i,"cream",1026,y,708,130,false,true);
                band.transform.SetAsFirstSibling();
                Plate("Panel/Step"+i+"/Seal","meter",16,9,108,109);
                TextAt("Panel/Step"+i+"/Index",18,9,104,104,49,Cream,(i+1).ToString());
                TextAt("Panel/Info"+(i+1),1161,y+9,509,108,39,Ink,null,TextAlignmentOptions.Left,true);
            }
            Action("Panel/BackBtn","jade",652,762,520,115,48);
        }
    }
}
