using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>Key badges next to things (E, F, Q), no hint texts after Room 1, and Room 4's shelf doors.</summary>
    public class KeyPromptsPlayTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var p = RoomTestUtil.Player;
            if (p != null) p.GetComponent<Swallower>().ClearBelly();
            yield return null;
        }

        static KeyPrompts.Entry? Badge(string key) =>
            SwallowHUD.Instance.Keys.Visible.Cast<KeyPrompts.Entry?>().FirstOrDefault(e => e.Value.key == key);

        [UnityTest]
        public IEnumerator BadgesShowEAtTheLighter_ThenFOnlyAtTheLock()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            var player = RoomTestUtil.Player;
            var swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
            var lighter = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.Power == PowerType.Flamethrower);
            player.Teleport(new Vector3(-1.8f * RoomTestUtil.S, 3.3f, 4.4f * RoomTestUtil.S), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            var e = Badge("E");
            Assert.IsTrue(e.HasValue, "an E badge next to the lighter");
            StringAssert.Contains("Swallow", e.Value.label);
            Vector2 flat = new Vector2(e.Value.world.x - lighter.transform.position.x, e.Value.world.z - lighter.transform.position.z);
            Assert.Less(flat.magnitude, 0.5f, "it hangs over the lighter");
            Assert.Greater(e.Value.world.y, lighter.transform.position.y, "above it");

            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.IsFalse(Badge("E").HasValue, "nothing left to swallow here");
            Assert.IsFalse(Badge("F").HasValue, "no F away from the lock");
            Assert.IsFalse(Badge("Q").HasValue, "no Q badge");

            // At the door: F on the lock, with how far it has melted.
            var lk = Object.FindAnyObjectByType<MeltableLock>();
            player.Teleport(new Vector3(8.2f * RoomTestUtil.S, 0.8f, 0f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            var f = Badge("F");
            Assert.IsTrue(f.HasValue, "F at the lock");
            StringAssert.Contains("Melt the lock", f.Value.label);
            StringAssert.Contains("%", f.Value.label);
            Assert.Less(Vector3.Distance(f.Value.world, lk.transform.position), 0.8f, "on the lock");
            Assert.IsFalse(Badge("Q").HasValue, "no Q badge");
        }
        [UnityTest]
        public IEnumerator NoHintTextsAfterRoom1([Values("Room_02", "Room_03", "Room_04")] string room)
        {
            yield return RoomTestUtil.LoadRoom(room);
            Assert.AreEqual(0, Object.FindObjectsByType<HintZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, $"{room} has hint texts");
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(SwallowHUD.Instance.CurrentHint);
        }

        [UnityTest]
        public IEnumerator Room4_ShelfDoorsRollIntoTheWall_AndKeepTheirSize()
        {
            yield return RoomTestUtil.LoadRoom("Room_04");
            foreach (var door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None).Where(d => d.IntoWall))
            {
                var look = door.transform.Find("ShelfLook");
                Assert.IsNotNull(look, $"{door.name} looks like an archive shelf");
                Assert.IsNull(door.GetComponent<MeshRenderer>(), "the old plain door box is gone");
                Vector3 start = look.position, size = look.lossyScale;
                var r = look.GetComponentInChildren<Renderer>();
                door.Open();
                for (float t = 0f; t < 2f && door.Openness < 0.4f; t += Time.deltaTime) yield return null;
                // The door moves in its coroutine (before LateUpdate); the look catches up in LateUpdate,
                // before the frame is drawn. Measure what's drawn, not the moment in between.
                yield return new WaitForEndOfFrame();
                Assert.AreEqual(size.x, look.lossyScale.x, 0.01f, "the shelf isn't squashed as it goes in");
                Assert.Greater(Vector3.Distance(look.position, start), 0.5f, "it rolls sideways");
                Assert.AreNotEqual(Vector4.zero, ClipPlane(r), "the part in the wall is cut away");
                yield return new WaitForSeconds(1.2f);
                Assert.IsFalse(r.enabled, "all the way in: hidden");
                door.Close();
                yield return new WaitForSeconds(1.5f);
                Assert.IsTrue(r.enabled);
                Assert.Less(Vector3.Distance(look.position, start), 0.01f, "back where it started");
                Assert.AreEqual(Vector4.zero, ClipPlane(r), "shut: nothing cut");
            }
        }

        static Vector4 ClipPlane(Renderer r)
        {
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            return b.GetVector("_ClipPlane");
        }
    }
}
