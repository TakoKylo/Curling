using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Curling
{
    /// <summary>
    /// The hall's floor and walls, as colliders in place of the rink's. The server needs them to move players,
    /// and clients to know what is in the way of a stick, so both build the same ones from <see cref="Plan"/>.
    /// On a player's own server the two share one.
    ///
    /// The hall is no part of the level, but the places where players start, the seats of the spectators and the
    /// Christmas lights are. Competitive Adjustments can make the arena larger or smaller, and all of them with it.
    /// The hall doesn't grow, so for as long as it stands the level keeps its own size. After that it gets back the one
    /// that was last asked for: that mod only sees to it again when somebody spawns.
    /// </summary>
    internal static class Hall
    {
        private const float LookEvery = 0.5f;

        private static readonly HashSet<object> users = new HashSet<object>();
        private static readonly List<Collider> hidden = new List<Collider>();
        private static readonly Dictionary<Cloth, Vector3> still = new Dictionary<Cloth, Vector3>();     // and how large it was
        private static GameObject root;
        private static Level level;
        private static float nextLook;

        /// <summary>How others want the level, if not as it is.</summary>
        private static (Vector3 Scale, Vector3 Position)? theirs;

        /// <summary>
        /// A level that others have resized is held a millimetre too high. When they are done with that they put it
        /// where it belongs, and this way that is a change as well.
        /// </summary>
        private static readonly Vector3 Mark = new Vector3(0f, 0.001f, 0f);

        public static bool Use(object user, Level now)
        {
            if (!now) return false;
            users.Add(user);
            if (root) return true;
            hidden.Clear();     // of a level that is gone
            still.Clear();
            theirs = null;
            level = now;
            Build();
            if (!root) return false;
            nextLook = 0f;
            Keep();
            Runner.LateTicked -= Keep;
            Runner.LateTicked += Keep;
            return true;
        }

        public static void Leave(object user)
        {
            if (!users.Remove(user) || users.Count > 0) return;
            Runner.LateTicked -= Keep;
            foreach (var collider in hidden) if (collider) collider.enabled = true;
            hidden.Clear();
            if (level && theirs is { } wanted)
            {
                level.transform.localPosition = wanted.Position;
                level.transform.localScale = wanted.Scale;
                Physics.SyncTransforms();
            }
            theirs = null;
            foreach (var (net, size) in still)
            {
                if (!net) continue;
                // A net only takes on another size with its mesh.
                if (net.transform.lossyScale != size && net.TryGetComponent<SkinnedMeshRenderer>(out var skin))
                {
                    var mesh = skin.sharedMesh;
                    skin.sharedMesh = null;
                    skin.sharedMesh = mesh;
                }
                net.enabled = true;
                net.ClearTransformMotion();
            }
            still.Clear();
            if (root)
            {
                // Destroy waits for the end of the frame, and the rink's own are back already.
                root.SetActive(false);
                Object.Destroy(root);
            }
            root = null;
            level = null;
        }

        // ---- keeping the level as it is ----

        /// <summary>At the end of every frame, after anybody else had their say, and before anybody is placed.</summary>
        public static void Keep()
        {
            if (!level) return;
            var its = level.transform;
            var held = theirs == null ? Vector3.zero : Mark;
            bool moved = its.localScale != Vector3.one || its.localPosition != held;
            if (moved || Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + LookEvery;
                ClearAway();
            }
            if (!moved) return;
            theirs = its.localScale == Vector3.one && its.localPosition == Vector3.zero ? null : ((Vector3, Vector3)?)(its.localScale, its.localPosition);
            its.localPosition = theirs == null ? Vector3.zero : Mark;
            its.localScale = Vector3.one;
            Physics.SyncTransforms();
        }

        /// <summary>What is solid about the rink, some of which others may add later, and the nets of the goals: nobody sees them move, and a level that moves would tear them.</summary>
        private static void ClearAway()
        {
            foreach (var collider in level.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled || collider.GetComponentInParent<Unity.Netcode.NetworkObject>() is { } owner && owner.gameObject != level.gameObject) continue;
                collider.enabled = false;
                if (!hidden.Contains(collider)) hidden.Add(collider);
            }
            foreach (var net in level.GetComponentsInChildren<Cloth>(true))
            {
                if (!net.enabled) continue;
                net.enabled = false;
                still[net] = net.transform.lossyScale;
            }
        }

        private static void Build()
        {
            var ice = Find("Rink/Colliders/Bottom Collider");
            var boards = Find("Rink/Colliders/Barrier Collider");
            if (!ice || !boards)
            {
                Log.Error("the rink's floor or boards were not found");
                return;
            }

            root = new GameObject("Curling Hall");
            SceneManager.MoveGameObjectToScene(root, level.gameObject.scene);
            var kinds = new Dictionary<Plan.Kind, GameObject>();
            foreach (var solid in Plan.Solids())
            {
                var like = solid.Kind == Plan.Kind.Floor ? ice : boards;
                if (!kinds.TryGetValue(solid.Kind, out var host))
                {
                    host = new GameObject(solid.Kind.ToString()) { layer = like.gameObject.layer };
                    // The tag is what makes the boards push a player off when their stick leans on them.
                    if (solid.Kind == Plan.Kind.Wall) host.tag = boards.tag;
                    host.transform.SetParent(root.transform, false);
                    kinds[solid.Kind] = host;
                }
                Collider made;
                var centre = new Vector3(solid.X, solid.Y, solid.Z);
                if (solid.Round)
                {
                    var capsule = host.AddComponent<CapsuleCollider>();
                    capsule.radius = solid.SizeX / 2f;
                    // Its round ends go above and below, so that the part in between is straight.
                    capsule.height = solid.SizeY + solid.SizeX;
                    capsule.center = centre;
                    made = capsule;
                }
                else
                {
                    var box = host.AddComponent<BoxCollider>();
                    box.center = centre;
                    box.size = new Vector3(solid.SizeX, solid.SizeY, solid.SizeZ);
                    made = box;
                }
                made.sharedMaterial = like.sharedMaterial;
                made.contactOffset = like.contactOffset;
            }
            Physics.SyncTransforms();
        }

        private static Collider Find(string path)
        {
            var found = level.transform.Find(path);
            return found ? found.GetComponent<Collider>() : null;
        }
    }
}
