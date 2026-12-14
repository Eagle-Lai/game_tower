using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.EditorTools
{
    public sealed partial class SongfengSkin
    {
        void Brand(float x,float y,float w)
        {
            Plate("Panel/BrandPlate","jade",x+w*.02f,y+w*.06f,w*.96f,w*.207f,false,true);
            var logo = Art("Panel/Logo","wordmark",x,y,w,w/3);
            Shadow(logo,8);
            TextAt("Panel/GameTitle",x+w*.09f,y+w*.07f,w*.82f,w*.178f,98,Cream);
            Node("Panel/GameTitle").SetAsLastSibling();
            Hide("Panel/Subtitle","Panel/Title","Panel/BrandPlate","Panel/GameTitle");
            logo.gameObject.SetActive(true);
        }

        void Menu()
        {
            Backdrop("menu");
            CanvasPanel(1920,1080);
            Hide("MenuShade","Panel/ContinueBtn");
            Brand(902,151,985);
            Plate("Panel/StatBg","meter",1082,477,630,88,false,true);
            Art("Panel/StatBg/Star","star",42,7,70,70);
            TextAt("Panel/StatBg/StarText",114,1,145,78,40,Cream);
            Divider("Panel/StatBg/Rule",287,23,2,38);
            TextAt("Panel/StatBg/ClearText",309,1,276,78,39,Cream);
            Action("Panel/StartBtn","red",1019,585,756,178,88);
            void Book(string path, float x, string asset)
            {
                Action(path,"cream",x,802,441,135,46);
                var model=Art(path+"/Symbol",null,37,9,112,111);
                model.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(asset);
                if (!model.sprite) throw new System.IO.FileNotFoundException(asset);
                Shadow(model,3);
                TextAt(path+"/Label",145,-3,251,135,45,Ink);
            }
            Book("Panel/CodexBtn",945,BattlePortraitBaker.PortraitPath(1,3));
            Book("Panel/MonsterCodexBtn",1401,TacticalForgePrefabBuilder.Art+"/Portraits/Enemy_RoyalBoar.png");
            Round("Panel/SettingBtn","gear",1637,9,130);
            Round("Panel/QuitBtn","quit",1766,9,130);
            TextAt("Panel/Version",945,1007,895,50,24,Cream,null,TextAlignmentOptions.Right);
        }

        void Splash()
        {
            Backdrop("splash");
            CanvasPanel(1920,1080);
            Brand(393,361,1134);
            Plate("Panel/StatePlate","meter",714,953,492,87,false,true);
            TextAt("Panel/LoadingDots",733,950,454,88,41,Cream).transform.SetAsLastSibling();
            TextAt("Panel/Version",1440,991,405,54,24,Cream,null,TextAlignmentOptions.Right);
        }

        void Loading(bool boot)
        {
            Backdrop("loading");
            CanvasPanel(1920,1080);
            Hide("Panel/Title","Panel/Subtitle","Panel/Logo","Panel/GameTitle","Panel/HotTitle");
            string bar="Panel/ProgressBar";
            Box(bar,boot?460:375,boot?802:821,boot?1000:1170,96);
            Plate(bar+"/Track","meter",0,0,boot?1000:1170,96,false,true);
            var fill=Plate(bar+"/Fill","knob",0,0,900,56).rectTransform;
            fill.pivot=new Vector2(0,.5f);
            fill.anchoredPosition=new Vector2(18,-46);
            fill.sizeDelta=new Vector2(0,56);
            Hide(bar+"/Glow");
            if (boot)
            {
                TextAt("Panel/PhaseText",224,730,1472,74,51,Cream);
                TextAt("Panel/PercentText",460,893,1000,51,32,Gold);
                TextAt("Panel/SizeText",340,945,620,43,29,Cream,string.Empty);
                TextAt("Panel/SpeedText",960,945,620,43,29,Cream,string.Empty);
                TextAt("Panel/DetailText",342,992,1236,51,30,Cream,string.Empty);
                Plate("Panel/FailPlate","meter",192,538,1536,174,false,true);
                TextAt("Panel/FailText",260,556,1400,132,34,Gold,null,TextAlignmentOptions.Center,true)
                    .transform.SetAsLastSibling();
                Hide("Panel/FailText","Panel/FailPlate");
                Box("Panel/BtnGroup",1480,804,310,90);
                foreach(var button in new[]{"PauseBtn","ResumeBtn","RetryBtn"})
                    Action("Panel/BtnGroup/"+button,"red",0,0,310,90,40);
            }
            else
            {
                TextAt("Panel/StatusText",200,729,1520,92,55,Cream,null,TextAlignmentOptions.Center,true);
                TextAt("Panel/PercentText",866,908,188,55,40,Gold);
                TextAt("Panel/TipText",216,966,1488,65,36,Cream);
                Action("Panel/RetryBtn","red",1555,822,312,95,42);
                Action("Panel/ReturnBtn","jade",53,822,312,95,42);
                Hide("Panel/RetryBtn","Panel/ReturnBtn");
            }
        }
    }
}
