using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>两个入口共用原图鉴，关闭时交还给打开它的菜单。</summary>
    public abstract class CodexView : MonoBehaviour
    {
        private Action _returnToMenu;
        private string _logicalName;
        private int _requestVersion;

        internal static bool Open(bool towers, Action returnToMenu)
        {
            string key = towers ? TowerCodexView.LogicalName : MonsterCodexView.LogicalName;
            var view = UIManager.Instance.Open<CodexView>(key, UILayout.NormalPanel);
            if (!view)
            {
                UIManager.Instance.Close(key);
                return false;
            }
            view._logicalName = key;
            view._returnToMenu = returnToMenu;
            return true;
        }

        protected Button Btn(string path) => transform.Find("Panel/" + path).GetComponent<Button>();
        protected TMP_Text TextAt(string path) => transform.Find("Panel/" + path).GetComponent<TMP_Text>();

        protected virtual void Awake()
        {
            Btn("CloseBtn").onClick.AddListener(Close);
            Btn("RetryBtn").onClick.AddListener(Retry);
        }

        protected void OnEnable()
        {
            EventDispatcher.AddEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
            Refresh();
        }

        protected virtual void OnDisable()
        {
            _requestVersion++;
            EventDispatcher.RemoveEventListener<int>(EventName.LanguageChangedEvent, OnLanguageChanged);
        }

        protected abstract void Refresh();
        protected virtual void OnLanguageChanged(int language) => Refresh();

        private void Retry()
        {
            int version = ++_requestVersion;
            Btn("RetryBtn").interactable = false;
            TextAt("Empty").text = Localization.Get("Loading config...") ?? "Loading config...";
            Configs.LoadAsync(ok =>
            {
                if (this && version == _requestVersion && isActiveAndEnabled) Refresh();
            });
        }

        protected void LateUpdate()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) Close();
        }

        protected virtual void Close()
        {
            UIManager.Instance.Close(_logicalName);
            _returnToMenu?.Invoke();
        }
    }
}
