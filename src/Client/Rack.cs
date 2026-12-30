using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Curling
{
    /// <summary>
    /// The stones that have not been thrown, in the corners behind the hacks, blue to the left and red to the right.
    /// They only stand there, so each corner is one mesh: a fine one for when you are close, a coarse one otherwise.
    /// </summary>
    internal static class Rack
    {
        private const float Close = 11f, FarAgain = 13f;
        private const float ShadowReach = 2.6f;

        private sealed class Corner
        {
            public int Sheet, End, Side;
            public int Shown = -1;
            public GameObject Coarse, Fine;
            public Vector3 Middle => new Vector3(Plan.Centre(Sheet) - End * Side * 2.7f, 0f, End * (Plan.End - 0.6f));
        }

        private static readonly List<Corner> corners = new List<Corner>();
        private static readonly List<Mesh> meshes = new List<Mesh>();

        public static void Tick()
        {
            if (corners.Count == 0)
                for (int sheet = 0; sheet < Plan.Sheets; sheet++)
                    foreach (int end in new[] { -1, 1 })
                        foreach (int side in new[] { -1, 1 })
                            corners.Add(new Corner { Sheet = sheet, End = end, Side = side });
            var camera = Camera.main;
            foreach (var corner in corners)
            {
                int left = Left(corner);
                if (left != corner.Shown)
                {
                    corner.Shown = left;
                    Drop(ref corner.Coarse);
                    Drop(ref corner.Fine);
                    if (left > 0) corner.Coarse = Build(corner, "Stone far", false);
                }
                if (left == 0 || !camera) continue;
                float away = Vector3.Distance(camera.transform.position, corner.Middle);
                bool close = corner.Fine && corner.Fine.activeSelf ? away < FarAgain : away < Close;
                if (close && !corner.Fine) corner.Fine = Build(corner, "Stone", true);
                if (corner.Fine && corner.Fine.activeSelf != close) corner.Fine.SetActive(close);
                if (corner.Coarse && corner.Coarse.activeSelf == close) corner.Coarse.SetActive(!close);
            }
        }

        /// <summary>
        /// All of them in practice. In a match those of the sheet it is on are at the end that throws, and fewer with
        /// every one that is thrown.
        /// </summary>
        private static int Left(Corner corner)
        {
            var state = Wire.State;
            if (!state.Match || corner.Sheet != state.Sheet) return state.PerTeam;
            return corner.End != state.From ? 0 : Mathf.Max(0, state.PerTeam - (corner.Side < 0 ? state.BlueUsed : state.RedUsed));
        }

        private static GameObject Build(Corner corner, string piece, bool fine)
        {
            var from = HallView.Piece(piece);
            var under = HallView.Piece("Under");
            if (!from || !under) return null;
            var team = corner.Side < 0 ? PlayerTeam.Blue : PlayerTeam.Red;
            var made = new GameObject($"Waiting {Plan.Letter(corner.Sheet)} {corner.End} {team} {(fine ? "fine" : "coarse")}");
            made.transform.SetParent(HallView.Root, false);
            var places = Enumerable.Range(0, corner.Shown).Select(i =>
            {
                var (x, z) = Plan.Waiting(corner.Sheet, corner.End, corner.Side, i);
                // As somebody put them down: none quite like the next.
                float turn = Mathf.Repeat(corner.Sheet * 71f + corner.End * 37f + corner.Side * 53f + i * 97.3f, 60f) - 30f;
                return Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, (corner.End > 0 ? 180f : 0f) + turn, 0f), Vector3.one);
            }).ToArray();
            foreach (var part in from.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = Join(part.GetComponent<MeshFilter>().sharedMesh, places);
                Add(made, mesh, Things.Paint(part.sharedMaterial, team), fine);
                if (fine && Bundle.Mirrored) Add(made, mesh, Things.Paint(Bundle.Mirrored, team), false);
            }
            var shadow = under.GetComponentInChildren<MeshRenderer>(true);
            Add(made, Join(shadow.GetComponent<MeshFilter>().sharedMesh,
                places.Select(p => p * Matrix4x4.TRS(new Vector3(0f, 0.002f, 0f), Quaternion.identity, Vector3.one * (Plan.StoneRadius * ShadowReach))).ToArray()), shadow.sharedMaterial, false);
            return made;
        }

        /// <summary>A corner of one of our models, the way tools/arena packs them.</summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Vertex
        {
            public Vector3 At;
            public sbyte NormalX, NormalY, NormalZ, NormalW, TangentX, TangentY, TangentZ, TangentW;
            public uint Color;
            public Vector2 Uv;
            public uint Light;
            public ulong Open;
        }

        /// <summary>The same mesh at many places. Unity's own way to do this garbles corners packed as tightly as ours.</summary>
        private static Mesh Join(Mesh one, Matrix4x4[] places)
        {
            var joined = new Mesh { name = "Waiting " + one.name, hideFlags = HideFlags.DontSave };
            meshes.Add(joined);
            if (one.GetVertexBufferStride(0) != Marshal.SizeOf<Vertex>())
            {
                joined.CombineMeshes(places.Select(p => new CombineInstance { mesh = one, transform = p }).ToArray());
                return joined;
            }
            using var data = Mesh.AcquireReadOnlyMeshData(one);
            var from = data[0].GetVertexData<Vertex>();
            var corners = new Vertex[from.Length * places.Length];
            var order = one.GetIndices(0);
            var indices = new int[order.Length * places.Length];
            for (int p = 0; p < places.Length; p++)
            {
                int first = p * from.Length;
                for (int i = 0; i < from.Length; i++)
                {
                    var corner = from[i];
                    corner.At = places[p].MultiplyPoint3x4(corner.At);
                    Turn(places[p], ref corner.NormalX, ref corner.NormalY, ref corner.NormalZ);
                    Turn(places[p], ref corner.TangentX, ref corner.TangentY, ref corner.TangentZ);
                    corners[first + i] = corner;
                }
                for (int i = 0; i < order.Length; i++) indices[p * order.Length + i] = first + order[i];
            }
            joined.SetVertexBufferParams(corners.Length, one.GetVertexAttributes());
            joined.SetVertexBufferData(corners, 0, 0, corners.Length);
            joined.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            joined.SetIndexBufferData(indices, 0, 0, indices.Length);
            joined.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length));
            joined.RecalculateBounds();
            joined.UploadMeshData(true);
            return joined;
        }

        private static void Turn(Matrix4x4 by, ref sbyte x, ref sbyte y, ref sbyte z)
        {
            var to = by.MultiplyVector(new Vector3(x, y, z));
            x = (sbyte)Mathf.RoundToInt(Mathf.Clamp(to.x, -127f, 127f));
            y = (sbyte)Mathf.RoundToInt(Mathf.Clamp(to.y, -127f, 127f));
            z = (sbyte)Mathf.RoundToInt(Mathf.Clamp(to.z, -127f, 127f));
        }

        private static void Add(GameObject to, Mesh mesh, Material material, bool shadows)
        {
            var part = new GameObject(mesh.name);
            part.transform.SetParent(to.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static void Drop(ref GameObject made)
        {
            if (!made) return;
            foreach (var filter in made.GetComponentsInChildren<MeshFilter>(true))
                if (meshes.Remove(filter.sharedMesh)) Object.Destroy(filter.sharedMesh);
            Object.Destroy(made);
            made = null;
        }

        public static void Clear()
        {
            foreach (var corner in corners)
            {
                Drop(ref corner.Coarse);
                Drop(ref corner.Fine);
            }
            corners.Clear();
        }
    }
}
