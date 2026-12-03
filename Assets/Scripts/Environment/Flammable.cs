using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Something that must NOT be burned (e.g. the wooden crate). When the flamethrower touches it,
    /// it bursts into flames, the fire spreads to the alien, and the alien is lost:
    /// back to the checkpoint, like being caught.
    /// </summary>
    public class Flammable : MonoBehaviour, IHeatable
    {
        [Tooltip("Fire effect played on this object and on the alien (a looping particle system prefab).")]
        [SerializeField] ParticleSystem firePrefab;
        [Tooltip("Size of the fire on this object (the alien's fire uses 1).")]
        [SerializeField, Min(0.1f)] float fireScale = 2f;
        [Tooltip("Seconds of flame needed to set it alight.")]
        [SerializeField, Min(0f)] float heatToIgnite = 0.15f;
        [Tooltip("Seconds between catching fire and losing, so the player sees what happened.")]
        [SerializeField, Min(0f)] float secondsUntilLoss = 1f;
        [SerializeField] string lossTitle = "BURNED!";
        [SerializeField] string lossSubtitle = "Wood burns - and so do you. Back to checkpoint";
        [Tooltip("Optional: tinted while burning.")]
        [SerializeField] Renderer body;
        [SerializeField] Color burningColor = new Color(0.25f, 0.12f, 0.05f);

        float heat;
        float lossAt = -1f;
        ParticleSystem playerFire;

        public bool IsBurning { get; private set; }

        public void AddHeat(float seconds)
        {
            if (IsBurning) return;
            heat += seconds;
            if (heat >= heatToIgnite) Ignite();
        }

        /// <summary>Set it (and the alien) on fire right now.</summary>
        public void Ignite()
        {
            if (IsBurning) return;
            IsBurning = true;
            Debug.Log($"[Area404] {name} caught fire");

            if (firePrefab != null)
            {
                Vector3 at = body != null ? body.bounds.center : transform.position;
                var f = Instantiate(firePrefab, at, Quaternion.identity, transform);
                f.transform.localScale = Vector3.one * fireScale;
                f.Play();
                var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
                if (player != null)
                {
                    // The alien lives in the persistent Core, so this fire is removed in OnDestroy.
                    playerFire = Instantiate(firePrefab, player.transform.position, Quaternion.identity, player.transform);
                    playerFire.Play();
                }
            }
            if (body != null)
            {
                var block = new MaterialPropertyBlock();
                body.GetPropertyBlock(block);
                block.SetColor("_BaseColor", burningColor);
                body.SetPropertyBlock(block);
            }
            // The flame stops: no more breathing fire into a burning crate.
            var power = GameManager.Instance != null ? GameManager.Instance.Player.GetComponent<FlamethrowerPower>() : null;
            if (power != null) power.SetOn(false);
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The crate is on fire - and so are you!");
            lossAt = Time.time + secondsUntilLoss;
        }

        void Update()
        {
            if (lossAt < 0f || Time.time < lossAt) return;
            lossAt = -1f;
            if (LossHandler.Instance != null) LossHandler.Instance.Lose(lossTitle, lossSubtitle);
        }

        void OnDestroy()
        {
            if (playerFire != null) Destroy(playerFire.gameObject);
        }
    }
}
