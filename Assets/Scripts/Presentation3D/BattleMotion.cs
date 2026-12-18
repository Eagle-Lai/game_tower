using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace FTProject
{
    /// <summary>In-place skeletal clips. The stage supplies simulated time, the codex supplies real time.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class BattleMotion : MonoBehaviour
    {
        public enum Action { Run, Death }
        public AnimationClip[] Clips;
        // Travel per complete left/right cycle in the unscaled Maya rig, in metres.
        public float RunStride = .48f;
        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        AnimationClipPlayable[] _tracks;
        int _active = -1, _outgoing = -1;
        float _blend;

        void Awake()
        {
            // Only the prefab needs the preview controller. Runtime instances are driven
            // exclusively by the manual graph, including while the battle clock is paused.
            if (Application.IsPlaying(gameObject))
                GetComponent<Animator>().runtimeAnimatorController = null;
        }

        void Prepare()
        {
            if (_graph.IsValid()) return;
            _graph = PlayableGraph.Create("Enemy motion");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(_graph, "Skeleton", GetComponent<Animator>());
            _mixer = AnimationMixerPlayable.Create(_graph, Clips.Length);
            output.SetSourcePlayable(_mixer);
            _tracks = new AnimationClipPlayable[Clips.Length];
            for (int i = 0; i < Clips.Length; i++)
            {
                var track = AnimationClipPlayable.Create(_graph, Clips[i]);
                track.SetSpeed(0);
                _graph.Connect(track, 0, _mixer, i);
                _tracks[i] = track;
            }
            _graph.Play();
        }

        void OnDisable()
        {
            if (_graph.IsValid()) _graph.Destroy();
            _tracks = null;
            _active = _outgoing = -1;
        }

        internal void ResetMotion()
        {
            if (_graph.IsValid())
                for (int i = 0; i < Clips.Length; i++) _mixer.SetInputWeight(i, 0);
            _active = _outgoing = -1;
        }

        internal bool Ready => Clips != null && Clips.Length == 2 &&
            Clips[(int)Action.Run] && Clips[(int)Action.Death] && RunStride > 0;

        // The stride is evaluated from actual travel, independent of render rate and slow effects.
        internal void RunAtDistance(float modelDistance, float delta) =>
            Sample(Action.Run, Mathf.Repeat(modelDistance / RunStride, 1), delta);

        public float PlayDeath(float elapsed, float delta)
        {
            float end = Clips[(int)Action.Death].length;
            Sample(Action.Death, elapsed / end, delta);
            // Keep the landing pose visible before returning the model to its pool.
            return 1 - Mathf.SmoothStep(0, 1, (elapsed - end) / .12f);
        }

        internal void Sample(Action action, float phase, float dt)
        {
            if (!isActiveAndEnabled) return;
            Prepare();
            int index = (int)action;
            if (_active != index)
            {
                if (_outgoing >= 0) _mixer.SetInputWeight(_outgoing, 0);
                _outgoing = _active;
                _active = index;
                _blend = _outgoing < 0 ? 1 : 0;
            }
            _tracks[index].SetTime(Mathf.Clamp01(phase) * Clips[index].length);
            _blend = Mathf.Min(1, _blend + dt / .055f);
            _mixer.SetInputWeight(index, _blend);
            if (_outgoing >= 0)
            {
                _mixer.SetInputWeight(_outgoing, 1 - _blend);
                if (_blend >= 1) _outgoing = -1;
            }
            _graph.Evaluate(0);
        }
    }
}
