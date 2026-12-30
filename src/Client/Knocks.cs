using System.Collections.Generic;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// The clack of granite on granite. The news of it comes a little earlier than the picture does, so it waits
    /// until the two stones are seen to touch.
    /// </summary>
    internal static class Knocks
    {
        private const float WaitAtMost = 0.25f, Touching = 2f * Plan.StoneRadius + 0.05f;
        /// <summary>Slower than this nobody hears it, and at this it is as loud as it gets.</summary>
        private const float Softest = 0.08f, Loudest = 4.5f;

        private struct Coming
        {
            public ulong A, B;
            public Vector3 Where;
            public float Speed, Until, Apart;
        }

        private static readonly List<Coming> coming = new List<Coming>();

        public static void Clear() => coming.Clear();

        public static void Report(GameEvent happening)
        {
            if (happening.What == Happening.Bump)
            {
                float hard = Mathf.InverseLerp(0.1f, 5f, happening.Amount);
                Sounds.Play("bump", happening.Where, 0.25f + 0.75f * hard, 4f, Mathf.Lerp(1.1f, 0.85f, hard));
                return;
            }
            if (happening.Amount < Softest) return;
            coming.Add(new Coming { A = happening.A, B = happening.B, Where = happening.Where, Speed = happening.Amount, Until = Time.unscaledTime + WaitAtMost, Apart = float.MaxValue });
        }

        public static void Tick()
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                var knock = coming[i];
                StoneView a = StoneView.Of(knock.A), b = StoneView.Of(knock.B);
                float apart = a && b ? Vector3.Distance(a.Position, b.Position) : 0f;
                // Also once they get further apart again: at speed they may never be drawn touching.
                bool now = Time.unscaledTime >= knock.Until || apart < Touching || apart > knock.Apart + 0.01f;
                if (!now)
                {
                    knock.Apart = apart;
                    coming[i] = knock;
                    continue;
                }
                coming.RemoveAt(i);
                float hard = Mathf.InverseLerp(Softest, Loudest, knock.Speed);
                Sounds.Play("clack", knock.Where, 0.12f + 0.88f * Mathf.Pow(hard, 0.6f), 6f, Mathf.Lerp(1.12f, 0.94f, hard), 40);
            }
        }
    }
}
