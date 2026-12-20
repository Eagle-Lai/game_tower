using UnityEngine;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    void ChapterSummary()
    {
        skin.Page(L("章节完成","Chapter clear"),L("第 10 波结束","Wave 10 complete"),ChapterName(run.chapter));
        skin.FullImage(8,new Rect(187,213,480,376),ScaleMode.ScaleToFit);
        Txt(736,194,505,61,L("十波守住","Ten waves cleared"),21);
        Txt(719,250,552,80,ChapterName(run.chapter),39,0x036253,TextAnchor.MiddleCenter,true);
        StatRow(732,340,531,L("通关地图","Map"),StageName(game.map));
        StatRow(732,397,531,L("剩余生命","HP"),run.life+" / "+run.maxLife);
        StatRow(732,454,531,L("下一章","Next"),ChapterName(run.chapter+1));
        if(Btn(1014,651,276,64,L("选择下一关","Choose next stage"),true,true))
            Flow("chapter",g=>g.NextChapter());
    }
    void StatRow(float x,float y,float w,string caption,string value)
    {
        Left(x,y,w*.36f,53,caption,20);
        Txt(x+w*.36f,y,w*.64f,53,value,22,0x4c2d19,TextAnchor.MiddleRight,true);
        Fill(new Rect(x,y+53,w,1),Ink(0xd9bd8f));
    }
}
}
