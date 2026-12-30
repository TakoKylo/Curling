using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Curling
{
    /// <summary>Stones and brooms to look at, made from the pieces that came with the hall.</summary>
    internal static class Things
    {
        private static readonly int Team = Shader.PropertyToID("_Team"), Glow = Shader.PropertyToID("_Glow"), Here = Shader.PropertyToID("_Here"), Strength = Shader.PropertyToID("_Strength");

        /// <summary>How far the shadow under a stone goes, in its own radii.</summary>
        private const float ShadowReach = 2.6f;
        private const float FadeSeconds = 0.35f;

        private static readonly Dictionary<(Material, PlayerTeam), Material> painted = new Dictionary<(Material, PlayerTeam), Material>();
        private static readonly List<StoneShape> leaving = new List<StoneShape>();

        /// <summary>The colour of a team's handles and broom heads.</summary>
        public static Color ColorOf(PlayerTeam team) => (team == PlayerTeam.Red ? new Color32(0xD2, 0x1C, 0x2B, 255) : new Color32(0x1C, 0x47, 0xD6, 255));

        /// <summary>Another of one of the hall's pieces, in a team's colour. Null while there is no hall.</summary>
        public static Transform Make(string name, Transform under, PlayerTeam team)
        {
            var piece = HallView.Piece(name);
            if (!piece) return null;
            var made = Object.Instantiate(piece.gameObject, under, false).transform;
            made.name = name;
            foreach (var renderer in made.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = Paint(renderer.sharedMaterial, team);
            return made;
        }

        /// <summary>A material in a team's colour. One for all the things that have it.</summary>
        public static Material Paint(Material material, PlayerTeam team)
        {
            if (!material || !material.HasProperty(Team)) return material;
            if (painted.TryGetValue((material, team), out var made) && made) return made;
            made = new Material(material) { name = material.name + " " + team };
            made.SetColor(Team, ColorOf(team).linear);
            painted[(material, team)] = made;
            return made;
        }

        /// <summary>A stone with its shadow and what the ice mirrors of it. It comes in and goes softly.</summary>
        public sealed class StoneShape
        {
            private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            private readonly List<Renderer> granite = new List<Renderer>();
            private readonly Renderer shadow;
            private float here, glow;
            private bool changed = true;

            public readonly Transform Root;

            /// <summary>Whether it should be there. If not it fades away.</summary>
            public bool Wanted = true;

            /// <summary>Lights up, from 0 to 1.</summary>
            public float Shining;

            public bool IsGone => !Root || !Wanted && here <= 0f;

            public StoneShape(PlayerTeam team, bool atOnce = false)
            {
                Root = new GameObject("Curling Stone").transform;
                Root.SetParent(HallView.Root, false);
                here = atOnce ? 1f : 0f;
                var stone = Make("Stone", Root, team);
                if (!stone) return;
                var mirrored = Paint(Bundle.Mirrored, team);
                foreach (var part in stone.GetComponentsInChildren<MeshRenderer>())
                {
                    granite.Add(part);
                    part.shadowCastingMode = ShadowCastingMode.On;
                    if (!mirrored) continue;
                    var image = Object.Instantiate(part.gameObject, stone, false).GetComponent<MeshRenderer>();
                    image.sharedMaterial = mirrored;
                    image.shadowCastingMode = ShadowCastingMode.Off;
                    granite.Add(image);
                }
                var under = Make("Under", Root, team);
                under.localPosition = new Vector3(0f, 0.002f, 0f);
                under.localScale = Vector3.one * (Plan.StoneRadius * ShadowReach);
                shadow = under.GetComponentInChildren<Renderer>();
            }

            public void Tick()
            {
                if (!Root) return;
                float next = Mathf.MoveTowards(here, Wanted ? 1f : 0f, Time.deltaTime / FadeSeconds);
                if (next != here || Shining != glow || changed)
                {
                    here = next;
                    glow = Shining;
                    changed = false;
                    // Most of the time a stone needs nothing of its own, and is drawn together with the others.
                    bool plain = here >= 1f && glow <= 0f;
                    block.Clear();
                    block.SetFloat(Here, here);
                    block.SetColor(Glow, new Color(1f, 0.93f, 0.72f) * (glow * 0.9f));
                    foreach (var part in granite) part.SetPropertyBlock(plain ? null : block);
                    block.Clear();
                    block.SetFloat(Strength, here);
                    if (shadow) shadow.SetPropertyBlock(plain ? null : block);
                }
            }

            /// <summary>Nobody needs it any more: it fades where it is.</summary>
            public void Leave()
            {
                Wanted = false;
                if (Root) leaving.Add(this);
            }

            public void Remove()
            {
                if (Root) Object.Destroy(Root.gameObject);
            }
        }

        public static void Tick()
        {
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                leaving[i].Tick();
                if (!leaving[i].IsGone) continue;
                leaving[i].Remove();
                leaving.RemoveAt(i);
            }
        }

        public static void Clean()
        {
            foreach (var stone in leaving) stone.Remove();
            leaving.Clear();
            foreach (var material in painted.Values)
                if (material) Object.Destroy(material);
            painted.Clear();
        }
    }
}
