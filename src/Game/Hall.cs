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
    /// The hall doesn't grow, so for as long as it stands the level keeps its own size.
    /// </summary>
    internal static class Hall
    {
        private const float LookEvery = 0.5f;

        private static readonly HashSet<object> users = new HashSet<object>();
        private static readonly List<Collider> hidden = new List<Collider>();
        private static readonly List<Cloth> still = new List<Cloth>();
        private static GameObject root;
        private static Level level;
        private static float nextLook;

        public static bool Use(object user, Level now)
        {
            if (!now) return false;
            users.Add(user);
            if (root) return true;
            hidden.Clear();     // of a level that is gone
            still.Clear();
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
            foreach (var net in still)
            {
                if (!net) continue;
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
            // Whoever wants the arena in another size sees to it again once players have spawned.
            level = null;
        }

        // ---- keeping the level as it is ----

        /// <summary>At the end of every frame, after anybody else had their say, and before anybody is placed.</summary>
        public static void Keep()
        {
            if (!level) return;
            var its = level.transform;
            bool moved = its.localScale != Vector3.one || its.localPosition != Vector3.zero;
            if (moved || Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + LookEvery;
                ClearAway();
            }
            if (!moved) return;
            its.localPosition = Vector3.zero;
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
                if (!still.Contains(net)) still.Add(net);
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
