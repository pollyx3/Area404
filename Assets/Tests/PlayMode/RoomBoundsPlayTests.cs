using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>The player must never leave the room by jumping, at any gravity.</summary>
    public class RoomBoundsPlayTests
    {
        static readonly object[] Cases =
        {
            new object[] { "Room_03", new Vector3(0f, 0.8f, -6.2f), Vector3.back, 5f },      // over the low front wall, light
            new object[] { "Room_03", new Vector3(0f, 0.8f, 6.2f), Vector3.forward, 5f },     // over the back wall, light
            new object[] { "Room_03", new Vector3(11.9f, 0.8f, -4f), Vector3.right, 5f },     // over the side wall, light
            new object[] { "Room_01", P(-2f, 0.8f, -4.4f), Vector3.back, 50f },               // front wall, normal
            new object[] { "Room_01", new Vector3(6f, 0.8f, 6.2f), Vector3.forward, 5f },     // over the back wall, light
            new object[] { "Room_02", new Vector3(0f, 0.8f, -6.2f), Vector3.back, 50f },
            new object[] { "Room_02", new Vector3(11.9f, 0.8f, 1f), Vector3.right, 5f },      // over the side wall, light
        };

        [UnityTest]
        public IEnumerator CannotJumpOutOfRoom([ValueSource(nameof(Cases))] object[] c)
        {
            string scene = (string)c[0];
            Vector3 start = (Vector3)c[1];
            Vector3 dir = (Vector3)c[2];
            float gravity = (float)c[3];

            yield return RoomTestUtil.LoadRoom(scene);
            // No guards: a catch would send the player back and hide an escape.
            foreach (var g in Object.FindObjectsByType<Guard>(FindObjectsSortMode.None)) g.gameObject.SetActive(false);
            var player = RoomTestUtil.Player;
            player.Meter.SetValue(gravity);
            player.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);

            // Keep pushing toward the wall and jumping for 3 seconds.
            float bestOutward = float.MinValue;
            for (float t = 0f; t < 3f; t += Time.fixedDeltaTime)
            {
                player.AddPush(dir * 6f);
                if (player.IsGrounded) player.RequestJump();
                bestOutward = Mathf.Max(bestOutward, Vector3.Dot(player.transform.position, dir));
                yield return new WaitForFixedUpdate();
            }

            float limit = Vector3.Dot(start, dir) + 1.0f; // start is ~0.6 inside the boundary
            Debug.Log($"{scene} {dir} g={gravity}: furthest={bestOutward:0.00} limit={limit:0.00}");
            Assert.Less(bestOutward, limit, "player got past the room boundary");
            Assert.Greater(player.transform.position.y, -1.5f, "player did not fall out of the world");
        }
    }
}
