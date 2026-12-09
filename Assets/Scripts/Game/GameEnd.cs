using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// The end of the game for now: walk through the (open) door and an end screen shows up.
    /// Controls and guards stop; press R (or Start) to play again from Room_01, intro included.
    /// Put it on a trigger collider where the next room's exit would be.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GameEnd : MonoBehaviour
    {
        [Tooltip("Optional: the end only triggers once this door is open.")]
        [SerializeField] Door requiredDoor;

        [Header("End screen")]
        [SerializeField] string title = "TO BE CONTINUED";
        [SerializeField, TextArea] string subtitle = "You made it out of the guard room.\nThanks for playing Area 404!";
        [SerializeField] string restartPrompt = "Press R to play again";
        [SerializeField] Color backgroundColor = new Color(0.03f, 0.04f, 0.06f, 0.85f);
        [SerializeField] Color textColor = new Color(0.45f, 1f, 0.6f);
        [SerializeField, Min(10)] int titleSize = 90;
        [SerializeField, Min(10)] int subtitleSize = 34;

        [Header("Play again")]
        [Tooltip("The room a new game starts in.")]
        [SerializeField] string firstRoom = "Room_01";

        InputAction restartAction;

        /// <summary>True once the player has reached the end and the end screen is showing.</summary>
        public bool Reached { get; private set; }
        /// <summary>The text on the end screen (for tests).</summary>
        public string ScreenText { get; private set; }

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            restartAction = new InputAction("PlayAgain", InputActionType.Button);
            restartAction.AddBinding("<Keyboard>/r");
            restartAction.AddBinding("<Gamepad>/start");
        }

        void OnEnable() => restartAction.Enable();
        void OnDisable() => restartAction.Disable();
        void OnDestroy() => restartAction.Dispose();

        void OnTriggerEnter(Collider other) => TryReach(other);
        void OnTriggerStay(Collider other) => TryReach(other); // e.g. standing here while the door opens

        void TryReach(Collider other)
        {
            if (Reached) return;
            if (PlayerController.FromCollider(other) == null) return;
            if (requiredDoor != null && !requiredDoor.IsOpen) return;
            if (LossHandler.Instance != null && LossHandler.Instance.IsRunning) return;
            Show();
        }

        void Update()
        {
            if (Reached && restartAction.WasPressedThisFrame()) PlayAgain();
        }

        /// <summary>Stop the game and show the end screen.</summary>
        public void Show()
        {
            if (Reached) return;
            Reached = true;
            GameplayLock.Locked = true; // controls off, guards stand still
            ScreenText = $"{title}\n{subtitle}\n{restartPrompt}";
            BuildScreen();
            Debug.Log("[Area404] End of the game reached");
        }

        /// <summary>New game: empty belly, normal size, no checkpoint, intro again, back to the first room.</summary>
        public void PlayAgain()
        {
            GameplayLock.Locked = false;
            var gm = GameManager.Instance;
            if (gm == null) return;
            var player = gm.Player;
            if (player != null)
            {
                var swallower = player.GetComponent<Swallower>();
                if (swallower != null) swallower.ClearBelly();
                player.Meter.ResetToNormal();
                var balloon = player.GetComponent<BalloonSize>();
                if (balloon != null) balloon.SnapToTarget();
            }
            gm.ClearCheckpoint();
            IntroCutscene.ResetPlayed();
            gm.GoToRoom(firstRoom, null);
        }

        GameObject BuildScreen()
        {
            var root = new GameObject("EndScreen", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(root.transform, false);
            bg.GetComponent<Image>().color = backgroundColor;
            Stretch(bg.GetComponent<RectTransform>());

            var label = new GameObject("Text", typeof(Text));
            label.transform.SetParent(root.transform, false);
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = textColor;
            text.fontSize = titleSize;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            text.text = $"<b>{title}</b>\n<size={subtitleSize}>{subtitle}\n\n{restartPrompt}</size>";
            Stretch(label.GetComponent<RectTransform>());
            return root;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
