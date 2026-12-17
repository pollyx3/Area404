// Plays only the walks between rooms (no puzzles), to watch the camera glides and the shutters in the Game view.
// Enter Play Mode in any room, then:
//   unity command script eval --file AgentScripts/DemoRoomPassing.cs --timeout 180 --project-path <project>
// Guards stand still like statues (they can't catch, the alien passes through them); each room's way out is opened
// for you; the alien walks itself. Screenshots of each step go to Temp/DemoRoomPassing.
using System;
using System.Linq;
using System.Threading.Tasks;
using Area404;
using UnityEngine;
using UnityEngine.SceneManagement;

if (!Application.isPlaying) return "Enter Play Mode first.";
var shots = System.IO.Path.Combine(Application.dataPath, "..", "Temp", "DemoRoomPassing");
System.IO.Directory.CreateDirectory(shots);

// Start fresh in Room 1, without the intro.
IntroCutscene.Skip = true;
GameManager.Instance.ClearCheckpoint();
bool reloaded = false;
UnityEngine.Events.UnityAction<Scene, LoadSceneMode> onLoad = (sc, mode) => { if (mode == LoadSceneMode.Single) reloaded = true; };
SceneManager.sceneLoaded += onLoad;
GameManager.Instance.GoToRoom("Room_01", null);
await Wait.Until(() => reloaded);
SceneManager.sceneLoaded -= onLoad;
await Wait.Until(() => SceneManager.GetActiveScene().name == "Room_01" && FacilityDirector.Instance.IsActive
                       && FacilityDirector.Instance.IsReady(1) && FacilityDirector.Instance.ShellLoaded);
var d = FacilityDirector.Instance;
var player = GameManager.Instance.Player;
var log = new System.Text.StringBuilder();

void StillGuards()
{
    foreach (var g in UnityEngine.Object.FindObjectsByType<Guard>(FindObjectsSortMode.None))
    {
        g.enabled = false;
        foreach (var c in g.GetComponents<Collider>()) c.enabled = false;
    }
}
async Task<bool> Until(string what, Func<bool> cond, float seconds = 6f)
{
    float end = Time.time + seconds;
    while (!cond() && Time.time < end) { StillGuards(); await Task.Yield(); }
    if (!cond()) log.AppendLine($"{Time.time:F1}s waited too long for: {what} (player {player.transform.position:F2}, room {d.CurrentIndex})");
    return cond();
}
Vector3 At(int room, float x, float y, float z) => d.WorldPosition(room) + new Vector3(x, y, z);
async Task Pause(float seconds) { float end = Time.time + seconds; while (Time.time < end) { StillGuards(); await Task.Yield(); } }
// Steer like a held key: the alien's move input, set after its Update reads the keyboard, so its next physics steps walk.
var moveInput = typeof(PlayerController).GetField("moveInput", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
async Task Walk(Vector3 dir, float maxSeconds, Func<bool> until = null)
{
    float end = Time.time + maxSeconds;
    while (Time.time < end && (until == null || !until()))
    {
        StillGuards();
        moveInput.SetValue(player, new Vector2(dir.x, dir.z).normalized); // as if holding the arrow key (the camera faces north)
        await Task.Yield();
    }
}
void Shot(string name) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shots, name + ".png")); log.AppendLine($"{Time.time:F1}s {name}: room {d.CurrentIndex} cam {Camera.main.transform.position:F1}"); }
T In<T>(int room, string name = null) where T : Component =>
    d.SceneOf(room).GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).First(c => name == null || c.name == name);

// ---- Room 1 -> Room 2: through the metal door in the shared wall.
StillGuards();
In<MeltableLock>(0).AddHeat(1000f);
player.Teleport(At(0, 7f, 0.8f, 0f), Quaternion.Euler(0f, 90f, 0f));
await Pause(1.5f);
Shot("1_room1_door_open");
await Walk(Vector3.right, 6f, () => d.CurrentIndex == 1);
Shot("2_into_room2_camera_gliding");
await Walk(Vector3.right, 0.8f);
await Pause(2.5f);
Shot("3_room2_shutter_shut");

// ---- Room 2 -> duct -> Room 3: squeeze into the vent, along the duct, out through Room 3's vent.
In<BreakableFan>(1).Break(null, silent: true);
player.Teleport(At(1, 5.5f, 0.8f, 5.5f), Quaternion.identity);
await Pause(1.2f);
player.Teleport(At(1, 7f, 3.35f, 6.75f), Quaternion.identity); // a light jump into the vent
if (!await Until("the vent to take the alien", () => player.IsSqueezing, 2f))
    player.SqueezeThrough(At(1, 7f, 2.45f, 9.06f), 0.5f); // (the vent didn't take it: do what it does)
await Until("the squeeze to end and the alien to land in the duct", () => !player.IsSqueezing && player.IsGrounded);
await Pause(0.8f);
Shot("4_in_the_duct");
await Walk(Vector3.right, 8f, () => d.CurrentIndex == 2);
await Pause(0.4f);
Shot("5_dropped_into_room3_camera_gliding");
await Pause(2.5f);
Shot("6_room3");

// ---- Room 3 -> corridor -> Room 4: out the back door, north, then east.
// Room 3's back door (in the back wall at x 9).
d.SceneOf(2).GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Door>(true))
    .OrderBy(x => (x.transform.position - At(2, 9f, 1.5f, 7.28f)).sqrMagnitude).First().Open();
player.Teleport(At(2, 9f, 0.8f, 4.5f), Quaternion.identity);
await Pause(1.2f);
await Walk(Vector3.forward, 4f, () => player.transform.position.z > d.WorldPosition(2).z + 10f);
await Pause(1.5f);
Shot("7_in_the_corridor");
await Walk(Vector3.right, 6f, () => d.CurrentIndex == 3);
Shot("8_into_room4_camera_gliding");
await Walk(Vector3.right, 0.6f);
await Pause(2.5f);
Shot("9_room4_shutter_shut");

// ---- Room 4 -> Room 5: through the opening in the shared wall.
player.Teleport(At(3, 9.5f, 0.8f, 5f), Quaternion.Euler(0f, 90f, 0f));
await Pause(1.2f);
await Walk(Vector3.right, 5f, () => d.CurrentIndex == 4);
Shot("10_into_room5_camera_gliding");
foreach (var c in d.SceneOf(4).GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SecurityCamera>(true))) c.ShutDown(); // as if the key were in
await Walk(Vector3.right, 0.8f);
await Pause(2.5f);
Shot("11_room5_shutter_shut");

// ---- Room 5 -> corridor -> Room 6: out of the exit in the back wall (x 10), north, then east.
player.Teleport(At(4, 10f, 0.8f, 4.5f), Quaternion.identity);
await Pause(1.2f);
await Walk(Vector3.forward, 4f, () => player.transform.position.z > d.WorldPosition(4).z + 10f);
await Pause(1.5f);
Shot("12_in_the_second_corridor");
await Walk(Vector3.right, 6f, () => d.CurrentIndex == 5);
Shot("13_into_room6_camera_gliding");
await Walk(Vector3.right, 0.8f);
await Pause(3f);
Shot("14_room6_shutter_shut_cat_leaps");
await Pause(0.5f);

// The guards stay statues (waking them would catch the alien at once): stop Play Mode to end the demo.
log.AppendLine("screenshots: " + System.IO.Path.GetFullPath(shots));
return log.ToString();
