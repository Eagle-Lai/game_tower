using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    // A small enamel play badge next to the plinth. The card, not this graphic,
    // takes the click so a vertical drag is still handled by the ScrollRect.
    internal sealed class TowerPlayBadge : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect area = rectTransform.rect;
            Vector2 c = area.center;
            float radius = Mathf.Min(area.width,area.height)*.5f;
            const int steps = 32;

            void Disc(float size, Color32 upper, Color32 lower)
            {
                int center = vh.currentVertCount;
                vh.AddVert(c,Color32.Lerp(lower,upper,.5f),Vector2.zero);
                for (int i=0; i<steps; ++i)
                {
                    float angle = 2*Mathf.PI*i/steps;
                    Vector2 normal = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    vh.AddVert(c+normal*(radius*size),Color32.Lerp(lower,upper,.5f+normal.y*.5f),Vector2.zero);
                    vh.AddTriangle(center,center+1+(i+1)%steps,center+1+i);
                }
            }

            Disc(1,new Color32(165,91,14,255),new Color32(91,49,15,255));
            Disc(.95f,new Color32(255,250,175,255),new Color32(241,150,25,255));
            Disc(.83f,new Color32(16,145,123,255),new Color32(4,57,55,255));
            int tip = vh.currentVertCount;
            vh.AddVert(c+new Vector2(-.26f,.48f)*radius,new Color32(255,253,203,255),Vector2.zero);
            vh.AddVert(c+Vector2.right*(radius*.53f),new Color32(255,231,122,255),Vector2.zero);
            vh.AddVert(c+new Vector2(-.26f,-.48f)*radius,new Color32(255,183,47,255),Vector2.zero);
            vh.AddTriangle(tip,tip+1,tip+2);
        }
    }
}
