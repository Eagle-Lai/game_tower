using System.Collections.Generic;
using UnityEngine;

namespace FTProject.AOT
{
    // 实例随所属战场销毁。预览模型使用独立材质和池，避免污染实战模型。
    public sealed class BattleActor
    {
        public readonly GameObject Prefab;
        public readonly Transform Root;
        public readonly IBattleActor View;
        public bool Fresh;
        public int Frame { get; private set; }
        public double FlameUntil;
        readonly Stack<BattleActor> idle;
        bool returned;

        internal BattleActor(GameObject prefab, Transform parent, Material preview, Stack<BattleActor> idle)
        {
            Prefab = prefab;
            this.idle = idle;
            var instance = Object.Instantiate(prefab, parent, false);
            Root = instance.transform;
            View = instance.GetComponent<IBattleActor>();
            if (View == null) throw new System.InvalidOperationException("E-MODEL " + prefab.name);
            if (preview)
                foreach (var part in instance.GetComponentsInChildren<Renderer>()) part.sharedMaterial = preview;
        }

        internal void Reset()
        {
            returned = false;
            Fresh = true;
            FlameUntil = 0;
            Root.rotation = Quaternion.identity;
            Root.gameObject.SetActive(true);
        }

        public void Place(Vector3 position, float size)
        {
            Frame = Time.frameCount;
            Root.position = position;
            Root.localScale = Vector3.one * size;
        }

        public void Run(Quaternion heading, float distance, float delta, bool slowed, bool warning = false)
        {
            View.Run(heading, distance, delta, Fresh, slowed, warning);
            Fresh = false;
        }

        public void Release()
        {
            if (returned) return;
            returned = true;
            Root.gameObject.SetActive(false);
            if (idle.Count < BattleActorPool.MaxIdle) idle.Push(this);
            else Object.Destroy(Root.gameObject);
        }
    }

    public sealed class BattleActorPool
    {
        public const int MaxIdle = 512;
        readonly Dictionary<GameObject, Stack<BattleActor>> models = new Dictionary<GameObject, Stack<BattleActor>>();
        readonly Dictionary<GameObject, Stack<BattleActor>> previews = new Dictionary<GameObject, Stack<BattleActor>>();

        public BattleActor Rent(GameObject prefab, Transform parent, Material preview = null)
        {
            var pools = preview ? previews : models;
            if (!pools.TryGetValue(prefab, out var idle))
                pools.Add(prefab, idle = new Stack<BattleActor>());
            var model = idle.Count == 0 ? new BattleActor(prefab, parent, preview, idle) : idle.Pop();
            if (model.Root.parent != parent) model.Root.SetParent(parent, false);
            model.Reset();
            return model;
        }

        struct Death
        {
            public BattleActor model;
            public double start, last;
            public float size, height;
        }

        readonly List<Death> deaths = new List<Death>();
        public bool HasDeaths => deaths.Count > 0;

        // 外部提供时间，以保留每个玩法的暂停、倍速和最后一波收尾规则。
        public void Die(BattleActor model, double now, float size, float height = 0)
        {
            deaths.Add(new Death { model = model, start = now, last = now, size = size, height = height });
        }

        public void UpdateDeaths(double now, bool clear = false)
        {
            for (int i = deaths.Count - 1; i >= 0; i--)
            {
                var item = deaths[i];
                float age = Mathf.Max(0, (float)(now - item.start));
                float delta = Mathf.Max(0, (float)(now - item.last));
                if (clear || !item.model.View.PlayDeath(age, delta, item.size, item.height))
                {
                    item.model.Release();
                    deaths.RemoveAt(i);
                    continue;
                }
                item.last = now;
                deaths[i] = item;
            }
        }
    }
}
