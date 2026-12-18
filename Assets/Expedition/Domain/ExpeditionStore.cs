using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Newtonsoft.Json;

namespace Songfeng
{
using System.IO;
using System.Security.Cryptography;
using System.Text;

public sealed class ExpeditionStore
{
    sealed class Frame
    {
        public int schemaVersion=1,rngVersion=1;
        public string rulesVersion="1.3",contentVersion,body,hash,time;
        public long revision;
    }
    readonly string folder;
    readonly Catalog book;
    readonly bool practice;
    readonly string session=Guid.NewGuid().ToString("N");
    public Game Game {get; private set;}
    public string Warning,Error,PendingAction;
    // A journal frame is the cumulative in-wave delta from a committed archive.
    // Include discovery flags for newly spawned units without rewriting all previous waves.
    sealed class Delta
    {
        public long basis;
        public Run active;
        public HashSet<string> seen;
        public List<string> journal;
    }
    public string SavedAt {get; private set;}
    long basis;
    bool lightweight;
    Game retry;
    public bool Locked=>retry!=null;
    public string Token=>session+"/"+Game.r?.id+"/"+Game.profile.revision;
    public static string Hash(string body)
    {
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-","").ToLowerInvariant();
    }
    static string Encode(object obj)=>JsonConvert.SerializeObject(obj,Formatting.None,new JsonSerializerSettings{NullValueHandling=NullValueHandling.Ignore});
    static T Decode<T>(string json)=>JsonConvert.DeserializeObject<T>(json,new JsonSerializerSettings{ObjectCreationHandling=ObjectCreationHandling.Replace});
    string FileName(string name)=>Path.Combine(folder,name);
    string Slot(long revision)=>FileName("generation"+(revision%2)+".json");
    static void Write(string path,string content)
    {
        string temp=path+".tmp";
        var bytes=Encoding.UTF8.GetBytes(content);
        using(var f=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
        {f.Write(bytes,0,bytes.Length);f.Flush(true);}
        if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    }
    public ExpeditionStore(string root,Catalog catalog,Archive rehearsal=null)
    {
        practice=rehearsal!=null;folder=practice?Path.Combine(root,"Practice"):root;book=catalog;
        if(practice)
        {
            var p=Decode<Archive>(Encode(rehearsal));p.active=null;p.history.Clear();p.journal.Clear();
            Game=new Game(book,p);Game.RestoreProfile();return;
        }
        Load();
    }
    void Check(Archive data,bool currentVersion=true)
    {
        Songfeng.Game.Require(data!=null&&data.essence>=0&&data.history!=null&&data.research.Length==book.research.Length,"E-PROFILE");
        var r=data.active;
        if(r==null)return;
        Songfeng.Game.Require(r.life>0&&r.life<=r.maxLife&&r.gold>=0&&r.wave>0&&r.wave<=10&&r.chapter>=1&&r.chapter<=3,"E-RUN");
        Songfeng.Game.Require(r.phase=="route"||book.Find(r.map)!=null&&r.path!=null,"E-MAP");
        if(currentVersion)
        {
            Songfeng.Game.Require(r.phase=="route"||r.phase=="chapter"||r.phase=="ready"||r.phase=="reveal"||r.phase=="fight","E-PHASE");
            Songfeng.Game.Require(Catalog.ValidLoadout(r.loadout)&&r.towers.All(t=>r.loadout.Contains(t.kind)),"E-RUN");
            bool needsDraft=r.phase=="reveal"||r.phase=="ready"&&r.wave>1;
            Songfeng.Game.Require(needsDraft
                ?r.draft!=null&&r.weather==null&&r.wind==null&&r.draft.Valid(book,r)
                :r.draft==null,"E-WAVE");
        }
        if(r.phase=="fight")Songfeng.Game.Require(r.pending.Count+r.mobs.Count>0,"E-WAVE");
    }
    public void Load()
    {
        Warning=null;
        Frame best=null;Archive data=null;bool invalid=false;
        foreach(string path in new[]{Slot(0),Slot(1)})
        {
            if(!File.Exists(path))continue;
            try
            {
                var f=Decode<Frame>(File.ReadAllText(path));
                if(f.hash!=Hash(f.body))throw new InvalidDataException();
                if(f.schemaVersion!=1||f.rngVersion!=1||f.rulesVersion!="1.3")throw new NotSupportedException("E-VERSION");
                var a=Decode<Archive>(f.body);
                var candidate=new Game(book,a);
                candidate.RestoreProfile();
                if(f.contentVersion==book.version)candidate.RestoreRun();
                Check(a,f.contentVersion==book.version);
                if(a.revision!=f.revision)throw new InvalidDataException();
                if(best==null||best.revision<f.revision){best=f;data=a;}
            }
            catch(NotSupportedException){throw;}
            catch{invalid=true;}
        }
        if(invalid&&best==null)throw new InvalidDataException("E-ARCHIVE");
        if(best!=null)
        {
            basis=best.revision;SavedAt=best.time;
            if(data.active?.phase=="fight"&&best.contentVersion==book.version)
            {
                Frame latest=null;
                Delta delta=null;
                foreach(string name in new[]{"battle0.json","battle1.json"})
                {
                    if(!File.Exists(FileName(name)))continue;
                    try
                    {
                        var frame=Decode<Frame>(File.ReadAllText(FileName(name)));
                        if(frame.revision<=basis||frame.contentVersion!=book.version)continue;
                        if(frame.rulesVersion!="1.3"||frame.schemaVersion!=1||frame.rngVersion!=1)throw new NotSupportedException("E-VERSION");
                        if(frame.hash!=Hash(frame.body))throw new InvalidDataException();
                        var patch=Decode<Delta>(frame.body);
                        if(patch.basis!=basis||patch.active.id!=data.active.id||patch.active.wave!=data.active.wave||patch.active.map!=data.active.map)continue;
                        if(patch.active.phase!="fight"||!patch.active.loadout.SequenceEqual(data.active.loadout))continue;
                        // 先独立清理、校验候选现场，再替换完整档。错误增量不会污染可用的备份。
                        var candidate=new Archive{active=patch.active};
                        new Game(book,candidate).RestoreDelta(data.active);
                        Check(candidate);
                        if(latest==null||frame.revision>latest.revision){latest=frame;delta=patch;}
                    }
                    catch(NotSupportedException){throw;}
                    catch{invalid=true;}
                }
                if(delta!=null)
                {
                    data.active=delta.active;data.revision=latest.revision;
                    var restored=new Game(book,data);
                    if(delta.seen!=null)data.seen.UnionWith(delta.seen.Where(restored.KnownEntry));
                    if(delta.journal!=null)data.journal=delta.journal.Where(Songfeng.Game.CurrentAction).ToList();
                    SavedAt=latest.time;Check(data);
                }
            }
        }
        Game=new Game(book,data??new Archive());
        if(invalid)Warning="E-BACKUP "+SavedAt+(data.active?.map==null?"":" "+data.active.map+" "+data.active.wave+"/10");
        if(data?.active!=null&&best.contentVersion!=book.version)
        {
            // Only a known, readable schema can be retired. Preserve its complete original.
            Write(FileName("retired-"+Hash(best.body)+".json"),Encode(best));
            Game.Finish("version");
            Commit(Game,"retire");
            Warning="E-VERSION +"+Game.Result.earned;
        }
    }
    void Commit(Game candidate,string action)
    {
        var a=candidate.profile;
        a.revision++;
        a.journal.Add(a.revision+" "+candidate.r?.id+" "+candidate.r?.map+" "+candidate.r?.wave+" "+candidate.r?.tick+" "+action);
        if(a.journal.Count>128)a.journal.RemoveAt(0);
        lightweight=action=="tick"&&candidate.Fighting;
        PendingAction=action;retry=candidate;
        Retry();
    }
    public bool Retry()
    {
        if(retry==null)return true;
        try
        {
            Check(retry.profile);
            if(!practice)
            {
                Directory.CreateDirectory(folder);
                string body;
                if(lightweight)
                {
                    var history=retry.r.report;
                    retry.r.report=null;
                    try { body=Encode(new Delta{basis=basis,active=retry.r,seen=retry.profile.seen,journal=retry.profile.journal}); }
                    finally {retry.r.report=history;}
                }
                else body=Encode(retry.profile);
                var frame=new Frame{time=DateTime.UtcNow.ToString("u"),contentVersion=book.version,body=body,hash=Hash(body),revision=retry.profile.revision};
                if(lightweight)Write(FileName("battle"+frame.revision%2+".json"),Encode(frame));
                else
                {
                    // Alternate the full generations even when several combat deltas intervened.
                    if(basis>0&&frame.revision%2==basis%2)
                    {
                        retry.profile.revision++;
                        frame.revision=retry.profile.revision;
                        frame.body=Encode(retry.profile);
                        frame.hash=Hash(frame.body);
                    }
                    Write(Slot(frame.revision),Encode(frame));
                    basis=frame.revision;
                }
                SavedAt=frame.time;
                var r=retry.r;
                if(!lightweight)try { Write(FileName("summary.txt"),r==null?"":r.phase=="route"?"CH "+r.chapter:r.map+"  "+r.wave+"/10"); }
                catch { Warning="E-SUMMARY"; }
            }
            Game=retry;retry=null;Error=PendingAction=null;return true;
        }
        catch(Exception e){Error="E-WRITE "+e.GetType().Name;return false;}
    }
    public bool Apply(string token,string action,Action<Game> command)
    {
        if(Locked||token!=Token)return false;
        var existing=Game.profile.history;
        Archive copy;
        Game.profile.history=null;
        try {copy=Decode<Archive>(Encode(Game.profile));}
        finally {Game.profile.history=existing;}
        copy.history=new List<Report>(existing);
        copy.viewState=null;
        var next=new Game(book,copy);
        command(next);
        Check(next.profile);
        Commit(next,action);return !Locked;
    }
    public void Step()
    {
        if(!Locked&&Game.Step())Commit(Game,"tick");
    }
    public void Save(string view=null)
    {
        if(!Locked&&Game.r!=null)
        {
            Game.profile.viewState=view??Game.profile.viewState;
            Commit(Game,"suspend");
        }
    }
}
}
