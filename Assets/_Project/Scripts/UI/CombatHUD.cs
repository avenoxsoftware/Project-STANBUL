using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1
{
    public class CombatHUD : MonoBehaviour
    {
        public WeaponSystem weapon;
        public WantedSystem wanted;
        public RectTransform healthFill;
        public Text ammoText;
        public Image[] stars;
        public GameObject crosshair;
        public GameObject[] armedButtons;
        public Image damageFlash;

        static readonly Color starOn = new Color(1f, 0.8f, 0.1f, 1f);
        static readonly Color starOff = new Color(1f, 1f, 1f, 0.18f);
        HealthComponent health;
        int shownAmmo = -1, shownReserve = -1;
        bool shownReload;
        float flash;

        void Start()
        {
            health = weapon.GetComponent<HealthComponent>();
            health.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnDamaged(Transform attacker) => flash = 0.35f;

        void Update()
        {
            healthFill.anchorMax = new Vector2(health.Normalized, 1f);

            bool onFoot = weapon.gameObject.activeInHierarchy;
            bool armed = onFoot && weapon.Armed;
            Set(crosshair, armed && weapon.Aiming);
            for (int i = 0; i < armedButtons.Length; i++) Set(armedButtons[i], armed);
            Set(ammoText.gameObject, armed);

            if (armed && (weapon.Ammo != shownAmmo || weapon.Reserve != shownReserve || weapon.Reloading != shownReload))
            {
                shownAmmo = weapon.Ammo;
                shownReserve = weapon.Reserve;
                shownReload = weapon.Reloading;
                ammoText.text = shownReload ? "ŞARJÖR..." : shownAmmo + " / " + shownReserve;
            }

            bool blink = wanted.Searching && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f;
            for (int i = 0; i < stars.Length; i++)
            {
                Color c = i < wanted.Stars && !blink ? starOn : starOff;
                if (stars[i].color != c) stars[i].color = c;
            }

            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime);
            if (damageFlash.color.a != flash) damageFlash.color = new Color(0.8f, 0f, 0f, flash);
        }

        static void Set(GameObject go, bool value)
        {
            if (go.activeSelf != value) go.SetActive(value);
        }
    }
}
