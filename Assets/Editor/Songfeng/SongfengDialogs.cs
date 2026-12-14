using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.EditorTools
{
    public sealed partial class SongfengSkin
    {
        void Pause()
        {
            Frame("Title",1070,828,true,false);
            var left=Art("Panel/BlossomLeft","flowers",48,50,335,129,false);
            var right=Art("Panel/BlossomRight","flowers",686,50,335,129,false);
            right.rectTransform.localScale=new Vector3(-1,1,1);
            left.transform.SetAsFirstSibling();
            right.transform.SetAsFirstSibling();
            Action("Panel/ResumeBtn","red",206,161,658,156,68,"start");
            Action("Panel/SettingsBtn","jade",225,333,620,130,54,"gear");
            Action("Panel/RestartBtn","cream",225,486,620,125,49,"retry");
            Action("Panel/QuitBtn","cream",225,633,620,125,49,"back");
            Node("Panel/QuitBtn/Label").GetComponent<TextLocalizer>().Key="Back to map";
        }

        void Settings()
        {
            Frame("Title",1192,844,true);
            Plate("Panel/LanguagePlate","jade",128,124,297,100,false,true).transform.SetAsFirstSibling();
            TextAt("Panel/LanguageText",173,124,207,96,44,Cream);
            string drop="Panel/LanguageDropdown";
            Plate(drop,"cream",460,124,598,100,true,true);
            Node(drop).GetComponent<TMP_Dropdown>().colors=Colors();
            TextAt(drop+"/Label",95,0,368,96,41,Ink);
            Hide(drop+"/Arrow");
            Art(drop+"/Down","down",472,23,54,54);
            string template=drop+"/Template";
            Paint(template,"tile",true,3.8f);
            Node(template).sizeDelta=new Vector2(0,254);
            var content=Node(template+"/Viewport/Content");
            content.sizeDelta=new Vector2(0,102);
            string option=template+"/Viewport/Content/Item";
            Node(option).sizeDelta=new Vector2(0,76);
            Node(option).GetComponent<Toggle>().colors=Colors();
            Paint(option+"/Item Background",null,true).color=Hex("FFF0CD");
            Fill(Node(option+"/Item Background"),24,0,24,0);
            Paint(option+"/Item Checkmark","check").preserveAspect=true;
            Node(option+"/Item Checkmark").localRotation=Quaternion.identity;
            Node(option+"/Item Checkmark").sizeDelta=new Vector2(43,43);
            Node(option+"/Item Checkmark").anchoredPosition=new Vector2(68,0);
            var optionText=TextAt(option+"/Item Label",0,0,488,76,36,Ink);
            Fill(optionText.rectTransform,92,0,92,0);
            Hide(template);

            string[] audio={"Master","Music","Sfx"};
            string[] symbols={"speaker","melody","bell","mute"};
            for(int i=0;i<4;i++)
            {
                float y=254+i*103;
                Art("Panel/Sound"+i,symbols[i],100,y+10,79,79);
                if (i==3) break;
                string prefix="Panel/Audio"+audio[i], slider=prefix+"Slider";
                TextAt(prefix+"Label",196,y,232,94,39,Ink,null,TextAlignmentOptions.Left);
                Box(slider,440,y,481,94);
                Paint(slider,null,true).color=Color.clear;
                var control=Node(slider).GetComponent<Slider>();control.colors=Colors();
                Plate(slider+"/Track","cream",0,17,481,60);
                var fill=Paint(slider+"/FillArea/Fill","meter",false,3.6f);
                Fill(Node(slider+"/FillArea"),29,27,29,27);
                fill.rectTransform.offsetMin=new Vector2(-14,0);
                fill.rectTransform.offsetMax=new Vector2(14,0);
                Fill(Node(slider+"/HandleArea"),29,13,29,13);
                var knob=Paint(slider+"/HandleArea/Handle","knob",true);
                knob.type=Image.Type.Simple;
                knob.preserveAspect=true;
                knob.rectTransform.sizeDelta=new Vector2(68,0);
                knob.rectTransform.anchoredPosition=Vector2.zero;
                Shadow(knob,4);
                Plate(prefix+"Readout","cream",943,y+10,159,74).transform.SetAsFirstSibling();
                TextAt(prefix+"Value",957,y+8,130,74,32,Brown);
            }
            string mute="Panel/AudioMuteToggle";
            Box(mute,180,563,433,98);
            Paint(mute,null,true).color=Color.clear;
            Node(mute).GetComponent<Toggle>().colors=Colors();
            Plate(mute+"/Box","meter",262,9,154,80);
            Art(mute+"/Box/Check","check",23,14,54,51);
            var knobImage=Art(mute+"/Box/Knob","knob",4,6,66,66);
            knobImage.type=Image.Type.Simple;
            Shadow(knobImage,3);
            TextAt(mute+"/AudioMuteLabel",16,1,229,88,40,Ink,null,TextAlignmentOptions.Left);
            Divider("Panel/Divider",224,671,744,2);
            Action("Panel/ResetBtn","cream",378,692,436,103,43,null,Rust);
        }

        void Outcome()
        {
            Frame("Title",1640,926,true);
            Hide("Panel/ResultSurface","Panel/Stars","Panel/Stats","Panel/RatingTimes","Panel/RatingReasons");
            Art("Panel/Defeat","defeat",273,97,1094,388);
            var banner=Art("Panel/Victory","banner",277,58,1086,312,false);
            Shadow(banner,3);
            TextAt("Panel/Victory/Message",281,58,524,117,77,Cream);
            Plate("Panel/Stage","jade",621,241,398,85,false,true);
            TextAt("Panel/LevelName",668,239,304,83,42,Cream).transform.SetAsLastSibling();
            Box("Panel/StarRow",410,320,820,178);
            for(int i=0;i<5;i++)
            {
                int k=Mathf.Abs(2-i);
                float size=194-33*k;
                Shadow(Art("Panel/StarRow/Star"+i,"star",410+(i-2)*161-size*.5f,84+17*k-size*.5f,size,size),6);
            }
            TextAt("Panel/StarDetail",378,498,884,50,32,Brown);
            TextAt("Panel/RecordTip",282,543,1076,61,44,Rust);
            TextAt("Panel/RatingContext",505,752,630,40,28,Rust);
            string[] symbols={"heart","enemy","escape","combat","time"};
            for(int i=0;i<5;i++)
            {
                string key="Panel/Result"+i;
                float x=i<3 ? 194+420*i : 330+495*(i-3), y=i<3 ? 605:685;
                float w=i<3 ? 412:484;
                Plate(key,"cream",x,y,w,80);
                Art(key+"/Icon",symbols[i],49,9,60,60);
                TextAt(key+"/Value",116,0,w-160,77,34,Ink);
            }
            Action("Panel/SelectBtn","cream",156,788,421,111,44);
            Action("Panel/RetryBtn","jade",609,788,421,111,44);
            Plate("Panel/RetryBtn/Primary","red",0,0,421,111).transform.SetAsFirstSibling();
            Action("Panel/NextBtn","red",1062,788,421,111,44);
            Node("Panel/SelectBtn/Label").GetComponent<TextLocalizer>().Key="Back to map";
            Node("Panel/StarDetail").SetAsLastSibling();
            Node("Panel/RecordTip").SetAsLastSibling();
        }
    }
}
