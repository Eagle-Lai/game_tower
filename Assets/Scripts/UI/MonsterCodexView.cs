using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    [Serializable]
    public sealed class MonsterCodexPortrait
    {
        public string resource;
        public Sprite sprite;
        public float bottomMargin;
    }
    /// <summary>Read-only catalogue; never instantiates a combat prefab or changes enemy assets.</summary>
    public sealed class MonsterCodexView : MonoBehaviour
    {
        public const string LogicalName = "MonsterCodexView";
        [SerializeField] private GameObject itemPrefab;
        [SerializeField] private List<MonsterCodexPortrait> portraits = new List<MonsterCodexPortrait>();
        private readonly List<GameObject> _items = new List<GameObject>();
        private readonly List<EnemyConfig> _enemies = new List<EnemyConfig>();
        private readonly Dictionary<string,List<EnemyConfig>> _variants = new Dictionary<string,List<EnemyConfig>>();
        private const int PageSize = 6;
        private int _selected, _requestVersion;
        private Func<string,string> _translate;
        private int Page => _selected / PageSize;

        public void Configure(GameObject item) => itemPrefab = item;
        public void ConfigurePortraits(List<MonsterCodexPortrait> values) => portraits = values;

        private Button Btn(string path) => transform.Find("Panel/"+path).GetComponent<Button>();
        private string Tr(string key) => _translate(key) ?? key;
        private void Label(string path,string value)
        {
            var text=transform.Find("Panel/"+path).GetComponent<TMP_Text>();
            text.text=value;
            if (Application.isPlaying) LanguageManager.ApplyFont(text);
        }

        private void Awake()
        {
            Btn("RetryBtn").onClick.AddListener(Retry);
            Btn("CloseBtn").onClick.AddListener(Close);
            Btn("LeftBtn").onClick.AddListener(()=>Select((Page-1)*PageSize));
            Btn("RightBtn").onClick.AddListener(()=>Select((Page+1)*PageSize));
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent,LanguageChanged);
            Build(Configs.EnemyTable?.DataList,Localization.Get);
        }

        private void OnDisable()
        {
            _requestVersion++;
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent,LanguageChanged);
        }

        private void Retry()
        {
            int version=++_requestVersion;
            Btn("RetryBtn").interactable=false;
            Label("Empty",Tr("Loading config..."));
            Configs.LoadAsync(ok=>
            {
                if(this && version==_requestVersion && isActiveAndEnabled)
                    Build(Configs.EnemyTable?.DataList,Localization.Get);
            });
        }

        private void LanguageChanged(int language)
        {
            Label("Title",Tr("Monster Codex"));
            Label("Empty",Tr("Config load failed, see Console"));
            Select(_selected);
        }

#if UNITY_EDITOR
        public void Preview(List<cfg.EnemyData> rows, Func<string,string> translate, int selected)
        {
            _selected=selected;
            Build(rows,translate);
        }
#endif

        private void Build(List<cfg.EnemyData> rows,Func<string,string> translate)
        {
            _translate=translate;
            _enemies.Clear();
            _variants.Clear();
            if(rows!=null)
                foreach(var raw in rows)
                {
                    var enemy=new EnemyConfig(raw);
                    if(!_variants.TryGetValue(enemy.ResName,out var values))
                    {
                        values=new List<EnemyConfig>();
                        _variants.Add(enemy.ResName,values);
                        _enemies.Add(enemy);
                    }
                    values.Add(enemy);
                }
            _enemies.Sort((a,b)=>a.Id.CompareTo(b.Id));
            bool empty=_enemies.Count==0;
            Label("Title",Tr("Monster Codex"));
            Label("Empty",Tr("Config load failed, see Console"));
            foreach(string path in new[]{"Grid","Garden","Portrait","Name","Attributes","Divider","PageText","PageBand","LeftBtn","RightBtn"})
                transform.Find("Panel/"+path).gameObject.SetActive(!empty);
            transform.Find("Panel/Empty").gameObject.SetActive(empty);
            Btn("RetryBtn").gameObject.SetActive(empty);
            Btn("RetryBtn").interactable=true;
            if(empty) return;

            var content=transform.Find("Panel/Grid/Viewport/Content");
            while(_items.Count < Mathf.Min(_enemies.Count,PageSize))
            {
                int slot=_items.Count;
                var item=Instantiate(itemPrefab,content,false);
                if(Application.isPlaying) UiAudio.Bind(item);
                item.transform.Find("Body").GetComponent<Button>().onClick.AddListener(()=>Select(Page*PageSize+slot));
                _items.Add(item);
            }
            Select(Mathf.Clamp(_selected,0,_enemies.Count-1));
        }

        private void SetPortrait(Image icon,EnemyConfig enemy,bool detail=false)
        {
            var picture=portraits.Find(x=>x.resource==enemy.ResName);
            icon.sprite=picture?.sprite;
            icon.enabled=icon.sprite!=null;
            if(detail && picture!=null && icon.enabled)
            {
                var rect=icon.rectTransform;
                var position=rect.anchoredPosition;
                // The stone ledge is 518 design units below the panel top.
                position.y=-518f+rect.rect.height*(.5f-picture.bottomMargin);
                rect.anchoredPosition=position;
            }
        }

        private void Select(int index)
        {
            if(index<0 || index>=_enemies.Count) return;
            _selected=index;
            int pages=(_enemies.Count+PageSize-1)/PageSize;
            Btn("LeftBtn").interactable=Page>0;
            Btn("RightBtn").interactable=Page+1<pages;
            Label("PageText",(Page+1)+" / "+pages);
            for (int i=0;i<_items.Count;i++)
            {
                int row=Page*PageSize+i;
                _items[i].SetActive(row<_enemies.Count);
                if(row>=_enemies.Count) continue;
                var body=_items[i].transform.Find("Body");
                body.Find("Selected").gameObject.SetActive(row==index);
                body.Find("NameBand").gameObject.SetActive(row!=index);
                var label=body.Find("Label").GetComponent<TMP_Text>();
                label.text=Tr(_enemies[row].Name);
                label.color=row==index?new Color(1,.95f,.8f):new Color(.05f,.24f,.2f);
                if(Application.isPlaying) LanguageManager.ApplyFont(label);
                SetPortrait(body.Find("Portrait").GetComponent<Image>(),_enemies[row]);
            }

            var enemy=_enemies[index];
            var variants=_variants[enemy.ResName];
            SetPortrait(transform.Find("Panel/Portrait").GetComponent<Image>(),enemy,true);
            Label("Name",Tr(enemy.Name));
            void Stat(string key,Func<EnemyConfig,float> read,string format)
            {
                Label("Attributes/"+key+"/Label",Tr(key));
                Label("Attributes/"+key+"/Value",Range(variants,read,format));
            }
            Stat("Health",x=>x.Hp,"0.##");
            Stat("Speed",x=>x.Speed,"0.##");
            Stat("Defense",x=>100*x.Armor,"0.#'%'");
            Stat("Reward",x=>x.Reward,"0.##");
        }

        private static string Range(List<EnemyConfig> values,Func<EnemyConfig,float> read,string format)
        {
            float min=float.MaxValue,max=float.MinValue;
            foreach(var value in values){float n=read(value);min=Mathf.Min(min,n);max=Mathf.Max(max,n);}
            string low=min.ToString(format),high=max.ToString(format);
            return low==high ? low : low+"–"+high;
        }

        private void Close()
        {

            UIManager.Instance.Close(LogicalName);UIManager.Instance.Open<MainMenuView>(MainMenuView.LogicalName,UILayout.NormalPanel);
        }
    }
}
