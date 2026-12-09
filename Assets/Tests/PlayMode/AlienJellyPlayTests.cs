using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>The alien walks (steps and hops) instead of sliding; it's only visual.</summary>
    public class AlienJellyPlayTests
    {
        [UnitySetUp]
        public IEnumerator Load() { yield return RoomTestUtil.LoadRoom("Room_02"); }

        [UnityTest]
        public IEnumerator WalkingWithW_StepsAndHops_ColliderUnchanged()
        {
            var player = Player;
            var jelly = player.GetComponent<AlienJelly>();
            Assert.IsNotNull(jelly, "the player has the jelly animation");
            var model = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "AlienModel");
            var foot = model.Cast<Transform>().First(t => t.name.StartsWith("Foot_"));
            var col = player.GetComponent<CapsuleCollider>();
            float height = col.height, radius = col.radius;
            Vector3 footRest = foot.localPosition;

            var oldSettings = InputSystem.settings;
            var settings = Object.Instantiate(oldSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                player.Teleport(new Vector3(-6f, 0.8f, -2f), Quaternion.Euler(0f, 90f, 0f));
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(0f, jelly.WalkAmount, 0.01f, "standing still");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                float minHop = 1f, maxHop = 0f, maxFootMove = 0f;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    yield return null;
                    if (t < 0.4f) continue;
                    minHop = Mathf.Min(minHop, jelly.Hop);
                    maxHop = Mathf.Max(maxHop, jelly.Hop);
                    maxFootMove = Mathf.Max(maxFootMove, (foot.localPosition - footRest).magnitude);
                }
                Assert.Greater(jelly.WalkAmount, 0.9f, "walking");
                Assert.Greater(maxHop - minHop, 0.04f, "it hops on its steps");
                Assert.Greater(maxFootMove, 0.05f, "the feet step");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.8f);
                Assert.Less(jelly.WalkAmount, 0.05f, "back to standing");
                Assert.Less((foot.localPosition - footRest).magnitude, 0.01f, "feet back in place");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (oldSettings != null) InputSystem.settings = oldSettings;
            }
            Assert.AreEqual(height, col.height, 1e-4f, "the collider is untouched");
            Assert.AreEqual(radius, col.radius, 1e-4f);
        }
    }
}
