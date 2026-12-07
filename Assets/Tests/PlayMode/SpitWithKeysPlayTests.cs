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
    /// <summary>
    /// Swallow and spit the way a player does: real E / Q key presses at a normal 60 fps
    /// (the spit used to land in the middle of the room).
    /// </summary>
    public class SpitWithKeysPlayTests
    {
        Keyboard keyboard;
        int oldFrameRate, oldVSync;
        InputSettings oldSettings;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Test runs have no window focus; use test-only input settings that accept input anyway.
            oldSettings = InputSystem.settings;
            var settings = Object.Instantiate(oldSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;

            oldFrameRate = Application.targetFrameRate;
            oldVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return RoomTestUtil.LoadRoom("Room_04");
            foreach (var g in Object.FindObjectsByType<Guard>(FindObjectsSortMode.None))
            {
                g.SetPatrol(null);
                g.PlaceAt(P(-6f, 0f, 4.3f), Quaternion.Euler(0f, 0f, 0f)); // out of the way, facing the wall
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (oldSettings != null) InputSystem.settings = oldSettings;
            Application.targetFrameRate = oldFrameRate;
            QualitySettings.vSyncCount = oldVSync;
            var s = Player.GetComponent<Swallower>();
            if (s != null) s.ClearBelly();
            yield return null;
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator PressQ_ObjectLandsInFrontOfThePlayer()
        {
            var player = Player;
            var swallower = player.GetComponent<Swallower>();
            var crate = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.DisplayName == "Crate");

            // Face the crate from 1m and press E.
            Vector3 c = crate.transform.position;
            player.Teleport(new Vector3(c.x - 1f, 0.8f, c.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(crate, swallower.Held, "E swallowed the crate");

            // Carry it for a while, go to a far corner facing left, press Q.
            yield return new WaitForSeconds(1f);
            player.Teleport(P(5f, 0.8f, -3f), Quaternion.Euler(0f, 270f, 0f));
            yield return new WaitForSeconds(0.5f);
            yield return Press(Key.Q);
            yield return new WaitForSeconds(1.5f);

            Assert.IsNull(swallower.Held, "Q spat it out");
            Vector3 toCrate = crate.transform.position - player.transform.position;
            toCrate.y = 0f;
            Debug.Log($"[keys] crate landed {toCrate.magnitude:0.00}m from the player at {crate.transform.position}");
            Assert.Less(toCrate.magnitude, 2.3f, "lands next to the player");
            Assert.Greater(Vector3.Dot(toCrate.normalized, Vector3.left), 0.5f, "in the direction the player faces");
        }

        /// <summary>Hold D and Space for a moment and report how far the player moved sideways and up.</summary>
        IEnumerator HoldMoveAndJump(PlayerController player, float seconds, System.Action<float, float> moved)
        {
            Vector3 start = player.transform.position;
            float maxUp = 0f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Space));
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                maxUp = Mathf.Max(maxUp, player.transform.position.y - start.y);
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Vector3 d = player.transform.position - start;
            moved(new Vector2(d.x, d.z).magnitude, maxUp);
        }

        [UnityTest]
        public IEnumerator SwallowAndSpit_LockThePlayerForHalfASecond()
        {
            var player = Player;
            var swallower = player.GetComponent<Swallower>();
            var crate = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.DisplayName == "Crate");
            Vector3 c = crate.transform.position;
            player.Teleport(new Vector3(c.x - 1f, 0.8f, c.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);

            // E, then straight away try to walk and jump: nothing happens while swallowing.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            Assert.IsTrue(swallower.IsLocked, "swallowing locks the player");
            float side = 0f, up = 0f;
            yield return HoldMoveAndJump(player, 0.35f, (s, u) => { side = s; up = u; });
            Assert.Less(side, 0.05f, "can't walk while swallowing");
            Assert.Less(up, 0.05f, "can't jump while swallowing");
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(swallower.IsLocked, "free again after half a second");
            Assert.AreEqual(crate, swallower.Held);

            // Q: same lock while spitting.
            yield return Press(Key.Q);
            Assert.IsTrue(swallower.IsLocked, "spitting locks the player");
            yield return HoldMoveAndJump(player, 0.3f, (s, u) => { side = s; up = u; });
            Assert.Less(side, 0.05f, "can't walk while spitting");
            Assert.Less(up, 0.05f, "can't jump while spitting");
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(swallower.IsLocked);

            // After the lock, the same keys move and jump again.
            yield return HoldMoveAndJump(player, 0.4f, (s, u) => { side = s; up = u; });
            Assert.Greater(side, 0.5f, "walks again");
            Assert.Greater(up, 0.3f, "jumps again");
        }
    }
}
