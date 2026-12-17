using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Area404.Tests
{
    /// <summary>
    /// The title screen: the drawing, the title, Start / Settings / Quit; Settings picks the controls
    /// (WASD + Up / Down arrows, or the arrow keys + A / Z), and the game then plays with those keys.
    /// </summary>
    public class MainMenuPlayTests
    {
        const string PrefsKey = "Area404.Controls";
        bool hadSaved;
        int saved;

        [SetUp]
        public void RememberTheSavedChoice()
        {
            // Settings saves the player's choice: keep whatever was saved before the tests.
            hadSaved = PlayerPrefs.HasKey(PrefsKey);
            saved = PlayerPrefs.GetInt(PrefsKey, 0);
        }

        [TearDown]
        public void PutTheSavedChoiceBack()
        {
            if (hadSaved) PlayerPrefs.SetInt(PrefsKey, saved); else PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            ControlScheme.UseForNow(Controls.Classic);
            Time.timeScale = 1f;
        }

        static IEnumerator LoadMenu()
        {
            SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
            yield return RoomTestUtil.WaitForScene("MainMenu");
            yield return null;
        }

        static IEnumerator WaitUntil(System.Func<bool> done, float timeout, string what)
        {
            for (float t = 0f; t < timeout && !done(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(done(), what);
        }

        static void Click(MenuButton b) => b.GetComponent<Button>().onClick.Invoke();

        [UnityTest]
        public IEnumerator TitleScreen_TheDrawingAsIs_TheTitleAndThreeButtons_NoPlayerYet()
        {
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu, "the title screen");
            Assert.IsTrue(GameManager.Instance == null || !GameManager.Instance.gameObject.activeSelf,
                "no player, camera or HUD on the title screen");

            var art = Object.FindObjectsByType<Image>(FindObjectsSortMode.None).FirstOrDefault(i => i.name == "Art");
            Assert.IsNotNull(art, "the drawing");
            Assert.AreEqual("TitleScreen", art.sprite.name);
            Assert.AreEqual(Color.white, art.color, "the drawing is not tinted");

            yield return WaitUntil(() => menu.IsReady, 4f, "the intro animation ends");
            var title = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).First(t => t.name == "Title");
            Assert.AreEqual("Area 404", title.text);
            foreach (var b in new[] { menu.StartButton, menu.SettingsButton, menu.QuitButton })
            {
                Assert.IsTrue(b.gameObject.activeInHierarchy, b.name);
                Assert.AreEqual(1f, b.GetComponent<CanvasGroup>().alpha, 0.01f, b.name + " slid in");
            }
            Assert.IsTrue(menu.StartButton.IsHighlighted, "Start is picked first (Enter starts the game)");

            // The title floats.
            float low = float.MaxValue, high = float.MinValue;
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime)
            {
                float y = title.rectTransform.anchoredPosition.y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
                yield return null;
            }
            Assert.Greater(high - low, 5f, "the title floats up and down");
        }

        [UnityTest]
        public IEnumerator Settings_PickTheArrowKeys_ItsSaved_AndBackToTheMenu()
        {
            ControlScheme.Current = Controls.Classic;
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MainMenu>();
            yield return WaitUntil(() => menu.IsReady, 4f, "the intro animation ends");

            Click(menu.SettingsButton);
            yield return WaitUntil(() => menu.ArrowsOption.gameObject.activeInHierarchy
                && menu.ArrowsOption.GetComponentInParent<CanvasGroup>().alpha > 0.99f, 3f, "the settings panel pops up");
            Assert.IsFalse(menu.StartButton.GetComponent<CanvasGroup>().blocksRaycasts, "the menu buttons slid away");
            Assert.IsTrue(menu.ClassicOption.IsHighlighted, "the current controls are picked");

            Click(menu.ArrowsOption);
            Assert.AreEqual(Controls.Arrows, ControlScheme.Current);
            Assert.AreEqual((int)Controls.Arrows, PlayerPrefs.GetInt(PrefsKey), "saved for next time");
            var arrowsCard = menu.ArrowsOption.GetComponent<Image>();
            var classicCard = menu.ClassicOption.GetComponent<Image>();
            Assert.Greater(arrowsCard.color.a, classicCard.color.a, "the chosen card is lit up");

            Click(menu.BackButton);
            yield return WaitUntil(() => menu.IsReady, 3f, "back to the menu");
            Assert.IsFalse(menu.ArrowsOption.gameObject.activeInHierarchy, "the panel is gone");
            Assert.IsTrue(menu.SettingsButton.IsHighlighted, "back on Settings");
        }

        [UnityTest]
        public IEnumerator Start_FadesOutIntoRoom1_WithThePlayer()
        {
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MainMenu>();
            yield return WaitUntil(() => menu.IsReady, 4f, "the intro animation ends");
            Click(menu.StartButton);
            Assert.IsTrue(menu.IsLeaving);
            yield return RoomTestUtil.WaitForScene("Room_01", 5f);
            yield return null;
            yield return null;
            Assert.IsNotNull(GameManager.Instance, "the game is on");
            Assert.IsTrue(GameManager.Instance.gameObject.activeSelf, "the player, camera and HUD are back");
            Assert.IsNotNull(GameManager.Instance.Player);
            Assert.IsNull(Object.FindAnyObjectByType<MainMenu>());
        }

        [UnityTest]
        public IEnumerator ArrowControls_ArrowsMove_AGrows_ZShrinks_UpArrowDoesNothing()
        {
            yield return RoomTestUtil.LoadRoom("Room_02");
            var player = RoomTestUtil.Player;
            var meter = player.Meter;
            ControlScheme.UseForNow(Controls.Arrows);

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

                Vector3 from = player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
                yield return new WaitForSeconds(0.5f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.3f);
                Assert.Greater(Vector3.Distance(from, player.transform.position), 0.5f, "the right arrow walks");

                from = player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(0.5f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.3f);
                Assert.Less(Vector3.Distance(from, player.transform.position), 0.1f, "D no longer walks");

                meter.ResetToNormal();
                float normal = meter.Value;
                yield return Press(keyboard, Key.UpArrow);
                Assert.AreEqual(normal, meter.Value, 0.01f, "the up arrow walks now, it doesn't grow");
                yield return Press(keyboard, Key.A);
                Assert.Greater(meter.Value, normal, "A grows");
                yield return Press(keyboard, Key.Z);
                yield return Press(keyboard, Key.Z);
                Assert.Less(meter.Value, normal, "Z shrinks");

                // Hints and the controls line name the new keys.
                Assert.AreEqual("A = grow. Z = shrink, WASD", ControlScheme.Apply("Up arrow = grow. Down arrow = shrink, WASD").Replace("Arrow keys", "WASD"));
                var line = Object.FindObjectsByType<ControlsLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().GetComponent<Text>();
                StringAssert.Contains("Arrow keys: move", line.text);
                StringAssert.Contains("A / Z: grow / shrink", line.text);

                // And back.
                ControlScheme.UseForNow(Controls.Classic);
                StringAssert.Contains("WASD: move", line.text);
                normal = meter.Value;
                yield return Press(keyboard, Key.UpArrow);
                Assert.Greater(meter.Value, normal, "classic: the up arrow grows again");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (oldSettings != null) InputSystem.settings = oldSettings;
                ControlScheme.UseForNow(Controls.Classic);
                meter.ResetToNormal();
            }
        }

        static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.15f);
        }
    }
}
