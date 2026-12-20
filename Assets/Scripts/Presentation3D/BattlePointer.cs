using System.Collections.Generic;
using UnityEngine.EventSystems;
using FTProject.AOT;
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
        static BattleContact _contact;
        static bool _suppressRelease;
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        static EventSystem _events;
        static PointerEventData _pointer;

        internal static void Reset()
        {
            _sequence = default;
            _suppressRelease = false;
            _frame = -1;
            _events = null;
            _pointer = null;
            Hits.Clear();
        }

        // 所有战场和按钮读取同一帧的输入，触摸时忽略系统模拟的鼠标事件。
        internal static BattleContact Contact
        {
            get
            {
                if (_frame == Time.frameCount) return _contact;
                _frame = Time.frameCount;
                int count = Input.touchCount;
                var touch = count > 0 ? Input.GetTouch(0) : default;
                _contact = new BattleContact
                {
                    count = count,
                    finger = count > 0 ? touch.fingerId : -1,
                    valid = _sequence.Accept(count, touch.fingerId, touch.phase),
                    position = count > 0 ? touch.position : (Vector2)Input.mousePosition,
                    down = count > 0 ? touch.phase == TouchPhase.Began : Input.GetMouseButtonDown(0),
                    up = count > 0 ? touch.phase == TouchPhase.Ended : Input.GetMouseButtonUp(0),
                    held = count > 0 ? touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled : Input.GetMouseButton(0)
                };
                if (!_contact.held && !_contact.up) _suppressRelease = false;
                if (BackPressed && _contact.held) _suppressRelease = true;
                if (_suppressRelease)
                {
                    _contact.valid = false;
                    if (_contact.up) _suppressRelease = false;
                }
                return _contact;
            }
        }

        internal static void SuppressRelease()
        {
            if (Contact.held) _suppressRelease = true;
        }

        internal static bool OverUI(Vector2 pixel)
        {
            if (!Screen.safeArea.Contains(pixel) || SharedBattleControls.HasModal) return true;
            var current = EventSystem.current;
            if (!current) return false;
            if (current != _events)
            {
                _events = current;
                _pointer = new PointerEventData(current);
            }
            _pointer.Reset();
            _pointer.position = pixel;
            current.RaycastAll(_pointer, Hits);
            bool hit = Hits.Count != 0;
            Hits.Clear();
            return hit;
        }

        internal static bool BackPressed => Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1);
        // Space is a camera command. Unity also maps it to Submit on the last focused Button.
        internal static bool CanActivate => Valid && !BackPressed && !Input.GetKeyDown(KeyCode.Space);
        public static bool Valid => Contact.valid;
        public static bool Owns(int pointerId) => Valid &&
            (pointerId < 0 ? Contact.count == 0 : Contact.count == 1 && Contact.finger == pointerId);
        public static Vector2 Position => Contact.position;
    }
}
