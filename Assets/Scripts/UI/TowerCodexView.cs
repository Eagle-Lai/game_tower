using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Browsing the codex never changes the active battle level or unlock state.</summary>
    public sealed class TowerCodexView : MonoBehaviour
    {
        public const string LogicalName = "TowerCodexView";
        [SerializeField] private GameObject cardPrefab;
        private readonly List<TowerCodexItem> _cards = new List<TowerCodexItem>();
        private bool _comparison;
        private int _requestVersion, _levelIndex = -1, _type = 1, _grade = 1;
        public void Configure(GameObject prefab) => cardPrefab = prefab;

        Button Btn(string name) => transform.Find("Panel/"+name).GetComponent<Button>();
        TMP_Text TextAt(string name) => transform.Find("Panel/"+name).GetComponent<TMP_Text>();

        private void Awake()
        {
            Btn("RetryBtn").onClick.AddListener(Retry);
            for (int i=0;i<TowerPresentation.KindCount;i++)
            {
                int choice=i+1;
                Btn("Tabs/Type"+i).onClick.AddListener(() =>
                {
                    if (_comparison) _grade=choice;
                    else _type=choice;
                    Refresh();
                });
            }
            Btn("CloseBtn").onClick.AddListener(Close);
            Btn("CompareBtn").onClick.AddListener(() => { _comparison=!_comparison; Refresh(); });
            Btn("LeftBtn").onClick.AddListener(() => { --_levelIndex; Refresh(); });
            Btn("RightBtn").onClick.AddListener(() => { ++_levelIndex; Refresh(); });
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            Refresh();
        }

        private void OnDisable()
        {
            _requestVersion++;
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
        }

        private void OnLanguageChanged(int language) => Refresh();

        private void Retry()
        {
            int version=++_requestVersion;
            Btn("RetryBtn").interactable=false;
            TextAt("Empty").text=Localization.Get("Loading config...") ?? "Loading config...";
            Configs.LoadAsync(ok =>
            {
                if (this && version==_requestVersion && isActiveAndEnabled) Refresh();
            });
        }

        private void Refresh()
        {
            var levels=Configs.LevelTable?.DataList;
            if (_levelIndex < 0 && levels != null)
                _levelIndex=Mathf.Max(0,levels.FindIndex(l=>l.Id==Configs.ActiveLevelId));
            Render(Configs.TowerTable?.DataList,levels,Localization.Get);
        }

#if UNITY_EDITOR
        public void Preview(List<cfg.TowerInfo> rows,List<cfg.SceneInfo> levels,Func<string,string> translate,int type,bool compare)
        {
            _type=type;
            _comparison=compare;
            _levelIndex=0;
            Render(rows,levels,translate);
        }
#endif

        private void Render(List<cfg.TowerInfo> rows,List<cfg.SceneInfo> levels,Func<string,string> translate)
        {
            string Tr(string key) => translate(key) ?? key;
            int count=levels?.Count ?? 0;
            _levelIndex=Mathf.Clamp(_levelIndex,0,Math.Max(0,count-1));
            int id=count>0 ? levels[_levelIndex].Id : -1;
            var shown=new List<TowerConfig>();
            for(int i=1;i<=TowerPresentation.GradeCount;i++)
            {
                int type=_comparison?i:_type, grade=_comparison?_grade:i;
                var row=rows?.Find(r=>r.LevelId==id && r.Type==type && r.Level==grade);
                if (row!=null) shown.Add(new TowerConfig(row));
                var tab=Btn("Tabs/Type"+(i-1));
                bool selected=i==(_comparison?_grade:_type);
                tab.transform.Find("Selected").gameObject.SetActive(selected);
                var label=tab.transform.Find("Label").GetComponent<TMP_Text>();
                var baseRow=rows?.Find(r=>r.LevelId==id && r.Type==i && r.Level==1);
                label.text=_comparison ? string.Format(Tr("Lv. {0}"),i) : baseRow==null?"":Tr(baseRow.Name);
                label.color=selected ? new Color(1,.95f,.8f) : new Color(.06f,.23f,.2f);
            }

            bool available=shown.Count==TowerPresentation.GradeCount;
            TextAt("CodexTitle").text=Tr("Tower Codex");
            TextAt("CompareBtn/Label").text=Tr(_comparison?"Back":"Compare");
            TextAt("PageText").text=count>0 ? string.Format(Tr("Level {0}"),id) : "";
            TextAt("Empty").text=Tr("Config load failed, see Console");
            TextAt("Empty").gameObject.SetActive(!available);
            Btn("RetryBtn").gameObject.SetActive(!available);
            Btn("RetryBtn").interactable=true;
            Btn("LeftBtn").interactable=_levelIndex>0;
            Btn("RightBtn").interactable=_levelIndex+1<count;
            foreach(string path in new[]{"Cards","Tabs","CompareBtn","Description"})
                transform.Find("Panel/"+path).gameObject.SetActive(available);
            if (!available) return;

            var content=transform.Find("Panel/Cards/Viewport/Content");
            while (_cards.Count<shown.Count)
            {
                var card=Instantiate(cardPrefab,content,false);
                card.SetActive(true);
                _cards.Add(card.GetComponent<TowerCodexItem>());
            }
            for (int i=0;i<_cards.Count;i++) _cards[i].Show(shown[i],_comparison,Tr);
            TextAt("Description").text=_comparison
                ? string.Join("    ·    ",shown.ConvertAll(t=>Tr(t.Name)))
                : TowerPresentation.Description(shown[0],Tr);
        }

        private void Close()
        {
            UIManager.Instance.Close(LogicalName);
            UIManager.Instance.Open<MainMenuView>(MainMenuView.LogicalName,UILayout.NormalPanel);
        }
    }
}
