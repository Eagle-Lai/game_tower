using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    // Occupies the cards' slot in the existing Songfeng panel. The original grid,
    // its scroll position and the user's battle configuration stay independent.
    internal sealed class TowerAttackPreview : MonoBehaviour
    {
        static readonly string[] Common =
        {
            BattleModelCatalog.Surface, BattleModelCatalog.Material, BattleModelCatalog.Effects,
            BattleModelCatalog.Rocket, BattleModelCatalog.Shell, BattleModelCatalog.Drop,
            BattleModelCatalog.Garden, BattleModelCatalog.Meadow, BattleModelCatalog.Grass,
            BattleModelCatalog.Shade, BattleModelCatalog.Paint, BattleModelCatalog.Leaves
        };

        readonly HashSet<string> _bundles = new HashSet<string>();
        RectTransform _cards, _area;
        const int GradeCount = TowerPresentation.GradeCount;
        readonly TowerCodexItem[] _details = new TowerCodexItem[GradeCount];
        readonly RawImage[] _screens = new RawImage[GradeCount];
        readonly TMP_Text[] _notices = new TMP_Text[GradeCount];
        TMP_Text _replay;
        Button _replayButton;
        BattleStage _stage;
        RenderTexture _texture;
        IReadOnlyList<TowerConfig> _wanted;
        int _session;
        bool _waiting, _playing;

        static string Word(string key,string simplified,string traditional)
        {
            return Localization.Get(key) ?? new LocEntry
                { En=key, ZhHans=simplified, ZhHant=traditional }.Get(Localization.Current);
        }

        internal static string Title => Word("Attack Preview","攻击预览","攻擊預覽");

        static void Place(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
            rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
        }

        static RectTransform Child(Transform parent,string name)
        {
            var child = new GameObject(name,typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent,false);
            return rect;
        }

        internal static TowerAttackPreview Create(RectTransform cards,GameObject prefab,TMP_Text font)
        {
            var root = Child(cards.parent,"AttackPreview");
            root.gameObject.SetActive(false);
            var preview = root.gameObject.AddComponent<TowerAttackPreview>();
            preview.Build(root,cards,prefab,font);
            return preview;
        }

        void Build(RectTransform root,RectTransform cards,GameObject prefab,TMP_Text font)
        {
            _cards = cards;
            _area = root;
            _area.anchorMin = _area.anchorMax = _area.pivot = new Vector2(.5f,.5f);
            _area.sizeDelta = new Vector2(1470,570);
            _area.SetSiblingIndex(cards.GetSiblingIndex()+1);

            // Keep the same level badges, costs, rows and translations as the grid.
            // Replace only the portrait slot and its stone plinth in these copies.
            for (int i=0; i<GradeCount; ++i)
            {
                var card = Instantiate(prefab,root,false);
                card.name = "Grade"+(i+1);
                card.SetActive(true);
                float x = (i-(GradeCount-1)*.5f)*489f;
                Place((RectTransform)card.transform,x,0,473,570);
                _details[i] = card.GetComponent<TowerCodexItem>();
                var body = card.transform.Find("Body");
                body.Find("Icon").gameObject.SetActive(false);
                body.Find("Plinth").gameObject.SetActive(false);
                AlignRow(body,"DpsRow",370);
                AlignRow(body,"RangeRow",411);
                AlignRow(body,"SpeedRow",452);

                var frame = Child(body,"Theatre");
                Place(frame,0,79,420,282);
                frame.SetSiblingIndex(body.Find("Grade").GetSiblingIndex());
                var edge = frame.gameObject.AddComponent<Image>();
                edge.color = TowerGradePalette.For(i+1).Lacquer;
                var action = frame.gameObject.AddComponent<Button>();
                action.targetGraphic = edge;
                action.transition = Selectable.Transition.None;
                action.onClick.AddListener(Replay);
                var picture = Child(frame,"Live scene");
                Place(picture,0,0,414,276);
                var screen = _screens[i] = picture.gameObject.AddComponent<RawImage>();
                screen.uvRect = BattleStage.ShowcaseCrop(i);
                screen.raycastTarget = false;
                screen.enabled = false;
                var notice = _notices[i] = Label(font,frame,376,124,32);
                notice.enableWordWrapping = true;
            }

            // Match the existing Back control in the opposite corner of the footer.
            var replay = Child(root,"ReplayAll");
            Place(replay,-525,-360,302,86);
            var source = cards.parent.Find("CompareBtn").GetComponent<Image>();
            var badge = replay.gameObject.AddComponent<Image>();
            badge.sprite = source.sprite;
            badge.type = source.type;
            badge.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            _replayButton = replay.gameObject.AddComponent<Button>();
            _replayButton.targetGraphic = badge;
            _replayButton.onClick.AddListener(Replay);
            _replay = Label(source.transform.Find("Label").GetComponent<TMP_Text>(),replay,232,66,36);
        }

        static void AlignRow(Transform body,string row,float y)
        {
            void Move(string path,float center)
            {
                var rect = body.Find(path) as RectTransform;
                if (rect) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x,-center);
            }
            Move(row,y);
            Move(row+"Value",y);
            Move(row+"Line",y-20.5f);
        }

        static TMP_Text Label(TMP_Text original,Transform parent,float width,float height,float size)
        {
            var label = Instantiate(original,parent,false);
            Place(label.rectTransform,0,0,width,height);
            label.alignment = TextAlignmentOptions.Center;
            label.margin = Vector4.zero;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size*.62f;
            label.raycastTarget = false;
            label.color = new Color32(255,241,194,255);
            return label;
        }

        internal void Show(IReadOnlyList<TowerConfig> grades,Func<string,string> translate)
        {
            gameObject.SetActive(true);
            _wanted = grades;
            for (int i=0; i<GradeCount; ++i)
            {
                _details[i].Show(grades[i],false,translate);
                LanguageManager.ApplyFont(_notices[i]);
            }
            LanguageManager.ApplyFont(_replay);
            _replay.text = Word("Replay all","同步重播","同步重播");
            Fit();
            Request();
        }

        void ShowNotice(string message)
        {
            bool visible = message != null;
            for (int i=0; i<GradeCount; ++i)
            {
                _screens[i].enabled = !visible;
                _notices[i].gameObject.SetActive(visible);
                if (visible) _notices[i].text = message;
            }
        }

        void Fit()
        {
            _area.localPosition = _cards.localPosition + (Vector3)_cards.rect.center;
            _area.localScale = Vector3.one*Mathf.Min(_cards.rect.width/1470f,_cards.rect.height/570f);
        }

        void Replay()
        {
            if (!_waiting && _wanted != null) Request();
        }

        // Keep only one outstanding preload. If the user selects several types
        // while it resolves, play the last selection and balance every bundle ref.
        void Request()
        {
            _playing = false;
            _replayButton.interactable = false;
            ShowNotice(Word("Loading preview…","正在加载预览…","正在載入預覽…"));
            if (_stage) _stage.gameObject.SetActive(false);
            if (_waiting) return;
            try
            {
                var names = new HashSet<string>();
                var pending = new HashSet<string>();
                void Need(string name)
                {
                    var address = ResTable.Get(name);
                    if (!address.IsValid) throw new InvalidOperationException("Unknown model " + name);
                    if (_bundles.Contains(address.Bundle)) return;
                    names.Add(name);
                    pending.Add(address.Bundle);
                }
                foreach (string name in Common) Need(name);
                var first = _wanted[0];
                Need(first.PreferAir && first.CanAttackAir ? BattleStage.ShowcaseAir : BattleStage.ShowcaseGround);
                foreach (var grade in _wanted) Need(BattleModelCatalog.Key(grade.ResName));
                if (names.Count == 0)
                {
                    StartPlayback();
                    return;
                }
                int token = _session;
                _waiting = true;
                var keys = new string[names.Count];
                names.CopyTo(keys);
                ResLoader.Instance.Preload(keys,() =>
                {
                    if (!this || token != _session || !isActiveAndEnabled)
                    {
                        Release(pending);
                        return;
                    }
                    _bundles.UnionWith(pending);
                    _waiting = false;
                    Request();
                });
            }
            catch (Exception ex) { Failed(ex); }
        }

        void StartPlayback()
        {
            if (!_texture)
            {
                _texture = new RenderTexture(BattleStage.ShowcaseWidth,BattleStage.ShowcaseHeight,24,RenderTextureFormat.ARGB32)
                {
                    name = "Codex attack preview", useMipMap = false, filterMode = FilterMode.Bilinear
                };
                if (!_texture.Create()) throw new InvalidOperationException("Cannot create preview texture");
                foreach (var screen in _screens) screen.texture = _texture;
            }
            if (!_stage) _stage = BattleStage.OpenShowcase(_texture);
            _stage.gameObject.SetActive(true);
            _stage.PlayShowcase(_wanted);
            _replayButton.interactable = true;
            _playing = true;
        }

        void LateUpdate()
        {
            Fit();
            if (!_playing) return;
            try
            {
                _stage.StepShowcase(Time.unscaledDeltaTime);
                if (!_screens[0].enabled) ShowNotice(null);
            }
            catch (Exception ex) { Failed(ex); }
        }

        void Failed(Exception ex)
        {
            Debug.LogWarning("[TowerCodex] " + ex);
            StopPlayback();
            _replayButton.interactable = true;
            ShowNotice(Word("Tap to retry","加载失败，点击重试","載入失敗，點擊重試"));
        }

        static void Release(IEnumerable<string> bundles)
        {
            foreach (string bundle in bundles) ResLoader.Instance.ReleaseBundle(bundle);
        }

        void StopPlayback()
        {
            ++_session;
            _playing = _waiting = false;
            foreach (var screen in _screens)
            {
                screen.enabled = false;
                screen.texture = null;
            }
            if (_stage) _stage.CloseShowcase();
            _stage = null;
            if (_texture)
            {
                _texture.Release();
                Destroy(_texture);
                _texture = null;
            }
            Release(_bundles);
            _bundles.Clear();
        }

        void OnDisable()
        {
            StopPlayback();
            _wanted = null;
        }
    }
}
