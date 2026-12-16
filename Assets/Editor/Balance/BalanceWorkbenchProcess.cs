using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SimpleJSON;
using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    internal sealed class BalanceJob
    {
        internal string Root, Output, Command, Profile, Draft, Strategy, Transaction;
        internal int Level, Seed;
        internal double Step;
        internal bool AllProfiles;
    }

    /// <summary>One managed job per editor. Only the main thread publishes changes to the project.</summary>
    [InitializeOnLoad]
    public static class BalanceWorkbenchProcess
    {
        private const string TerminalKey = "FT.Balance.ManagedResult";
        private static readonly StringBuilder Output = new StringBuilder();
        private static readonly object Gate = new object();
        private static CancellationTokenSource _cancel;
        private static Task<Action> _task;
        private static double _lastPersist, _elapsed;
        private static DateTime _started;
        private static bool _recovered;
        public static string JobId { get; private set; }
        public static string Command { get; private set; }
        public static string DirectoryPath { get; private set; }
        public static int ExitCode { get; private set; } = int.MinValue;
        public static string Failure { get; private set; }
        public static bool Running => _task != null;
        public static bool IsMutation => Command == "apply" || Command == "rollback";
        public static double ElapsedSeconds => Running ? Math.Max(0, (DateTime.UtcNow - _started).TotalSeconds) : _elapsed;
        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        public static string Log { get { lock (Gate) return Output.ToString(); } }
        public static event Action Completed;

        static BalanceWorkbenchProcess()
        {
            EditorApplication.update += Poll;
            EditorApplication.quitting += Cancel;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode && Running) Cancel();
            };
            string saved = SessionState.GetString(TerminalKey, "");
            if (string.IsNullOrEmpty(saved)) return;
            var result = JSON.Parse(saved);
            JobId = result["jobId"].Value;
            Command = result["command"].Value;
            DirectoryPath = result["directory"].Value;
            ExitCode = result["exitCode"].AsInt;
            _elapsed = result["seconds"].AsDouble;
            _recovered = true;
            Append("脚本重载前任务已结束 " + JobId + " · " + ExitCode);
        }

        internal static bool Start(BalanceJob job)
        {
            if (Running || EditorApplication.isCompiling || EditorApplication.isUpdating) return false;
            if (EditorApplication.isPlayingOrWillChangePlaymode && (job.Command == "apply" || job.Command == "rollback"))
            {
                Append("应用和回滚需要退出播放模式。");
                return false;
            }
            lock (Gate) Output.Clear();
            bool locked = false;
            try
            {
                job.Root = ProjectRoot;
                Directory.CreateDirectory(job.Output);
                DirectoryPath = job.Output;
                JobId = Path.GetFileName(job.Output);
                Command = job.Command;
                ExitCode = int.MinValue;
                Failure = null;
                _recovered = false;
                _started = DateTime.UtcNow;
                _lastPersist = double.NegativeInfinity;
                SessionState.EraseString(TerminalKey);
                File.WriteAllText(Path.Combine(job.Output, "editor-job.json"), Receipt().ToString(2));
                Append("Unity C# · " + Command + " · " + job.Profile);
                // Delay domain reload until the result and any backups have been published.
                EditorApplication.LockReloadAssemblies();
                locked = true;
                _cancel = new CancellationTokenSource();
                var token = _cancel.Token;
                _task = Task.Run(() => BalancePipeline.Prepare(job, token, Append), token);
                return true;
            }
            catch (Exception ex)
            {
                if (locked) EditorApplication.UnlockReloadAssemblies();
                _cancel?.Dispose();
                _cancel = null;
                Append(ex.Message);
                return false;
            }
        }

        public static void Cancel()
        {
            if (!Running || _cancel.IsCancellationRequested) return;
            _cancel.Cancel();
            Append("已请求取消，未提交的配置将丢弃。");
            try { File.WriteAllText(Path.Combine(DirectoryPath, "cancel.request"), DateTime.UtcNow.ToString("O")); }
            catch (Exception e) { Append(e.Message); }
        }

        private static void Append(string message)
        {
            lock (Gate)
            {
                Output.AppendLine(message);
                if (Output.Length > 250000) Output.Remove(0, Output.Length - 200000);
            }
        }

        private static JSONNode Receipt()
        {
            var node = new JSONObject();
            node["jobId"] = JobId;
            node["directory"] = DirectoryPath;
            node["command"] = Command;
            node["exitCode"] = ExitCode;
            node["seconds"] = ElapsedSeconds;
            if (!string.IsNullOrEmpty(Failure)) node["error"] = Failure;
            return node;
        }

        private static void PersistLog()
        {
            try { File.WriteAllText(Path.Combine(DirectoryPath, "editor.log"), Log, ConfigTransaction.Utf8); }
            catch (Exception e) { Append("Cannot persist diagnostic log: " + e.Message); }
        }

        private static void Poll()
        {
            if (!Running) return;
            if (EditorApplication.timeSinceStartup - _lastPersist > 1)
            {
                _lastPersist = EditorApplication.timeSinceStartup;
                PersistLog();
            }
            if (!IsMutation && ElapsedSeconds > (Command == "simulate" ? 3600 : 600)) Cancel();
            if (!_task.IsCompleted) return;
            try
            {
                Action publish = _task.GetAwaiter().GetResult();
                _cancel.Token.ThrowIfCancellationRequested();
                if (IsMutation && EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("进入播放模式，已取消正式写入。");
                publish?.Invoke();
                ExitCode = 0;
                Append("任务完成 " + DirectoryPath);
            }
            catch (OperationCanceledException) { ExitCode = 2; Failure = "任务已取消。"; Append(Failure); }
            catch (Exception ex) { ExitCode = 1; Failure = ex.Message; Append(ex.ToString()); }
            finally
            {
                _elapsed = ElapsedSeconds;
                _task = null;
                _cancel.Dispose();
                _cancel = null;
                try
                {
                    var result = Receipt();
                    SessionState.SetString(TerminalKey, result.ToString());
                    try { File.WriteAllText(Path.Combine(DirectoryPath, "result.json"), result.ToString(2)); }
                    catch (Exception e) { Append(e.Message); }
                    PersistLog();
                    if (IsMutation && ExitCode == 0) AssetDatabase.Refresh();
                    var handlers = Completed;
                    if (handlers != null)
                        foreach (Action handler in handlers.GetInvocationList())
                            try { handler(); } catch (Exception e) { Append(e.Message); }
                }
                finally { EditorApplication.UnlockReloadAssemblies(); }
            }
        }
    }
}
