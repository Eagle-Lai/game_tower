using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace FTProject.EditorTools
{
    public sealed partial class SongfengSkin
    {
        void RetryArea()
        {
            TextAt("Panel/Empty",width/2-558,353,1116,108,42,Rust);
            Action("Panel/RetryBtn","red",width/2-194,530,388,108,48);
            Hide("Panel/Empty","Panel/RetryBtn");
        }

        void TowerCard()
        {
            ((RectTransform)root).sizeDelta=new Vector2(473,570);
            Fill(Node("Body"));
            Hide("Body/TopBar","Body/Role","Body/DescText","Body/Divider","Body/DetailsBacking");
            Plate("Body/CardBg","tile",0,15,473,548,false,true).transform.SetAsFirstSibling();
            Plate("Body/Grade","meter",98,0,277,75);
            TextAt("Body/TypeName",113,-2,247,72,37,Cream).transform.SetAsLastSibling();
            Art("Body/Plinth","plinth",53,232,367,130);
            Art("Body/Icon",null,90,69,293,220).transform.SetAsLastSibling();
            var card=root.GetComponent<TowerCodexItem>();
            card.ConfigurePortraits(BattlePortraitBaker.TowerSprites());
            card.ApplyPortrait(1);
            string[] rows={"DpsRow","RangeRow","SpeedRow"};
            for(int i=0;i<rows.Length;i++)
            {
                string key="Body/"+rows[i];
                float y=342+43*i;
                if(i>0) Divider(key+"Line",72,y,329,1.3f);
                TextAt(key,68,y,185,43,32,Ink,null,TextAlignmentOptions.Left);
                TextAt(key+"Value",255,y,150,43,33,Ink,null,TextAlignmentOptions.Right);
            }
            Plate("Body/Price","cream",119,475,235,66);
            Art("Body/Price/Gold","coin",36,3,56,56);
            TextAt("Body/PriceRow",212,472,105,66,38,Brown).transform.SetAsLastSibling();
        }

        void TowerBook()
        {
            Frame("CodexTitle",1640);
            Hide("Panel/List");
            const float stripWidth = 1470;
            Box("Panel/Tabs",85,111,stripWidth,98);
            float slot = stripWidth / TowerPresentation.KindCount;
            for (int i=0;i<TowerPresentation.KindCount;i++)
            {
                string path="Panel/Tabs/Type"+i;
                Action(path,"cream",i*slot+5,4,slot-10,90,36);
                Plate(path+"/Selected","jade",0,0,slot-10,90).transform.SetAsFirstSibling();
                Hide(path+"/Selected");
                var loc=Node(path+"/Label").GetComponent<TextLocalizer>();
                if(loc)loc.enabled=false;
            }
            Box("Panel/Cards",85,211,1470,575);
            Grid("Panel/Cards",3,473,570,16,0);
            TextAt("Panel/Description",123,771,1394,48,30,Brown);
            Pager(529,810,582);
            Action("Panel/CompareBtn","jade",1194,815,302,86,36);
            RetryArea();
            root.GetComponent<TowerCodexView>().Configure(AssetDatabase.LoadAssetAtPath<GameObject>(PathOf("TowerCodexItem")));
        }

        void MonsterCard()
        {
            ((RectTransform)root).sizeDelta=new Vector2(288,293);
            Click(Plate("Body","tile",0,0,288,293,true,true));
            Plate("Body/Selected","selected",0,0,288,293).transform.SetAsFirstSibling();
            Hide("Body/Details","Body/Selected");
            var icon=Art("Body/Portrait",null,18,12,252,199);
            Shadow(icon,2);
            Plate("Body/NameBand","cream",26,208,236,66);
            TextAt("Body/Label",49,203,190,69,34,Ink).transform.SetAsLastSibling();
        }

        void MonsterBook()
        {
            Frame("Title");
            Hide("Panel/Stats","Panel/PageBand","Panel/PageText","Panel/LeftBtn","Panel/RightBtn");
            var scroll=Box("Panel/Grid",94,126,906,748).GetComponent<ScrollRect>();
            Grid("Panel/Grid",3,288,293,12,16);
            scroll.vertical=scroll.inertia=true;
            scroll.content.anchorMin=TopLeft;
            scroll.content.pivot=new Vector2(.5f,1);
            Divider("Panel/Divider",1024,141,3,689);
            Art("Panel/Garden","garden",1083,86,583,547);
            var portrait=Art("Panel/Portrait",null,1185,187,389,354);
            portrait.transform.SetAsLastSibling();
            Shadow(portrait,4);
            Plate("Panel/Garden/NameBand","jade",129,468,325,83);
            TextAt("Panel/Name",1242,551,267,83,39,Cream).transform.SetAsLastSibling();
            Box("Panel/Attributes",1052,652,674,223);
            string[] keys={"Health","Speed","Defense","Reward"};
            string[] icons={"heart","speed","armor","coin"};
            for(int i=0;i<keys.Length;i++)
            {
                string path="Panel/Attributes/"+keys[i];
                Plate(path,"tile",i%2*343,i/2*110,337,107,false,true).pixelsPerUnitMultiplier=6f;
                Art(path+"/Symbol",icons[i],20,20,66,66);
                TextAt(path+"/Label",81,10,220,38,27,Brown);
                TextAt(path+"/Value",76,46,247,45,32,Ink);
            }
            RetryArea();
            root.GetComponent<MonsterCodexView>().Configure(AssetDatabase.LoadAssetAtPath<GameObject>(PathOf("TacticalMonsterItem")));
        }
    }
}
