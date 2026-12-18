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
    void RouteFlags()
    {
        var p=World(terrain.P(terrain.Start),.081f);
        var q=World(terrain.P(terrain.End),.08f);
        var a=World(terrain.P(terrain.Air),.097f);
        if(ground)
        {
            Circle(p,.37f,mint);
            if(run.path.Count>=2)
            {
                Vector3 d=(World(terrain.P(run.path[1]))-p).normalized;
                var cross=Vector3.Cross(Vector3.up,d);
                Line(p-d*.11f+cross*.15f,p+d*.1f,.067f,mint);
                Line(p-d*.11f-cross*.15f,p+d*.1f,.067f,mint);
            }
        }
        if(ground||air)
        {
            Circle(q,.38f,fire);
            Circle(q,.25f,fire,true);
        }
        if(!air||AirCount==0)return;
        var v=(q-a).normalized;
        var tangent=Vector3.Cross(v,Vector3.up);
        Line(a-tangent*.31f-v*.17f,a+v*.13f,.075f,ice);
        Line(a+tangent*.31f-v*.17f,a+v*.13f,.075f,ice);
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
