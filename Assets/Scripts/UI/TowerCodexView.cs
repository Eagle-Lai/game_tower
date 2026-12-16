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
        private TowerAttackPreview _preview;
        private int _previewType;
        private Vector2 _savedScroll;
        private bool _restoreScroll;
        private bool Previewing => _previewType > 0;
        private int _requestVersion, _type = 1, _grade = 1;
        public void Configure(GameObject prefab) => cardPrefab = prefab;

        Button Btn(string name) => transform.Find("Panel/"+name).GetComponent<Button>();
        TMP_Text TextAt(string name) => transform.Find("Panel/"+name).GetComponent<TMP_Text>();

        private void EnsureTabs()
        {
            var tabs = (RectTransform)transform.Find("Panel/Tabs");
            for (int i = 3; i < TowerPresentation.KindCount; i++)
                if (!tabs.Find("Type"+i)) Instantiate(tabs.Find("Type0"),tabs,false).name="Type"+i;
        }

        // The shipped three-tab prefab uses fixed positions on the nested label and
        // highlight. Resize all three hit, text and highlight rectangles as one unit.
        private static TMP_Text LayoutTab(RectTransform tab, int index, int count)
        {
            tab.anchorMin = new Vector2((float)index/count, 0);
            tab.anchorMax = new Vector2((index+1f)/count, 1);
            tab.offsetMin = new Vector2(5, 4);
            tab.offsetMax = new Vector2(-5, -4);
            var selected = (RectTransform)tab.Find("Selected");
            selected.anchorMin = Vector2.zero;
            selected.anchorMax = Vector2.one;
            selected.offsetMin = selected.offsetMax = Vector2.zero;
            var label = tab.Find("Label").GetComponent<TMP_Text>();
            var text = label.rectTransform;
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(19, 7);
            text.offsetMax = new Vector2(-19, -3);
            label.margin = Vector4.zero;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = count == TowerPresentation.KindCount ? 36 : 40;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        private void Awake()
        {
            EnsureTabs();
            Btn("RetryBtn").onClick.AddListener(Retry);
            for (int i=0;i<TowerPresentation.KindCount;i++)
            {
                int choice=i+1;
                Btn("Tabs/Type"+i).onClick.AddListener(() =>
                {
                    if (Previewing) _previewType=choice;
                    else if (_comparison) _grade=choice;
                    else _type=choice;
                    Refresh();
                });
            }
            Btn("CloseBtn").onClick.AddListener(Close);
            Btn("CompareBtn").onClick.AddListener(() =>
            {
                if (Previewing) { BackToCards(); return; }
                _comparison=!_comparison;
                Refresh();
            });
            Btn("LeftBtn").onClick.AddListener(() => SwitchPreviewTower(-1));
            Btn("RightBtn").onClick.AddListener(() => SwitchPreviewTower(1));
        }

        private void SwitchPreviewTower(int direction)
        {
            if (!Previewing) return;
            int count = TowerPresentation.KindCount;
            _previewType = (_previewType-1+direction+count)%count+1;
            Refresh();
        }

        private void OpenAttack(TowerConfig tower)
        {
            if (Previewing) return;
            var scroll = transform.Find("Panel/Cards").GetComponent<ScrollRect>();
            scroll.StopMovement();
            _savedScroll = scroll.content.anchoredPosition;
            _previewType = tower.Type;
            Refresh();
        }

        private void BackToCards()
        {
            _previewType = 0;
            _restoreScroll = true;
            if (_preview) _preview.gameObject.SetActive(false);
            Refresh();
        }

        private void Update()
        {
            if (Previewing && Input.GetKeyDown(KeyCode.Escape)) BackToCards();
        }

        private void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            Refresh();
        }

        private void OnDisable()
        {
            _requestVersion++;
            _previewType = 0;
            _restoreScroll = false;
            if (_preview) _preview.gameObject.SetActive(false);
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

        private void Refresh() => Render(Configs.TowerTable?.DataList,Localization.Get);

#if UNITY_EDITOR
        public void Preview(List<cfg.TowerInfo> rows,List<cfg.SceneInfo> levels,Func<string,string> translate,int type,bool compare)
        {
            _type=type;
            _comparison=compare;
            Render(rows,translate);
        }
#endif

        private void Render(List<cfg.TowerInfo> rows,Func<string,string> translate)
        {
            EnsureTabs();
            string Tr(string key) => translate(key) ?? key;
            // Campaign rows repeat each type and grade. Show the first matching entry once.
            cfg.TowerInfo Entry(int type,int grade) => rows?.Find(r=>r.Type==type && r.Level==grade);
            var shown=new List<TowerConfig>();
            // The preview compares the three grades of one type. Only the
            // six-card stats comparison uses level tabs to browse tower types.
            bool gradeTabs = !Previewing && _comparison;
            int tabCount = gradeTabs ? TowerPresentation.GradeCount : TowerPresentation.KindCount;
            int selectedTab = Previewing ? _previewType : gradeTabs ? _grade : _type;
            var tabs = (RectTransform)transform.Find("Panel/Tabs");
            var cards = (RectTransform)transform.Find("Panel/Cards");
            var layout = GetComponent<TacticalForgeLayout>();
            if (layout && layout.UseSongfeng)
                tabs.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    gradeTabs ? cards.rect.width * .76f : cards.rect.width);
            for(int i=1;i<=TowerPresentation.KindCount;i++)
            {
                if (gradeTabs || i <= TowerPresentation.GradeCount)
                {
                    int type = gradeTabs ? i : selectedTab;
                    int grade = gradeTabs ? _grade : i;
                    var row=Entry(type,grade);
                    if (row!=null) shown.Add(new TowerConfig(row));
                }
                var tab=Btn("Tabs/Type"+(i-1));
                tab.gameObject.SetActive(i<=tabCount);
                if (i>tabCount) continue;
                var label = LayoutTab((RectTransform)tab.transform, i-1, tabCount);
                bool selected=i==selectedTab;
                tab.transform.Find("Selected").gameObject.SetActive(selected);
                var baseRow=Entry(i,1);
                if (Application.isPlaying) LanguageManager.ApplyFont(label);
                label.text=gradeTabs ? string.Format(Tr("Lv. {0}"),i) : baseRow==null?"":TowerPresentation.BuildLabel(Tr(baseRow.Name));
                label.color=selected ? new Color(1,.95f,.8f) : new Color(.06f,.23f,.2f);
                if (gradeTabs && i > 1)
                {
                    var theme = TowerGradePalette.For(i);
                    label.color = selected ? theme.Light : theme.Text;
                }
            }

            bool available=shown.Count==(gradeTabs ? TowerPresentation.KindCount : TowerPresentation.GradeCount);
            TextAt("CodexTitle").text=Previewing ? TowerAttackPreview.Title : Tr("Tower Codex");
            TextAt("CompareBtn/Label").text=Tr(Previewing || gradeTabs ? "Back" : "Compare");
            TextAt("Empty").text=Tr("Config load failed, see Console");
            TextAt("Empty").gameObject.SetActive(!available);
            Btn("RetryBtn").gameObject.SetActive(!available);
            Btn("RetryBtn").interactable=true;
            // Only the attack preview uses the footer arrows to switch tower types.
            foreach(string path in new[]{"LeftBtn","RightBtn","PageBand","PageText"})
            {
                var part=transform.Find("Panel/"+path);
                if (part) part.gameObject.SetActive(available && Previewing);
            }
            foreach(string path in new[]{"Tabs","CompareBtn","Description"})
                transform.Find("Panel/"+path).gameObject.SetActive(available);
            cards.gameObject.SetActive(available && !Previewing);
            if (!available)
            {
                if (_preview) _preview.gameObject.SetActive(false);
                return;
            }
            if (Previewing)
            {
                if (!_preview) _preview = TowerAttackPreview.Create(cards,cardPrefab,TextAt("Description"));
                _preview.Show(shown,Tr);
                TextAt("PageText").text=TowerPresentation.BuildLabel(Tr(shown[0].Name));
                TextAt("Description").text=TowerPresentation.Description(shown[0],Tr);
                return;
            }

            var content=(RectTransform)cards.Find("Viewport/Content");
            while (_cards.Count<shown.Count)
            {
                var card=Instantiate(cardPrefab,content,false);
                card.SetActive(true);
                var item=card.GetComponent<TowerCodexItem>();
                if (Application.isPlaying) item.EnablePreview(OpenAttack);
                _cards.Add(item);
            }
            var scroll=cards.GetComponent<ScrollRect>();
            bool reset = scroll.vertical != _comparison;
            scroll.vertical=_comparison;
            // The Songfeng grid has a fixed viewport and its ContentSizeFitter is disabled.
            // Give the second row a real scroll extent instead of clipping it below the cards.
            var grid = content.GetComponent<GridLayoutGroup>();
            if (layout && layout.UseSongfeng && grid)
            {
                int columns = Mathf.Max(1, grid.constraintCount);
                int lines = (shown.Count + columns - 1) / columns;
                content.anchorMin = new Vector2(0,1);
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(.5f,1);
                float height = grid.padding.vertical + lines*grid.cellSize.y + (lines-1)*grid.spacing.y;
                content.sizeDelta = new Vector2(0,Mathf.Max(height, cards.rect.height));
            }
            if (_restoreScroll)
            {
                scroll.StopMovement();
                content.anchoredPosition = _savedScroll;
                _restoreScroll = false;
            }
            else if (reset || !_comparison)
            {
                scroll.StopMovement();
                content.anchoredPosition = Vector2.zero;
            }
            for (int i=0;i<_cards.Count;i++)
            {
                _cards[i].gameObject.SetActive(i<shown.Count);
                if (i<shown.Count) _cards[i].Show(shown[i],_comparison,Tr);
            }
            TextAt("Description").text=_comparison
                ? string.Join(" · ",shown.ConvertAll(t=>TowerPresentation.BuildLabel(Tr(t.Name))))
                : TowerPresentation.Description(shown[0],Tr);
        }

        private void Close()
        {
            if (Previewing) { BackToCards(); return; }
            UIManager.Instance.Close(LogicalName);
            UIManager.Instance.Open<MainMenuView>(MainMenuView.LogicalName,UILayout.NormalPanel);
        }
    }
}
