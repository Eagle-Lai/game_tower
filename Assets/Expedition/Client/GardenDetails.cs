using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;
using UnityEngine;
using FTProject.AOT;
namespace Songfeng
{
public sealed partial class ExpeditionView : MonoBehaviour
{
    // Place the dashed flight guide outside even the paired ground lanes.
    const float FlightGuideOffset = .425f;
    void DrawFlightGuide()
    {
        var q=World(terrain.P(terrain.End),.105f);
        var a=World(terrain.P(terrain.Air),.105f);
        var v=(q-a).normalized;
        var tangent=Vector3.Cross(v,Vector3.up);
        // Match the dashed lane even when both entrances share the same tile.
        a-=tangent*FlightGuideOffset;
        q-=tangent*FlightGuideOffset;
        int n=Mathf.CeilToInt(Vector3.Distance(a,q)*3);
        for(int i=0;i<n;i++)Line(Vector3.Lerp(a,q,(float)i/n),Vector3.Lerp(a,q,(i+.54f)/n),.05f,ice);
        var marker=a+v*.38f;
        Line(marker-tangent*.16f-v*.14f,marker+v*.13f,.07f,ice);
        Line(marker+tangent*.16f-v*.14f,marker+v*.13f,.07f,ice);
        if(effects)
        {
            float step=Mathf.Repeat((float)game.Now*.23f,1);
            var tip=Vector3.Lerp(a,q,step);
            Line(tip-v*.18f+tangent*.11f,tip,.055f,ice);
            Line(tip-v*.18f-tangent*.11f,tip,.055f,ice);
        }
    }
    void StatusMarks(Mob m,Vector3 position,float size)
    {
        float r=size*.44f;
        var east=cam.transform.right;var north=cam.transform.up;
        if(m.shield>0)
        {
            float scale=Mathf.Clamp01((float)(m.shield/m.max)*3f);
            var col=ice;col.a=.46f+.38f*scale;
            var mid=position+Vector3.up*r;
            for(int j=0;j<2;j++)
            {
                Vector3 last=mid;
                for(int k=0;k<=10;k++)
                {
                    float theta=(j*180-70+k*14)*Mathf.Deg2Rad;
                    var next=mid+(east*Mathf.Cos(theta)+north*Mathf.Sin(theta))*r*1.12f;
                    if(k>0)Line(last,next,.043f,col);
                    last=next;
                }
            }
        }
        if(m.slow>0)
        {
            var p=position+Vector3.up*.18f-cam.transform.forward*r;
            for(int i=0;i<2;i++)
            {
                var v=p-north*(i*.11f);
                Line(v-east*.125f+north*.075f,v,.039f,ice);
                Line(v+east*.125f+north*.075f,v,.039f,ice);
            }
        }
    }
}
}
