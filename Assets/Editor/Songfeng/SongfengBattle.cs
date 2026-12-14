using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace FTProject.EditorTools
{
    public sealed partial class SongfengSkin
    {
        void Battle()
        {
            Hide("TopBar","BottomBar","TowerActions","TowerBuildMenu");
            void Status(string name, string icon, float w)
            {
                string key="Bg_"+name;
                Plate(key,"meter",0,0,w,84,false,true);
                Art(key+"/Symbol",icon,19,10,62,62);
                TextAt(key+"/"+name+"Text",83,-1,w-109,80,40,Cream);
            }
            Status("Gold","coin",211);
            Status("Hp","heart",228);
            var roof=Art("Bg_Round","roof",0,0,432,128,false);
            Shadow(roof,5);
            TextAt("Bg_Round/RoundText",107,43,218,68,37,Cream).fontSizeMin=16;
            Action("Btn_Pause","meter",0,0,153,81,29);
            Art("Btn_Pause/Symbol","hold",14,18,40,41);
            Art("Btn_Pause/Resume","start",14,18,40,41);
            TextAt("Btn_Pause/Label",49,-2,92,81,29,Cream).fontSizeMin=14;
            Hide("Btn_Pause/Resume");
            void WaveControl(string id, string badge)
            {
                Action(id,"meter",0,0,202,81,28);
                Art(id+"/Symbol",badge,13,16,45,46);
                TextAt(id+"/Label",55,-2,134,81,28,Cream).fontSizeMin=15;
            }
            WaveControl("Btn_RestartWave","retry");
            WaveControl("Btn_PreviousWave","back");
            Action("Btn_Intro","meter",0,0,151,81,29,"menuIcon");
            for(int i=1;i<=3;i++)
            {
                string kind=TowerCodexItem.IconSuffix(i);
                string key="Btn_Tower_"+kind;
                Click(Plate(key,"tile",0,0,165,146,true,true));
                var icon=Art(key+"/Image",null,13,-44,139,139);
                icon.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_UIAssets/UI/UI_TowerIcon_"+kind+".png");
                Shadow(icon,4);
                Plate(key+"/PriceBg","meter",18,83,129,56);
                Art(key+"/PriceBg/Coin","coin",12,5,44,44);
                TextAt(key+"/PriceText",70,83,60,51,32,Cream).transform.SetAsLastSibling();
            }
            Action("SpeedButton","selected",0,0,162,100,44);
            Action("StartButton","red",0,0,348,119,49,"start");
            Plate("StartButton/Running","jade",0,0,348,119).transform.SetAsFirstSibling();
            Hide("StartButton/Running");
            RingMenus();
            SongfengLayout.PlaceHud((RectTransform)root,1);
        }

        void RingMenus()
        {
            foreach(var ring in new[]{"TowerActions","TowerBuildMenu"})
            {
                var shade=Node(ring+"/Backdrop").GetComponent<Image>();
                shade.color=new Color(.01f,.31f,.23f,.25f);
                shade.raycastTarget=false;
            }
            for(int i=0;i<3;i++)
            {
                string b="TowerBuildMenu/BuildBtn_"+TowerCodexItem.IconSuffix(i+1);
                var face=Paint(b,"tile",true,4.7f);
                Click(face);
                Shadow(face,4);
                Hide(b+"/IconWell");
                var art=Art(b+"/Icon",null,29,-5,66,68);
                art.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(BattlePortraitBaker.BuildPath(i+1));
                Shadow(art,3);
                TextAt(b+"/Label",7,53,110,38,23,Ink).fontSizeMin=14;
                Plate(b+"/PriceBadge","meter",12,84,100,36);
                Art(b+"/PriceMark","coin",21,88,28,28).transform.SetAsLastSibling();
                TextAt(b+"/PriceText",46,81,53,40,25,Cream).transform.SetAsLastSibling();
                string a="TowerActions/"+new[]{"UpgradeBtn","SellBtn","MoreBtn"}[i];
                var plate=Paint(a,"selected",true,4.7f);
                Click(plate);
                Shadow(plate,5);
                Art(a+"/Icon",new[]{"upgrade","coins","menuIcon"}[i],34,i==2?12:5,56,48);
                TextAt(a+"/Label",9,i==2?58:44,106,41,25,Cream).fontSizeMin=15;
                if (i<2) TextAt(a+"/PriceText",12,75,100,40,25,Gold);
            }
        }

        void Details()
        {
            Backdrop(null);
            Node("Bg").GetComponent<Image>().color=Color.clear;
            CanvasPanel(710,704);
            Shadow(Paint("Panel","panel",true,2.9f),8);
            Plate("Panel/Band","jade",153,-40,404,103,false,true).transform.SetAsFirstSibling();
            TextAt("Panel/Title",193,-41,324,103,48,Cream);
            Round("Panel/CloseBtn","close",592,-20,105);
            Art("Panel/TowerIcon",null,94,58,210,207);
            Art("Panel/Arrow","arrow",316,125,78,62);
            Art("Panel/NextIcon",null,406,58,210,207);
            var portraits=BattlePortraitBaker.TowerSprites();
            root.GetComponent<TowerInfoView>().ConfigurePortraits(portraits);
            Node("Panel/TowerIcon").GetComponent<Image>().sprite=portraits[0];
            Node("Panel/NextIcon").GetComponent<Image>().sprite=portraits[3];
            Hide("Panel/Stats");
            for(int i=0;i<5;i++)
            {
                string path="Panel/Row"+i;
                float y=263+i*47;
                Box(path,72,y,566,47);
                if(i%2==0) Art(path+"/Strip",null,0,0,566,47,false).color=Hex("EAC57559");
                TextAt(path+"/Label",16,0,200,46,31,Brown,null,TextAlignmentOptions.Left);
                TextAt(path+"/Current",215,0,136,46,32,Ink);
                Art(path+"/Arrow","arrow",357,9,38,30);
                TextAt(path+"/Next",402,0,150,46,33,Hex("21754C"));
            }
            TextAt("Panel/UpgradeInfo",66,496,578,35,27,Rust);
            Action("Panel/RangeBtn","cream",194,527,322,65,29);
            Plate("Panel/RangeBtn/Check","selected",40,11,45,43);
            Art("Panel/RangeBtn/Check/Tick","check",6,4,34,32);
            TextAt("Panel/RangeBtn/Label",90,0,196,61,29,Ink);
            Action("Panel/SellBtn","jade",51,593,288,89,35);
            Action("Panel/UpgradeBtn","red",353,593,306,89,35);
        }

        void Sell()
        {
            Frame("TopBar/SellTitle",1024,723,true);
            Action("Panel/CancelBtn","jade",109,549,385,119,53);
            Action("Panel/ConfirmBtn","cream",522,549,395,119,51,null,Rust);
            var tower=Art("Panel/TowerIcon",null,191,100,224,210);
            var portraits=BattlePortraitBaker.TowerSprites();
            root.GetComponent<SellConfirmView>().ConfigurePortraits(portraits);
            tower.sprite=portraits[0];
            Shadow(tower,5);
            Art("Panel/Arrow","arrow",470,164,92,78);
            Art("Panel/Coins","coins",603,105,244,197);
            TextAt("Panel/TowerName",126,304,762,52,36,Brown);
            Plate("Panel/Refund","cream",192,358,640,94).transform.SetAsFirstSibling();
            TextAt("Panel/RefundLabel",269,359,273,87,46,Ink);
            TextAt("Panel/RefundValue",550,354,182,91,62,Rust);
            TextAt("Panel/WarnText",100,458,824,81,34,Rust,null,TextAlignmentOptions.Center,true);
        }

        void Confirm()
        {
            Frame("TopBar/BodyTitle",1164,667,true);
            foreach(string symbol in new[]{"retry","quit","gear","back","check","lock"})
                Art("Panel/Sign/"+symbol,symbol,0,0,180,180).gameObject.SetActive(symbol=="retry");
            Box("Panel/Sign",492,101,180,180);
            TextAt("Panel/BodyText",128,275,908,166,45,Ink,null,TextAlignmentOptions.Center,true);
            Divider("Panel/Rule",178,454,808,2);
            Action("Panel/CancelBtn","jade",135,486,420,118,52);
            Action("Panel/ConfirmBtn","cream",603,486,429,118,51,null,Rust);
        }

        void Tips()
        {
            var bar=Node("TipBar");
            bar.pivot=Center;
            bar.anchorMin=bar.anchorMax=new Vector2(.5f,1);
            bar.sizeDelta=new Vector2(1020,93);
            bar.anchoredPosition=new Vector2(0,-153);
            var img=Paint("TipBar","meter",false,2.2f);
            img.color=new Color(1,1,1,.95f);
            var label=TextAt("TipBar/TipText",0,0,1020,90,35,Cream);
            Fill(label.rectTransform,52,-4,52,0);
        }
    }
}
