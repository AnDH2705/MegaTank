using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CombatHudPresentation
    {
        RectTransform upgradeOverlay;
        public RectTransform UpgradeRevealRoot => upgradeOverlay;
        readonly Image[] upgradeShades = new Image[4];
        readonly Image[] upgradeBorder = new Image[4];
        Text upgradeTitle, upgradeLevel, upgradeDescription, upgradeCaption, upgradeButtonLabel, slotLock;
        Image upgradeIcon, permanentSlotCard, permanentSlotIcon;
        Button upgradeButton;
        RectTransform upgradePadlock;
        CanvasGroup upgradeLockGroup;

        void BuildUpgradeReveal()
        {
            upgradeOverlay = Rect(transform, "Upgrade reveal", 0, 0, 1920, 1080);
            var canvas = upgradeOverlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 2000;
            upgradeOverlay.gameObject.AddComponent<GraphicRaycaster>();
            var blocker = Image(upgradeOverlay, "Input blocker", null, Color.clear, 0, 0, 1920, 1080);
            blocker.raycastTarget = true;
            for (int i = 0; i < upgradeShades.Length; i++)
                upgradeShades[i] = Image(upgradeOverlay, "Scene shade " + i, null, new Color(.015f, .025f, .04f, .65f), 0, 0, 1, 1);
            permanentSlotCard = Image(upgradeOverlay, "Permanent slot card", null, new Color(Ink.r, Ink.g, Ink.b, 1), 350, 350, 320, 300);
            permanentSlotIcon = Image(upgradeOverlay, "Permanent weapon", null, Color.white, 400, 420, 220, 160);
            for (int i = 0; i < upgradeBorder.Length; i++)
                upgradeBorder[i] = Image(upgradeOverlay, "Slot highlight " + i, null, Gold, 0, 0, 1, 1);
            upgradePadlock = Rect(upgradeOverlay, "Opening lock", 0, 0, 72, 90);
            upgradeLockGroup = upgradePadlock.gameObject.AddComponent<CanvasGroup>();
            upgradeLockGroup.blocksRaycasts = false;
            Image(upgradePadlock, "Shackle left", null, Gold, 10, 0, 10, 40);
            Image(upgradePadlock, "Shackle top", null, Gold, 10, 0, 52, 10);
            Image(upgradePadlock, "Shackle right", null, Gold, 52, 0, 10, 40);
            Image(upgradePadlock, "Lock body", null, Gold, 0, 30, 72, 55);
            Image(upgradePadlock, "Keyhole", null, Ink, 31, 47, 10, 22);
            slotLock = Label(upgradeOverlay, "Slot lock", "", 0, 0, 360, 44, 26, TextAnchor.MiddleCenter);
            slotLock.color = Gold;
            var panel = Image(upgradeOverlay, "Upgrade panel", null, new Color(Ink.r, Ink.g, Ink.b, 1), 1060, 235, 790, 535);
            upgradeTitle = Label(panel.transform, "Title", "", 40, 25, 710, 90, 34);
            upgradeTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            upgradeLevel = Label(panel.transform, "Level", "", 40, 125, 710, 55, 40);
            upgradeLevel.color = Gold;
            upgradeIcon = Image(panel.transform, "Weapon icon", null, Color.white, 40, 205, 140, 140);
            upgradeDescription = Label(panel.transform, "Description", "", 215, 205, 525, 140, 28);
            upgradeDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
            upgradeCaption = Label(panel.transform, "Duration", "", 40, 365, 710, 55, 24);
            upgradeCaption.color = Gold;
            var action = Image(panel.transform, "Continue", null, Gold, 390, 445, 360, 60);
            action.raycastTarget = true;
            upgradeButton = action.gameObject.AddComponent<Button>();
            upgradeButton.targetGraphic = action;
            upgradeButton.onClick.AddListener(() => BattleGame.Instance.ContinueUpgradeReveal());
            upgradeButtonLabel = Label(action.transform, "Label", "", 0, 0, 360, 60, 27, TextAnchor.MiddleCenter);
            upgradeButtonLabel.color = Ink;
            upgradeOverlay.gameObject.SetActive(false);
        }

        public void RefreshHomeUpgradeReveal(BattleGame game) => RefreshUpgradeReveal(game);

        void RefreshUpgradeReveal(BattleGame game)
        {
            bool visible = game.UpgradeRevealOpen && !game.Paused && game.Hull > 0;
            if (visible)
            {
                Transform parent = game.PermanentUpgradeReveal
                    ? game.UI.GetComponent<UICanvasLayout>().View(game.Deployed ? UIScreen.Victory : UIScreen.Home).transform : transform;
                if (upgradeOverlay.parent != parent)
                {
                    upgradeOverlay.SetParent(parent, false);
                    Place(upgradeOverlay, 0, 0, 1920, 1080);
                }
            }
            upgradeOverlay.gameObject.SetActive(visible);
            if (!visible) return;
            bool permanent = game.PermanentUpgradeReveal;
            bool opening = game.UpgradeStep == UpgradeRevealStep.Opening;
            bool offer = game.UpgradeStep == UpgradeRevealStep.Offer;
            bool ready = game.UpgradeStep == UpgradeRevealStep.Ready;
            string weapon = game.UpgradeSlotName;
            bool newSlot = !string.IsNullOrEmpty(weapon);
            var member = game.ActiveCrew(game.UpgradeRole);

            upgradeTitle.text = permanent ? weapon + (game.UpgradeRole == CrewRole.Commando ? "" : " SLOT") + " PERMANENTLY UNLOCKED"
                : ready ? weapon + " READY"
                : offer ? "TEMPORARY TANK UPGRADE"
                : opening ? "OPENING " + (newSlot ? weapon + " SLOT" : "TANK UPGRADE")
                : newSlot ? weapon + " SLOT OPEN" : "TANK LEVEL INCREASED";
            upgradeLevel.text = permanent ? "ACCOUNT LEVEL " + game.UpgradeToLevel
                : ready ? (member != null ? member.displayName.ToUpperInvariant() + " IS ABOARD" : "CREW ABOARD")
                : offer ? "TANK LEVEL " + game.UpgradeFromLevel + " → " + game.UpgradeToLevel
                : "LV " + game.UpgradeToLevel + " FOR THIS STAGE";
            upgradeDescription.text = permanent ? "Available from the start of future stages."
                : ready ? (member != null ? member.displayName : "Your crew") + " is manning the " + weapon + ".\nReady to fight with the tank."
                : !newSlot ? "Your tank gains one level for the rest of this stage."
                : game.UpgradeRole == CrewRole.Commando ? "Opens the frontline position.\nOlive will join the fight."
                : offer ? "Opens the " + weapon + " slot and equips its default weapon for this stage."
                : "Default " + weapon + " equipped.\n" + (member == null ? "Crew needed to fire." : "Crew ready to fire.");
            upgradeCaption.text = permanent ? game.OnboardingMember(game.UpgradeRole).displayName.ToUpperInvariant() + " JOINED YOUR CREW"
                : ready ? "MANNED AND READY TO FIRE"
                : "LASTS UNTIL THIS STAGE ENDS";
            upgradeButtonLabel.text = offer ? "APPLY UPGRADE" : opening ? "UNLOCKING..." : "CONTINUE";
            upgradeButton.interactable = !opening;
            upgradeIcon.sprite = permanentSlotIcon.sprite = game.UpgradeIcon;
            upgradeIcon.gameObject.SetActive(upgradeIcon.sprite != null);
            float reveal = opening ? Mathf.SmoothStep(0, 1, game.UpgradeRevealProgress) : offer ? 0 : 1;
            upgradeIcon.color = Color.Lerp(new Color(.35f, .35f, .35f), Color.white, reveal);
            upgradeIcon.transform.localScale = Vector3.one * (opening ? .8f + .2f * reveal : 1);
            permanentSlotCard.gameObject.SetActive(permanent);
            permanentSlotIcon.gameObject.SetActive(permanent && permanentSlotIcon.sprite != null);
            permanentSlotIcon.transform.localScale = Vector3.one * (.8f + .2f * reveal);

            Vector2 point = new Vector2(510, 500);
            if (!permanent)
            {
                var viewport = game.TankCamera.WorldToViewportPoint(game.UpgradeFocusPoint);
                point = new Vector2(viewport.x * 1920, (1 - viewport.y) * 1080);
            }
            float width = ready ? 440 : 320;
            float height = ready ? 360 : 300;
            float left = Mathf.Clamp(point.x - width * .5f, 0, 1920 - width);
            float top = Mathf.Clamp(point.y - height * .5f, 145, 980 - height);
            Place(upgradeShades[0].rectTransform, 0, 0, 1920, top);
            Place(upgradeShades[1].rectTransform, 0, top + height, 1920, 1080 - top - height);
            Place(upgradeShades[2].rectTransform, 0, top, left, height);
            Place(upgradeShades[3].rectTransform, left + width, top, 1920 - left - width, height);
            Place(upgradeBorder[0].rectTransform, left, top, width, 5);
            Place(upgradeBorder[1].rectTransform, left, top + height - 5, width, 5);
            Place(upgradeBorder[2].rectTransform, left, top, 5, height);
            Place(upgradeBorder[3].rectTransform, left + width - 5, top, 5, height);
            foreach (var edge in upgradeBorder)
                edge.color = new Color(Gold.r, Gold.g, Gold.b, .7f + .3f * Mathf.Sin(Time.unscaledTime * 5));
            Place(slotLock.rectTransform, left - 20, top - 48, width + 40, 44);
            upgradePadlock.gameObject.SetActive(newSlot && (offer || (opening && game.UpgradeRevealProgress < .6f)));
            Place(upgradePadlock, left + width * .5f - 36, top + height * .5f - 42 - reveal * 65, 72, 90);
            upgradeLockGroup.alpha = offer ? 1 : Mathf.Clamp01(1 - reveal * 2);
            var shackle = upgradePadlock.Find("Shackle right");
            shackle.localRotation = Quaternion.Euler(0, 0, opening ? -45 * reveal : 0);
            slotLock.text = !newSlot ? "TANK LEVEL UP" : offer || (opening && reveal < .5f) ? "LOCKED • LV " + game.UpgradeToLevel
                : ready ? weapon + " READY" : permanent ? "PERMANENT UNLOCK" : newSlot ? weapon + " EQUIPPED" : "LEVEL UP";
            upgradeOverlay.SetAsLastSibling();
        }
    }
}
