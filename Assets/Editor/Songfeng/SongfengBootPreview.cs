using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FTProject.EditorTools
{
    /// <summary>Capture the existing isolated Boot flow without changing startup timings or the user's save.</summary>
    internal static class SongfengBootPreview
    {
        const string Key = "FT.Songfeng.CaptureBoot";
        const string BootMenu = "Tools/塔防/3D/Play Boot with isolated save";
        static readonly HashSet<string> Captured = new HashSet<string>();
        static double start;
        static float splashStart;
        static int frame;

        [MenuItem("Tools/塔防/松风别苑/记录隔离启动画面")]
        static void StartCapture()
        {
            string dir = EditorUtil.ProjectPath("Library/SongfengBoot/" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Start(dir);
        }

        public static void Start(string folder)
        {
            folder = EditorUtil.ProjectPath(folder);
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                BuildPipeline.isBuildingPlayer || SaveManager.IsTestStorage || Directory.Exists(folder))
                throw new InvalidOperationException("Capture requires Edit Mode and a new output directory.");
            Directory.CreateDirectory(folder);
            SessionState.SetString(Key, folder);
            if (!EditorApplication.ExecuteMenuItem(BootMenu))
            {
                Stop();
                throw new InvalidOperationException("Isolated Boot launch is unavailable. Check for an unsaved scene.");
            }
            Debug.Log("[Songfeng] Boot capture in " + folder);
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Stop();
                if (state != PlayModeStateChange.EnteredPlayMode || string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
                Captured.Clear();
                frame = -1;
                start = EditorApplication.timeSinceStartup;
                splashStart = -1;
                Canvas.willRenderCanvases += OnFrame;
            };
        }

        static void Stop()
        {
            Canvas.willRenderCanvases -= OnFrame;
            SessionState.EraseString(Key);
        }

        static void OnFrame()
        {
            if (!Application.isPlaying || !SaveManager.IsTestStorage || EditorApplication.timeSinceStartup - start > 90)
            {
                Stop();
                return;
            }
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            if (Capture<HotUpdateView>() || Capture<LoadingView>()) return;
            if (Object.FindObjectOfType<SplashView>())
            {
                if (splashStart < 0) splashStart = Time.unscaledTime;
                if (Time.unscaledTime - splashStart > .8f) Capture<SplashView>();
                return;
            }
            if (Capture<MainMenuView>()) Stop();
        }

        static bool Capture<T>() where T : MonoBehaviour
        {
            string name = typeof(T).Name;
            if (Captured.Contains(name)) return false;
            var view = Object.FindObjectOfType<T>();
            if (!view || !view.isActiveAndEnabled) return false;
            var fade = view.GetComponent<CanvasGroup>();
            if (fade && fade.alpha < .99f) return false;
            string file = Path.Combine(SessionState.GetString(Key, ""), name + ".png");
            if (File.Exists(file)) return false;
            Captured.Add(name);
            ScreenCapture.CaptureScreenshot(file);
            return true;
        }
    }
}
