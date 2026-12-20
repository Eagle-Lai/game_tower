using System.Collections.Generic;
using UnityEngine;
using FTProject.AOT;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        struct Floating
        {
            public Vector2 point;
            public string text;
            public int color;
            public float start;
        }
        readonly List<Floating> floats = new List<Floating>(32);
        readonly Dictionary<Enemy,float> nextHitLabel = new Dictionary<Enemy,float>();
        Texture2D disc, halo;
        void EnsureMasks()
        {
            if (!disc) disc = MakeMask(Mask.Disc);
            if (!halo) halo = MakeMask(Mask.Halo);
        }

        void ClearFeedback()
        {
            floats.Clear();
            nextHitLabel.Clear();
            if (disc) Destroy(disc);
            if (halo) Destroy(halo);
            disc = halo = null;
        }

        enum Mask { Disc, Halo }
        static Texture2D MakeMask(Mask kind)
        {
            const int n = 64;
            var image = new Texture2D(n,n,TextureFormat.RGBA32,false)
                { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n*n];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = 2f * (i%n + .5f) / n - 1, y = 2f * (i/n + .5f) / n - 1;
                float r = Mathf.Sqrt(x*x+y*y);
                float alpha = Mathf.Clamp01((1-r)*n*.5f);
                if (kind == Mask.Halo) alpha = Mathf.Pow(Mathf.Max(0,1-r*r),3);
                pixels[i] = new Color32(255,255,255,(byte)(255*alpha));
            }
            image.SetPixels32(pixels);
            image.Apply(false,true);
            return image;
        }
        static void Stamp(Texture tex, Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r,tex);
            GUI.color = old;
        }
        void Oval(float x,float y,float w,float h,int color,byte alpha = 255) =>
            Stamp(disc,Center(new Vector2(x,y),w,h),ModeSkin.Hex(color,alpha));
        void Glow(float x,float y,float size,int color,byte alpha) =>
            Stamp(halo,Center(new Vector2(x,y),size,size),ModeSkin.Hex(color,alpha));
        static void Spark(Vector2 p,float size,Color color)
        {
            float w = Mathf.Max(1,size*.26f);
            ModeSkin.Solid(Center(p,size*2,w),color);
            ModeSkin.Solid(Center(p,w,size*2),color);
            ModeSkin.Solid(Center(p,w*2,w*2),color);
        }
        void Flecks(float x,float y,float w,float h,int count)
        {
            float time = Time.unscaledTime;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f;
                float r = .48f + Mathf.Repeat(i*.417f,.62f);
                var p = new Vector2(x+Mathf.Cos(a)*w*r,y+Mathf.Sin(a)*h*r);
                float s = 2.8f + 1.85f * Mathf.Sin(time * 4 + 7*i);
                Glow(p.x,p.y,s*7,0xffdc57,130);
                Spark(p,s,ModeSkin.Hex(0xfffdb5));
            }
        }
        void Pop(Vector2 p,string value,int color)
        {
            p.x = Mathf.Clamp(p.x,40,1237);
            p.y = Mathf.Clamp(p.y,106,593);
            if (floats.Count >= 32) floats.RemoveAt(0);
            floats.Add(new Floating { point=p, text=value, color=color, start=uiTime });
        }
        void OnImpact(Enemy enemy, int amount, bool breach)
        {
            if (!breach && enemy.Hp > 0 && liveModels.TryGetValue(enemy, out var model))
            {
                model.View.Impact();
                controls.Audio.EnemySound(model, false);
            }
            var p = ToPanel(DefenseLayout.World(enemy.P, .72f));
            if (breach)
            {
                hitWall = uiTime;
                Pop(p+Vector2.right*42,"-"+amount,0xff8b62);
            }
            else if (enemy.Hp <= 0)
            {
                Pop(p-Vector2.up*24,"+"+KillGold,0xffeb61);
            }
            else if (!nextHitLabel.TryGetValue(enemy,out float next) || uiTime >= next)
            {
                nextHitLabel[enemy] = uiTime + .25f;
                Pop(p+new Vector2(-52,p.y < 193 ? 0 : -38),"-"+amount,amount>80 ? 0xffdb3c : Cream);
            }
            if (enemy.Hp <= 0)
            {
                nextHitLabel.Remove(enemy);
                RetireEnemy(enemy, breach);
            }
        }
        void AdvanceFeedback()
        {
            for (int i = floats.Count-1; i >= 0; i--)
                if (uiTime - floats[i].start > BattleHud.FloatSeconds) floats.RemoveAt(i);
        }
        void DrawFeedback()
        {
            if (uiTime - hitWall < .36f)
                ModeSkin.Solid(ScreenRect,ModeSkin.Hex(0xff2300,(byte)(48*(1-(uiTime-hitWall)/.36f))));
            foreach (var f in floats)
            {
                float t = (uiTime-f.start)/BattleHud.FloatSeconds;
                Rect r = Center(f.point - Vector2.up*(t*32),112,38);
                byte alpha = (byte)(255*Mathf.Clamp01((1-t)*4));
                var shadow = r;
                shadow.y += 2;
                skin.Text(shadow,f.text,22,ModeSkin.Hex(0x602100,alpha),TextAnchor.MiddleCenter,true);
                skin.Text(r,f.text,22,ModeSkin.Hex(f.color,alpha),TextAnchor.MiddleCenter,true);
            }
        }

    }
}
