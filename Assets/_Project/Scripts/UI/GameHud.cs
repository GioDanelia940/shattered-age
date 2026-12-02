using System.Collections.Generic;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The HUD (D25; a placeholder look, to be refined): her portrait, health bar, guard bar and heal charges top left,
    /// currency top right. Lost health leaves a pale trail on the bar that drains after a moment. The guard bar fills as
    /// her guard takes blows and turns red while it's broken. It reads the player and the session every frame and hides
    /// while a menu is open. The view is a UIDocument with <c>UI/GameHud/GameHud.uxml</c>; the bars' fill widths are the
    /// one style its code sets (D14).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        const string HiddenClass = "hud--hidden";

        [Tooltip("The view: a UIDocument showing GameHud.uxml.")]
        [SerializeField] UIDocument document;
        [SerializeField] Health playerHealth;
        [SerializeField] PlayerHealing playerHealing;
        [SerializeField] PlayerGuard playerGuard;
        [Tooltip("Raised with true when a menu opens and false when it closes (D14). The HUD hides meanwhile.")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Seconds the lost-health trail waits after a hit before it drains.")]
        [SerializeField, Min(0f)] float trailDelay = 0.4f;
        [Tooltip("Share of the bar the trail drains per second.")]
        [SerializeField, Min(0.01f)] float trailSpeed = 1.2f;

        VisualElement root, healthFill, healthTrail, guardBar, guardFill, pips;
        Label healthText, currencyText;
        readonly List<VisualElement> pipElements = new List<VisualElement>();
        float trailShare = 1f, trailWait;
        bool menuShowing;
        int shownHealth = -1, shownMaxHealth = -1, shownCurrency = int.MinValue;

        void OnEnable()
        {
            if (menuOpen != null) menuOpen.Raised += OnMenu;
        }

        void OnDisable()
        {
            if (menuOpen != null) menuOpen.Raised -= OnMenu;
        }

        void OnMenu(bool open)
        {
            menuShowing = open;
            root?.EnableInClassList(HiddenClass, open);
        }

        void Start() => BindView();

        void BindView()
        {
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("hud");
            healthFill = tree.Q<VisualElement>("healthFill");
            healthTrail = tree.Q<VisualElement>("healthTrail");
            healthText = tree.Q<Label>("healthText");
            guardBar = tree.Q<VisualElement>("guardBar");
            guardFill = tree.Q<VisualElement>("guardFill");
            pips = tree.Q<VisualElement>("healPips");
            currencyText = tree.Q<Label>("currency");
            if (root == null || healthFill == null)
            {
                Debug.LogError($"{name}: GameHud.uxml needs elements named hud and healthFill.", this);
                root = null;
                return;
            }
            root.EnableInClassList(HiddenClass, menuShowing);
        }

        void Update()
        {
            if (root == null)
            {
                BindView();
                if (root == null) return;
            }
            if (menuShowing) return;
            UpdateHealth();
            UpdateGuard();
            UpdatePips();
            UpdateCurrency();
        }

        void UpdateHealth()
        {
            if (playerHealth == null) return;
            int current = Mathf.Max(0, playerHealth.Current), max = Mathf.Max(1, playerHealth.Max);
            float share = (float)current / max;
            if (current != shownHealth || max != shownMaxHealth)
            {
                if (current < shownHealth) trailWait = trailDelay; // a hit: the trail holds, then drains
                shownHealth = current;
                shownMaxHealth = max;
                healthFill.style.width = Length.Percent(share * 100f);
                if (healthText != null) healthText.text = $"{current} / {max}";
            }
            if (share >= trailShare) trailShare = share; // healing: no trail
            else if ((trailWait -= Time.deltaTime) <= 0f) trailShare = Mathf.Max(share, trailShare - trailSpeed * Time.deltaTime);
            if (healthTrail != null) healthTrail.style.width = Length.Percent(trailShare * 100f);
        }

        void UpdateGuard()
        {
            if (guardBar == null) return;
            bool has = playerGuard != null;
            guardBar.EnableInClassList("hud__bar--absent", !has);
            if (!has || guardFill == null) return;
            bool broken = playerGuard.IsGuardBroken;
            float share = broken ? 1f : Mathf.Clamp01(playerGuard.GuardMeter / Mathf.Max(0.01f, playerGuard.GuardMax));
            guardFill.style.width = Length.Percent(share * 100f);
            guardBar.EnableInClassList("hud__bar--broken", broken);
        }

        void UpdatePips()
        {
            if (pips == null || playerHealing == null) return;
            int max = playerHealing.MaxCharges;
            if (pipElements.Count != max)
            {
                pips.Clear();
                pipElements.Clear();
                for (int i = 0; i < max; i++)
                {
                    var pip = new VisualElement();
                    pip.AddToClassList("hud__pip");
                    pips.Add(pip);
                    pipElements.Add(pip);
                }
            }
            for (int i = 0; i < pipElements.Count; i++) pipElements[i].EnableInClassList("hud__pip--full", i < playerHealing.Charges);
        }

        void UpdateCurrency()
        {
            if (currencyText == null) return;
            GameSession session = GameSession.Current;
            int currency = session != null ? session.Currency : 0;
            if (currency == shownCurrency) return;
            shownCurrency = currency;
            currencyText.text = currency.ToString();
        }
    }
}
