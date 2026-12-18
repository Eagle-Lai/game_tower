using System.Collections.Generic;
using UnityEngine;

namespace FTProject.AOT
{
    // Source coordinates share the same 1254-unit sheets as the classic UI.
    // This painter only reads textures. It does not change their import settings.
    public sealed class ModeSkin
    {
        readonly Texture2D[] sheets;
        readonly Font title,body;
        readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        readonly Dictionary<char,bool> supported=new Dictionary<char,bool>();
        public readonly Color parchment=Hex(0xffefbd), ink=Hex(0x49311f);
        public static Color32 Hex(int rgb,byte a=255)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
        readonly Dictionary<long,Texture2D> gradients=new Dictionary<long,Texture2D>();
        public void Release()
        {
            foreach(var texture in gradients.Values)if(texture)Object.Destroy(texture);
            gradients.Clear();
        }
        public static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        public void Round(Rect r,int top,int bottom,float radius,float alpha=1)
        {
            if(Event.current.type!=EventType.Repaint||r.width<=0||r.height<=0)return;
            var key=((long)top<<24)|(uint)bottom;
            if(!gradients.TryGetValue(key,out var tex))
            {
                tex=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                for(int i=0;i<64;i++)tex.SetPixel(0,i,Color.Lerp(Hex(bottom),Hex(top),i/63f));
                tex.Apply(false,true);gradients.Add(key,tex);
            }
            GUI.DrawTexture(r,tex,ScaleMode.StretchToFill,true,0,new Color(1,1,1,alpha),0,Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f));
        }
        public void Box(Rect r,int edge,int top,int bottom,float radius=18,int border=2)
        {
            Round(r,edge,edge,radius);
            Round(Inset(r,border),top,bottom,Mathf.Max(0,radius-border));
        }
        public void Plate(Rect r,bool chosen=false)
        {
            var shadow=r;shadow.y+=4;
            Round(shadow,0x65350e,0x65350e,19,.25f);
            if(chosen)Round(Inset(r,-3),0x0c8968,0x14715e,23);
            Box(r,chosen?0x14725d:0xd1a969,0xfffbe5,0xffefcd,20);
            Round(Inset(r,4),chosen?0xfffee2:0xfffae7,chosen?0xe5efa9:0xf8e1b5,16);
            if(chosen)Check(new Rect(r.xMax-31,r.y-9,40,40));
        }
        public void Check(Rect r)
        {
            Box(r,0xffdf94,0x078472,0x006557,24);
            Text(r,"✓",27,parchment);
        }
        public void FullImage(int index,Rect rect,ScaleMode mode=ScaleMode.StretchToFill)
        {
            var tex=Sheet(index);if(tex)GUI.DrawTexture(rect,tex,mode,true);
        }
        public void Page(string titleText,string left="",string right="")
        {
            FullImage(10,new Rect(85,66,1270,700));
            Roof(new Rect(496,9,447,138),titleText,35);
            Text(new Rect(187,129,345,33),left,19,Hex(0x79512d),TextAnchor.MiddleLeft);
            Text(new Rect(907,129,343,33),right,19,Hex(0x79512d),TextAnchor.MiddleRight);
        }
        public ModeSkin(Texture2D[] sheets,Font title,Font body)
        {this.sheets=sheets;this.title=title;this.body=body?body:title;}
        public Texture2D Sheet(int i)=>sheets!=null&&i<sheets.Length?sheets[i]:null;
        public static void Solid(Rect r,Color color)
        {
            var c=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;
        }
        public void Image(int sheet,Rect dest,float x,float y,float w,float h)
        {
            var tex=Sheet(sheet);
            if(tex&&dest.width>0&&dest.height>0)
                GUI.DrawTextureWithTexCoords(dest,tex,new Rect(x/1254,1-(y+h)/1254,w/1254,h/1254),true);
        }
        public void Badge(Rect r,int i)
        {
            int cell=i%16;
            Image(i<16?2:3,r,1+cell%4*313,1+cell/4*313,313,313);
        }
        public void Card(Rect r,bool light=false)
        {
            if(light){Plate(r);return;}
            Box(r,0xc59549,0x155b51,0x082e2c,Mathf.Min(25,r.height*.3f));
        }
        // Top edges of the three gold-framed buttons in controls.png.
        public enum ButtonStyle { Red=467, Jade=733, Cream=994 }
        public void ButtonArt(Rect r,ButtonStyle style)
        {
            Image(0,r,148,(int)style,958,style==ButtonStyle.Cream?197:202);
        }
        public void Hero(Rect r,ButtonStyle style,string title,string info)
        {
            ButtonArt(r,style);
            var color=style==ButtonStyle.Cream?ink:parchment;
            Text(new Rect(r.x+39,r.y+10,r.width-78,54),title,35,color,TextAnchor.MiddleCenter,true);
            Text(new Rect(r.x+58,r.y+56,r.width-116,30),info,18,color,TextAnchor.MiddleCenter,true);
        }
        public void Control(Rect r,bool primary,bool enabled=true,bool cream=false)
        {
            float radius=Mathf.Min(20,r.height*.36f);
            var shadow=r;shadow.y+=4;
            Round(shadow,0x74461a,0x74461a,radius);
            Box(Inset(r,-2),0xac722d,0xffefa7,0xffefa7,radius+2);
            var inside=Inset(r,2);
            if(!enabled)Round(inside,0x958e7d,0x5c5a53,radius-2);
            else if(cream)Round(inside,0xfff9dc,0xf6ca83,radius-2);
            else if(primary)Round(inside,0xfe6035,0x9d180e,radius-2);
            else Round(inside,0x0d8a75,0x013b36,radius-2);
            if(enabled&&r.Contains(Event.current.mousePosition)&&Input.GetMouseButton(0))Round(inside,0,0,radius-2,.18f);
        }
        public void Back(Rect r,string label)
        {
            Box(r,0xffdc84,0xb9843a,0x83501a,18);
            Box(Inset(r,4),0xf7d590,0x318273,0x0a3c35,15,1);
            Text(r,label,23,parchment,TextAnchor.MiddleCenter,true);
        }
        public GUIStyle Style(int size,bool heading=false)
        {
            int id=size*2+(heading?1:0);
            if(!styles.TryGetValue(id,out var style))
            {
                style=new GUIStyle(GUI.skin.label){font=heading&&title?title:body,fontSize=size,
                    alignment=TextAnchor.MiddleCenter,wordWrap=true,clipping=TextClipping.Clip,
                    padding=new RectOffset(),richText=false};
                styles.Add(id,style);
            }
            return style;
        }
        bool FitsFont(string s)
        {
            if(!title)return false;
            foreach(char c in s)
            {
                if(c<128)continue;
                if(!supported.TryGetValue(c,out var ok))supported[c]=ok=title.HasCharacter(c);
                if(!ok)return false;
            }
            return true;
        }
        static readonly string[] substitute={"√","<",">","·","*","+","-","↺"};
        string Symbols(string text)
        {
            if(!body)return text;
            const string icons="✓◀▶◇★Δ−↻";
            for(int i=0;i<icons.Length;i++)
                if(text.IndexOf(icons[i])>=0&&!body.HasCharacter(icons[i]))
                    text=text.Replace(icons[i].ToString(),substitute[i]);
            return text;
        }
        // GUI.Label 会按鼠标位置选择样式。复用样式切换文字和阴影颜色时同步常态与悬停态。
        public static void SetTextColor(GUIStyle style,Color color)
        {
            style.normal.textColor=color;
            style.hover.textColor=color;
            style.onNormal.textColor=color;
            style.onHover.textColor=color;
        }

        public void Text(Rect r,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter,bool bold=false)
        {
            if(string.IsNullOrEmpty(text)||Event.current.type!=EventType.Repaint)return;
            text=Symbols(text);
            bool heading=!bold&&size>=27&&FitsFont(text);
            var content=new GUIContent(text);
            var s=Style(size,heading);
            while(size>14&&(s.CalcHeight(content,r.width)>r.height||(!text.Contains("\n")&&r.height<size*1.85f&&s.CalcSize(content).x>r.width)))
            {size--;s=Style(size,heading);}
            s.alignment=align;
            if(bold||heading)
            {
                var shadow=r;shadow.y+=1.5f;
                SetTextColor(s,color.grayscale>.65f?new Color(.1f,.06f,.025f,.58f):new Color(.4f,.25f,.04f,.2f));
                GUI.Label(shadow,content,s);
            }
            SetTextColor(s,color);
            if(bold||heading)
            {
                var stroke=r;stroke.x+=.85f;GUI.Label(stroke,content,s);
            }
            GUI.Label(r,content,s);
            s.alignment=TextAnchor.MiddleCenter;
        }
        public void Roof(Rect r,string text,int size)
        {
            if(!Sheet(0)){Card(r);Text(r,text,size,parchment);return;}
            Image(0,r,0,0,1254,387);
            Text(new Rect(r.x+r.width*.26f,r.y+r.height*.375f,r.width*.48f,r.height*.35f),text,size,parchment);
        }
    }
}
