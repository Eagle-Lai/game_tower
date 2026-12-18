using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace FTProject
{
    // ResLoader has one handle per logical name. The suspended campaign may still own
    // the same mixer, catalog or clip when a scene finishes or a pending load returns.
    internal static class AudioAssets
    {
        sealed class Entry
        {
            internal Object asset;
            internal int users;
            internal Action<Object> loaded;
        }

        static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        internal static void Clear() => entries.Clear();

        internal static void Acquire<T>(string key, Action<T> ready) where T : Object
        {
            if (entries.TryGetValue(key, out var entry))
            {
                entry.users++;
                if (entry.asset) ready((T)entry.asset);
                else entry.loaded += value => ready((T)value);
                return;
            }

            entry = new Entry { users = 1, loaded = value => ready((T)value) };
            entries.Add(key, entry);
            ResLoader.Instance.LoadAsync<T>(key, value =>
            {
                if (!entries.TryGetValue(key, out var current) || current != entry) return;
                entry.asset = value;
                if (!value) entries.Remove(key);
                var callbacks = entry.loaded;
                entry.loaded = null;
                callbacks(value);
            });
        }

        internal static void Release(string key)
        {
            if (!entries.TryGetValue(key, out var entry) || --entry.users > 0) return;
            entries.Remove(key);
            ResLoader.Instance.Release(key);
        }
    }
}
