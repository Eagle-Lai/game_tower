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
    /// <summary>Read-only catalogue. The preview uses only the presentation model.</summary>
    public sealed class MonsterCodexView : MonoBehaviour
    {
        public const string LogicalName = "MonsterCodexView";
        [SerializeField] private GameObject itemPrefab;
        [SerializeField] private List<MonsterCodexPortrait> portraits = new List<MonsterCodexPortrait>();
        private sealed class Card
        {
            public int Index = -1;
            public RectTransform Rect;
            public GameObject Selected, NameBand;
            public TMP_Text Label;
            public Image Portrait;

            public void Highlight(bool selected)
            {
                Selected.SetActive(selected);
                NameBand.SetActive(!selected);
                Label.color=selected ? new Color(1,.95f,.8f) : new Color(.05f,.24f,.2f);
            }
        }

        private readonly List<Card> _items = new List<Card>();
        private readonly List<EnemyConfig> _enemies = new List<EnemyConfig>();
        private readonly Dictionary<string,List<EnemyConfig>> _variants = new Dictionary<string,List<EnemyConfig>>();
        private ScrollRect _scroll;
        private GridLayoutGroup _grid;
        private MonsterModelPreview _preview;
        private int _selected, _requestVersion;
        private Func<string,string> _translate;
        private float RowHeight => _grid.cellSize.y + _grid.spacing.y;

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
            _scroll=transform.Find("Panel/Grid").GetComponent<ScrollRect>();
            _scroll.onValueChanged.AddListener(_=>RefreshCards());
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
            if(_enemies.Count==0) return;
            RefreshCards(true);
            ShowStats(_enemies[_selected]);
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
            foreach(string path in new[]{"Grid","Garden","Portrait","Name","Attributes","Divider"})
                transform.Find("Panel/"+path).gameObject.SetActive(!empty);
            transform.Find("Panel/Empty").gameObject.SetActive(empty);
            Btn("RetryBtn").gameObject.SetActive(empty);
            Btn("RetryBtn").interactable=true;
            if(empty) return;

            _selected=Mathf.Clamp(_selected,0,_enemies.Count-1);
            BuildList();
            Select(_selected);
        }

        private void BuildList()
        {
            // The editor's static preview also calls Build without running Awake.
            if(!_scroll) _scroll=transform.Find("Panel/Grid").GetComponent<ScrollRect>();
            _scroll.StopMovement();
            var content=_scroll.content;
            _grid=content.GetComponent<GridLayoutGroup>();
            // Keep the authored dimensions, but position pooled cards by their absolute row.
            _grid.enabled=false;
            int columns=_grid.constraintCount;
            int rows=(_enemies.Count+columns-1)/columns;
            float height=rows*RowHeight-_grid.spacing.y+10; // leave room for the bottom shadow
            float viewport=_scroll.viewport.rect.height;
            content.sizeDelta=new Vector2(0,height);
            float offset=(_selected/columns)*RowHeight+(_grid.cellSize.y-viewport)*.5f;
            content.anchoredPosition=new Vector2(0,Mathf.Clamp(offset,0,Mathf.Max(0,height-viewport)));

            int poolRows=Mathf.CeilToInt(viewport/RowHeight)+1;
            while(_items.Count < Mathf.Min(_enemies.Count,poolRows*columns))
            {
                var item=Instantiate(itemPrefab,content,false);
                if(Application.isPlaying) UiAudio.Bind(item);
                var body=item.transform.Find("Body");
                var card=new Card
                {
                    Rect=(RectTransform)item.transform,
                    Selected=body.Find("Selected").gameObject,
                    NameBand=body.Find("NameBand").gameObject,
                    Label=body.Find("Label").GetComponent<TMP_Text>(),
                    Portrait=body.Find("Portrait").GetComponent<Image>()
                };
                card.Rect.anchorMin=card.Rect.anchorMax=new Vector2(.5f,1);
                card.Rect.sizeDelta=_grid.cellSize;
                body.GetComponent<Button>().onClick.AddListener(()=>Select(card.Index));
                _items.Add(card);
            }
            RefreshCards(true);
        }

        private void RefreshCards(bool force=false)
        {
            if(_items.Count==0 || _enemies.Count==0) return;
            int columns=_grid.constraintCount;
            int firstRow=Mathf.Max(0,Mathf.FloorToInt(_scroll.content.anchoredPosition.y/RowHeight));
            // Wrap around the pool so crossing a row boundary only rebinds the entering row.
            for(int i=0;i<_items.Count;i++)
            {
                int index=firstRow*columns+i;
                var card=_items[index%_items.Count];
                if(!force && card.Index==index) continue;
                card.Index=index;
                card.Rect.gameObject.SetActive(index<_enemies.Count);
                if(index>=_enemies.Count) continue;
                float x=(index%columns-(columns-1)*.5f)*(_grid.cellSize.x+_grid.spacing.x);
                card.Rect.anchoredPosition=new Vector2(x,-(index/columns)*RowHeight-_grid.cellSize.y*.5f);
                var enemy=_enemies[index];
                card.Label.text=Tr(enemy.Name);
                if(Application.isPlaying) LanguageManager.ApplyFont(card.Label);
                card.Highlight(index==_selected);
                SetPortrait(card.Portrait,enemy);
            }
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
            foreach(var card in _items) card.Highlight(card.Index==index);
            var enemy=_enemies[index];
            ShowStats(enemy);
            var portrait=transform.Find("Panel/Portrait").GetComponent<Image>();
            SetPortrait(portrait,enemy,true);
            if(!Application.isPlaying) return;
            if(!_preview) _preview=MonsterModelPreview.Create(portrait);
            _preview.Show(enemy.ResName);
        }

        private void ShowStats(EnemyConfig enemy)
        {
            var variants=_variants[enemy.ResName];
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
