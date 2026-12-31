using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace Curling
{
    /// <summary>
    /// Where hockey has its positions, for the screen you pick one on. They are read as the arena is loaded: right after
    /// that the netcode puts each where the server has it now. Who joins during curling gets curling's places that way,
    /// and nobody tells them when the server moves its own back.
    /// </summary>
    internal static class HockeyPlaces
    {
        // In the arena's own measure: Competitive Adjustments makes all of it larger or smaller.
        private static readonly Dictionary<PlayerPosition, (Vector3 Position, Quaternion Rotation)> places = new Dictionary<PlayerPosition, (Vector3, Quaternion)>();

        public static void Start() => UnitySceneManager.sceneLoaded += Read;

        public static void Stop()
        {
            UnitySceneManager.sceneLoaded -= Read;
            places.Clear();
        }

        private static void Read(Scene scene, LoadSceneMode mode)
        {
            foreach (var gone in places.Keys.Where(position => !position).ToList()) places.Remove(gone);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var position in root.GetComponentsInChildren<PlayerPosition>(true))
                    places[position] = (position.transform.localPosition, position.transform.localRotation);
        }

        public static void BringBack()
        {
            // Whoever hosts has the server's own, and the mode sees to those.
            if (NetworkManager.Singleton && NetworkManager.Singleton.IsServer) return;
            foreach (var place in places)
                if (place.Key) place.Key.transform.SetLocalPositionAndRotation(place.Value.Position, place.Value.Rotation);
        }
    }
}
