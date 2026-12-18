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
    // Icons are rendered once per model from the same presentation-only meshes as the battle.
    readonly Dictionary<string,RenderTexture> icons=new Dictionary<string,RenderTexture>();
    readonly Queue<string> iconQueue=new Queue<string>();
    Camera portraitCamera;
    void Portrait(Rect rect,string model,bool basePlate=false)
    {
        if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(model))return;
        if(basePlate)skin.Image(1,new Rect(rect.x+rect.width*.05f,rect.y+rect.height*.72f,rect.width*.90f,rect.height*.3f),622,841,614,218);
        if(!icons.TryGetValue(model,out var texture))
        {
            icons.Add(model,null);
            iconQueue.Enqueue(model);
        }
        if(texture)GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit,true);
    }
    void RenderPortrait()
    {
        if(iconQueue.Count==0)return;
        if(!portraitCamera)
        {
            portraitCamera=new GameObject("Expedition.Portraits").AddComponent<Camera>();
            portraitCamera.enabled=false;
            portraitCamera.orthographic=true;portraitCamera.cullingMask=1<<30;
            portraitCamera.backgroundColor=Color.clear;portraitCamera.clearFlags=CameraClearFlags.SolidColor;
            portraitCamera.nearClipPlane=.05f;portraitCamera.farClipPlane=24;
            portraitCamera.allowHDR=false;portraitCamera.useOcclusionCulling=false;
            portraitCamera.transform.rotation=Quaternion.Euler(28,0,0);
        }
        var key=iconQueue.Dequeue();
        var subject=Instantiate(library[key],new Vector3(0,-512,0),Quaternion.Euler(0,143,0));
        var rt=new RenderTexture(192,192,16,RenderTextureFormat.ARGB32){name="Icon."+key};
        var previous=RenderTexture.active;
        try
        {
            subject.SetActive(true);
            foreach(var child in subject.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
            var parts=subject.GetComponentsInChildren<Renderer>();
            if(parts.Length==0)throw new Exception("E-MODEL "+key);
            Bounds b=parts[0].bounds;
            foreach(var part in parts)b.Encapsulate(part.bounds);
            var e=b.extents;
            portraitCamera.orthographicSize=Mathf.Max(.15f,Mathf.Max(e.x,e.y*.89f+e.z*.47f)*1.07f);
            portraitCamera.transform.position=b.center-portraitCamera.transform.forward*9;
            portraitCamera.targetTexture=rt;
            portraitCamera.aspect=1;
            portraitCamera.Render();
            icons[key]=rt;
        }
        finally
        {
            portraitCamera.targetTexture=null;RenderTexture.active=previous;
            subject.SetActive(false);Destroy(subject);
            if(!icons[key]){rt.Release();Destroy(rt);}
        }
    }
    void ClearPortraits()
    {
        foreach(var image in icons.Values)if(image){image.Release();Destroy(image);}
        if(portraitCamera)Destroy(portraitCamera.gameObject);
        icons.Clear();iconQueue.Clear();
    }
    bool LoadoutCard(int n,string key,bool picked)
    {
        int x=149+n%3*387,y=238+n/3*172;
        var rect=new Rect(x,y,368,154);
        skin.Plate(rect,picked);
        skin.FullImage(13+n,new Rect(x+16,y+18,118,118),ScaleMode.ScaleToFit);
        Left(x+145,y+15,201,49,Title(key),28);
        Left(x+145,y+59,209,45,L(new[]{"优先对空 · 快速单体","出圈追踪 · 单一目标","单体减速 · 无伤害","即时重击 · 单一目标","近战扇形 · 持续群伤","定点群伤 · 近身盲区"}[n],Words.Role(key)),17);
        skin.Badge(new Rect(x+144,y+106,28,28),1);
        Left(x+186,y+96,52,44,book.Stats(key).cost.ToString(),22);
        if(n==0)Tag(new Rect(x+229,y+102,93,33),L("固定","Fixed"));
        return Hit(rect);
    }
    void IconFor(Rect rect,string key)
    {
        if(Catalog.Kinds.Contains(key)){skin.FullImage(13+Array.IndexOf(Catalog.Kinds,key),rect,ScaleMode.ScaleToFit);return;}
        var card=book.Get(key);
        if(card?.family=="talents")
        {
            skin.Badge(rect,key=="T01"?21:key=="T02"?23:22);return;
        }
        skin.Badge(rect,key.StartsWith("T")?21:20);
    }
}
}
