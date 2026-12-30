using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// The files with everything there is to see and hear: the hall and its light, the stones and brooms, the
    /// letters for the scoreboards, and the sounds. tools\arena makes them. They are only open while curling is on.
    /// </summary>
    internal static class Bundle
    {
        /// <summary>
        /// curling.bundle is the hall and the sounds. The shapes and pictures the hall is made of are in curling-1.bundle
        /// and so on: packed as tightly as they are, one file would take the game three times as long to unpack.
        /// </summary>
        private const int Parts = 7;

        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static AssetBundleCreateRequest[] opened;
        private static AssetBundleRequest reading;

        /// <summary>The whole hall. Null until it is loaded, or if the file isn't any good.</summary>
        public static GameObject Hall { get; private set; }

        /// <summary>Where each letter is in the picture of them.</summary>
        public static string Glyphs { get; private set; }

        /// <summary>What the scoreboards' letters are made of.</summary>
        public static Material Board => Material("Board");

        /// <summary>A stone as the ice mirrors it.</summary>
        public static Material Mirrored => Material("Mirrored");

        /// <summary>Lines on the ice, see <see cref="Strokes"/>.</summary>
        public static Material Mark => Material("Mark");

        private static Material Material(string name) => materials.TryGetValue(name, out var material) ? material : null;

        /// <summary>All of a set of sounds: those called after it with a number behind it, or just like it.</summary>
        public static AudioClip[] Clips(string set) =>
            clips.Values.Where(c => c.name == set || c.name.StartsWith(set + "-", StringComparison.Ordinal)).OrderBy(c => c.name, StringComparer.Ordinal).ToArray();

        /// <summary>In the background, over a few frames.</summary>
        public static IEnumerator Load()
        {
            if (Hall) yield break;
            var paths = Enumerable.Range(0, Parts + 1).Select(i => Plugin.File("arena", i == 0 ? "curling.bundle" : $"curling-{i}.bundle")).ToArray();
            foreach (string path in paths)
            {
                if (IsWhole(path)) continue;
                Log.Error("missing or damaged: " + path);
                yield break;
            }
            var opening = opened = paths.Select(path => AssetBundle.LoadFromFileAsync(path)).ToArray();
            for (int i = 0; i < opening.Length; i++)
            {
                yield return opening[i];
                if (opened != opening) yield break;    // called off
                if (opening[i].assetBundle) continue;
                Log.Error("the game could not open " + paths[i]);
                yield break;
            }
            var read = reading = opening[0].assetBundle.LoadAllAssetsAsync();
            yield return read;
            if (reading != read) yield break;
            foreach (var asset in read.allAssets)
            {
                switch (asset)
                {
                    case GameObject hall when hall.name == "Hall": Hall = hall; break;
                    case Material material: materials[material.name] = material; break;
                    case AudioClip clip: clips[clip.name] = clip; break;
                    case TextAsset text when text.name == "glyphs": Glyphs = text.text; break;
                }
            }
            reading = null;
            if (!Hall) Log.Error("there is no hall in " + paths[0]);
        }

        public static void Unload()
        {
            Hall = null;
            Glyphs = null;
            clips.Clear();
            materials.Clear();
            // What is still being read can't be called off, only waited for. Left alone, it could not be opened again.
            if (reading != null) _ = reading.allAssets;
            reading = null;
            foreach (var one in opened ?? Array.Empty<AssetBundleCreateRequest>())
                if (one.assetBundle) one.assetBundle.Unload(true);
            opened = null;
        }

        /// <summary>
        /// Whether the file is there with all of its bytes. One that was cut off, by a full disk for instance,
        /// would take the whole game down.
        /// </summary>
        private static bool IsWhole(string path)
        {
            try
            {
                using var file = File.OpenRead(path);
                var start = new byte[80];
                if (file.Read(start, 0, 64) < 64) return false;
                // "UnityFS", a number, two names that end with a zero, and then how long the file is
                int at = 12;
                for (int name = 0; name < 2; name++) at = Array.IndexOf(start, (byte)0, at) + 1;
                long length = 0;
                for (int i = 0; i < 8; i++) length = length << 8 | start[at + i];
                return length == file.Length;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
