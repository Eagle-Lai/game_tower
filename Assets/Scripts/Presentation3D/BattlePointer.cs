using UnityEngine;

namespace FTProject
{
    /// <summary>Once cancelled, the whole contact sequence stays cancelled until all fingers lift.</summary>
    public struct BattleTouchSequence
    {
        int _owner;
        bool _tracking, _cancelled;

        public bool Accept(int count, int id, TouchPhase phase)
        {
            if (count == 0)
            {
                this = default;
                return true;
            }
            if (!_tracking)
            {
                _owner = id;
                _tracking = true;
            }
            _cancelled |= count > 1 || phase == TouchPhase.Canceled || id != _owner;
            return !_cancelled;
        }
    }

    internal static class BattlePointer
    {
        static BattleTouchSequence _sequence;
        static int _frame = -1;
        static bool _valid;

        public static bool Valid
        {
            get
            {
                if (_frame != Time.frameCount)
                {
                    _frame = Time.frameCount;
                    int count = Input.touchCount;
                    var touch = count > 0 ? Input.GetTouch(0) : default;
                    _valid = _sequence.Accept(count, touch.fingerId, touch.phase);
                }
                return _valid;
            }
        }

        public static bool Owns(int pointerId) => Valid &&
            (pointerId < 0 ? Input.touchCount == 0 : Input.touchCount == 1 && Input.GetTouch(0).fingerId == pointerId);
        public static Vector2 Position => Input.touchCount == 1 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
    }
}
