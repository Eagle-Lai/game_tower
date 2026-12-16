using System;
using UnityEditor.Media;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FTProject.EditorTools
{
    /// <summary>按手动时钟捕获 GameView，在 Unity 内编码带 HUD 的倍速 MP4。</summary>
    [InitializeOnLoad]
    public static class BalanceVideoRecorder
    {
        private const int MaxFrameWaitFrames = 900;

        private static readonly BindingFlags Flags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static string _output;
        private static string _frameDir;
        private static string _logPath;
        private static MediaEncoder _encoder;
        private static Texture2D _texture;
        private static string _temporaryOutput;
        private static int _width, _height, _frames, _stride, _strideCounter, _pendingFrame;
        private static double _actualFps, _speed;
        private static bool _sizeReady;
        private static int _sizeWait, _frameWait;
        private static EditorWindow _view;
        private static object _group;
        private static PropertyInfo _selection;
        private static int _oldIndex = -1, _addedIndex = -1;
        private static long _lastFrameBytes = -1;

        public static bool Running { get; private set; }
        public static int FrameCount { get { return _frames; } }
        public static string LastError { get; private set; }

        /// <summary>True when the replay may advance one more fixed tick.</summary>
        public static bool Ready
        {
            get { return Running && _sizeReady && _pendingFrame <= 0; }
        }

        static BalanceVideoRecorder()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Abort;
            EditorApplication.quitting += Abort;
        }

        public static void Begin(string outputMp4, int width, int height, double targetFps,
                                 double stepSeconds, double videoSpeed = 1.0)
        {
            if (Running) throw new InvalidOperationException("BalanceVideoRecorder is already running.");
            if (!EditorApplication.isPlaying || !SaveManager.IsTestStorage)
                throw new InvalidOperationException("Video capture requires an isolated PlayMode scene.");
            if (width < 16 || height < 16) throw new ArgumentOutOfRangeException("width");
            if (targetFps < 1 || targetFps > 60) throw new ArgumentOutOfRangeException("targetFps");
            if (stepSeconds <= 0 || stepSeconds > 0.1) throw new ArgumentOutOfRangeException("stepSeconds");

            // Small simulation step (matching the stored evidence) + every Nth tick captured.
            _stride = Mathf.Max(1, (int)Math.Round(1.0 / (targetFps * stepSeconds)));
            _actualFps = 1.0 / (stepSeconds * _stride);
            _strideCounter = 0;

            LastError = null; _frames = 0; _pendingFrame = 0;
            _sizeReady = false; _sizeWait = 0; _frameWait = 0; _lastFrameBytes = -1;
            _width = width; _height = height;
            string requested = Path.GetFullPath(outputMp4);
            _speed = videoSpeed > 0 ? videoSpeed : 1.0;
            // Only the requested cut is written; with a speed it gets the _Nx suffix and no 1x
            // master is produced (user decision 2026-10-23: only the fast cut is wanted).
            _output = DeliveredPath(requested, _speed);
            string dir = Path.GetDirectoryName(requested);
            Directory.CreateDirectory(dir);
            string token = Guid.NewGuid().ToString("N");
            _frameDir = Path.Combine(dir, "_frames_" + token);
            _temporaryOutput = Path.Combine(dir, token + ".mp4");
            Directory.CreateDirectory(_frameDir);
            _logPath = Path.ChangeExtension(requested, ".log.txt");
            Running = true;
            try
            {
                var video = new VideoTrackAttributes
                {
                    width = (uint)width, height = (uint)height, includeAlpha = false,
                    bitRateMode = VideoBitrateMode.High,
                    frameRate = new MediaRational(checked((int)Math.Round(_actualFps * _speed * 10000)), 10000)
                };
                _encoder = new MediaEncoder(_temporaryOutput, video);
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                ApplyGameViewSize(width, height);
            }
            catch (Exception e)
            {
                LastError = "Unity 无法创建 MP4 编码器或设置 GameView。" + e.Message;
                Abort();
                throw new InvalidOperationException(LastError, e);
            }
            Log("begin " + _output + " " + width + "x" + height + " step=" + stepSeconds.ToString("0.#####") +
                " stride=" + _stride + " fps=" + (_actualFps * _speed).ToString("0.###") +
                (Math.Abs(_speed - 1.0) < 0.001 ? "" : " speed=" + _speed.ToString("0.###")));
        }

        /// <summary>
        /// Resolves pending work. Returns true once the recorder can accept another tick.
        /// The replay calls this while waiting, so readiness must never depend on PushFrame.
        /// </summary>
        public static void ProbeReady()
        {
            if (!Running) return;
            if (!_sizeReady)
            {
                if (Screen.width == _width && Screen.height == _height)
                {
                    _sizeReady = true; _sizeWait = 0;
                    Log("gameview ready " + _width + "x" + _height);
                }
                else if (++_sizeWait > 3000)
                    throw new InvalidOperationException("GameView did not reach " + _width + "x" + _height +
                                                        " (actual " + Screen.width + "x" + Screen.height + ").");
                return;
            }
            if (_pendingFrame <= 0) return;

            string path = FramePath(_pendingFrame);
            if (++_frameWait > MaxFrameWaitFrames)
                throw new TimeoutException("等待 GameView 截图超时，请保持编辑器窗口可见。" + path);
            if (!File.Exists(path)) return;
            byte[] bytes;
            try
            {
                long size = new FileInfo(path).Length;
                if (size < 24 || size != _lastFrameBytes) { _lastFrameBytes = size; return; }
                bytes = File.ReadAllBytes(path);
            }
            catch (IOException) { return; }
            if (bytes.Length < 12 || Encoding.ASCII.GetString(bytes, bytes.Length - 8, 4) != "IEND") return;
            if (!_texture.LoadImage(bytes, false) || _texture.width != _width || _texture.height != _height)
                throw new InvalidDataException("截图尺寸异常，请保持 GameView 可见。");
            if (!_encoder.AddFrame(_texture)) throw new IOException("Unity 视频编码失败，帧 " + _pendingFrame);
            File.Delete(path);
            _lastFrameBytes = -1;
            _frames = _pendingFrame; _pendingFrame = 0; _frameWait = 0;
        }

        /// <summary>Requests one rendered frame; the replay blocks on Ready until it lands.</summary>
        public static void PushFrame()
        {
            if (!Running || !_sizeReady) return;
            if (++_strideCounter < _stride) return;
            _strideCounter = 0;
            if (_pendingFrame > 0) return;
            _pendingFrame = _frames + 1;
            ScreenCapture.CaptureScreenshot(FramePath(_pendingFrame));
        }

        public static bool End()
        {
            if (!Running) return false;
            bool ok = false;
            try
            {
                if (_pendingFrame > 0) throw new InvalidOperationException("最后一帧尚未完成。");
                if (_frames == 0) throw new InvalidOperationException("没有可用的画面。");
                var encoder = _encoder;
                _encoder = null;
                encoder.Dispose();
                if (!File.Exists(_temporaryOutput) || new FileInfo(_temporaryOutput).Length < 1024)
                    throw new IOException("Unity 没有生成有效的 MP4 文件。");
                if (File.Exists(_output)) File.Replace(_temporaryOutput, _output, null);
                else File.Move(_temporaryOutput, _output);
                ok = true;
            }
            catch (Exception error) { LastError = error.Message; }
            finally
            {
                Release();
                Log("end ok=" + ok + " frames=" + _frames + (LastError == null ? "" : " error=" + LastError));
            }
            return ok;
        }

        public static void Abort()
        {
            if (!Running) return;
            Release();
            Log("abort frames=" + _frames + (LastError == null ? "" : " error=" + LastError));
        }

        private static void Release()
        {
            Running = false; _sizeReady = false; _pendingFrame = 0;
            try { _encoder?.Dispose(); } catch (Exception e) { Log(e.Message); }
            _encoder = null;
            if (_texture != null) UnityEngine.Object.DestroyImmediate(_texture);
            _texture = null;
            RestoreGameViewSize();
            try { if (File.Exists(_temporaryOutput)) File.Delete(_temporaryOutput); } catch (IOException e) { Log(e.Message); }
            CleanupFrames();
        }

        private static void CleanupFrames()
        {
            try
            {
                if (!Directory.Exists(_frameDir)) return;
                foreach (string file in Directory.GetFiles(_frameDir, "frame_*.png")) File.Delete(file);
                if (Directory.GetFileSystemEntries(_frameDir).Length == 0) Directory.Delete(_frameDir);
            }
            catch { }
        }

        private static string FramePath(int index)
        {
            return Path.Combine(_frameDir, "frame_" + index.ToString("D6") + ".png");
        }

        /// <summary>
        /// 母版名 + 倍速 → 实际交付文件名（speed=1 时原样返回）。
        /// "L02_完整通关.mp4" + 2.0 → "L02_完整通关_2x.mp4"（1.5 → "_1p5x"）。
        /// 批量驱动也用它判断某一关是否已经录过，实现断点续跑。
        /// </summary>
        public static string DeliveredPath(string requestedPath, double speed)
        {
            if (speed <= 0) speed = 1.0;
            if (Math.Abs(speed - 1.0) < 0.001) return requestedPath;
            string tag = Math.Abs(speed % 1.0) < 0.001
                ? ((int)Math.Round(speed)).ToString(CultureInfo.InvariantCulture)
                : speed.ToString("0.##", CultureInfo.InvariantCulture).Replace(".", "p");
            return Path.Combine(Path.GetDirectoryName(requestedPath),
                Path.GetFileNameWithoutExtension(requestedPath) + "_" + tag + "x" + Path.GetExtension(requestedPath));
        }

        // ---- GameView resolution: same reflection route used by BalanceGameplayCapture ----

        private static void ApplyGameViewSize(int width, int height)
        {
            var assembly = typeof(Editor).Assembly;
            var viewType = assembly.GetType("UnityEditor.GameView");
            _view = EditorWindow.GetWindow(viewType);
            _selection = viewType.GetProperty("selectedSizeIndex", Flags);
            _oldIndex = (int)_selection.GetValue(_view, null);

            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = sizesType.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)
                .GetValue(null, null);
            _group = sizesType.GetProperty("currentGroup", Flags).GetValue(sizes, null);

            var sizeType = assembly.GetType("UnityEditor.GameViewSize");
            var mode = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(sizeType,
                new object[] { mode, width, height, "Balance video " + width + "x" + height });
            int index = (int)_group.GetType().GetMethod("GetTotalCount").Invoke(_group, null);
            _group.GetType().GetMethod("AddCustomSize").Invoke(_group, new[] { size });
            _addedIndex = index;
            _selection.SetValue(_view, index, null);
            _view.Repaint();
        }

        private static void RestoreGameViewSize()
        {
            try
            {
                if (_view == null || _selection == null) return;
                if (_oldIndex >= 0) _selection.SetValue(_view, _oldIndex, null);
                if (_addedIndex >= 0 && _group != null)
                    _group.GetType().GetMethod("RemoveCustomSize").Invoke(_group, new object[] { _addedIndex });
                _view.Repaint();
            }
            catch (Exception error) { Log("restore gameview failed: " + error.Message); }
            finally { _view = null; _group = null; _selection = null; _addedIndex = -1; _oldIndex = -1; }
        }

        private static void Log(string message)
        {
            try
            {
                string line = DateTime.Now.ToString("HH:mm:ss") + " " + message + Environment.NewLine;
                if (!string.IsNullOrEmpty(_logPath)) File.AppendAllText(_logPath, line, Encoding.UTF8);
            }
            catch { }
            Debug.Log("[BalanceVideo] " + message);
        }
    }
}
