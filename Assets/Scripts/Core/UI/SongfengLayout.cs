using UnityEngine;

namespace FTProject
{
    /// <summary>The parent is already inset for the screen's safe area. The roof extends above the paper panel.</summary>
    public static class SongfengLayout
    {
        public static void Brand(Transform root, Language language)
        {
            var title = root.Find("Panel/GameTitle");
            var logo = root.Find("Panel/Logo");
            if (!logo || !title) return;
            bool useCalligraphy = language != Language.English;
            var plate = root.Find("Panel/BrandPlate");
            if (plate) plate.gameObject.SetActive(!useCalligraphy);
            logo.gameObject.SetActive(useCalligraphy);
            title.gameObject.SetActive(!useCalligraphy);
        }

        // Authoring coordinates are measured from each edge of a 1920 × 1080 safe area.
        public static void PlaceHud(RectTransform root, float k)
        {
            void Pin(string name, float ax, float ay, float x, float y)
            {
                var rect = root.Find(name) as RectTransform;
                if (!rect) return;
                rect.anchorMin = rect.anchorMax = new Vector2(ax,ay);
                rect.pivot = new Vector2(.5f,.5f);
                rect.localScale = new Vector3(k,k,1);
                rect.anchoredPosition = new Vector2(x*k,y*k);
            }
            Pin("Bg_Gold",0,1,128,-56);
            Pin("Bg_Hp",0,1,358,-56);
            Pin("Bg_Round",.5f,1,0,-64);
            Pin("Btn_Intro",1,1,-93,-56);
            Pin("Btn_PreviousWave",1,1,-275,-56);
            Pin("Btn_RestartWave",1,1,-481,-56);
            Pin("Btn_Pause",1,1,-662,-56);
            for (int i = 0; i < TowerPresentation.KindCount; i++)
                Pin("Btn_Tower_" + TowerCodexItem.IconSuffix(i+1),0,0,113+174*i,88);
            Pin("StartButton",1,0,-194,73);
            Pin("SpeedButton",1,0,-460,69);
        }

        public static void Refresh(RectTransform root, string page)
        {
            float w = root.rect.width, h = root.rect.height;
            if (page == "HudView")
            {
                PlaceHud(root, Mathf.Min(w / 1920f, h / 1080f, 1));
                return;
            }

            var panel = root.Find("Panel") as RectTransform;
            if (!panel) return;
            float x = 0, y = 0;
            float scale;
            if (page == "MainMenuView" || page == "SplashView" || page == "LoadingView")
            {
                scale = Mathf.Min(w/1920f, h/1080f);
                if (page == "MainMenuView") x = (w-1920f*scale)*.32f;
                if (page == "LoadingView") y = -(h-1080f*scale)*.34f;
            }
            else if (page == "TowerInfoView")
            {
                scale = Mathf.Min(1, w/(panel.rect.width+48), h/(panel.rect.height+100));
                x = Mathf.Max(0, (w - panel.rect.width*scale)*.5f - 120*scale);
                var view = root.GetComponent<TowerInfoView>();
                if (view && view.PlaceOnLeft) x *= -1;
            }
            else
            {
                scale = Mathf.Min(w/(panel.rect.width+54), h/(panel.rect.height+144),1.1f);
                y = -54*scale;
            }
            panel.localScale = new Vector3(scale,scale,1);
            panel.anchoredPosition = new Vector2(x,y);
        }
    }
}
