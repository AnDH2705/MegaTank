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
            var panel = Image(upgradeOverlay, "Upgrade panel", null, Color.white, 1000, 215, 850, 640);
            PopupVisualStyle.Frame(panel);
            var badge=Image(panel.transform,"Duration badge",null,Gold,210,-24,430,68);
            PopupVisualStyle.Frame(badge,true,false);
            upgradeTitle = Label(panel.transform, "Title", "", 50, 65, 750, 100, 44,TextAnchor.MiddleCenter);
            upgradeTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            upgradeLevel = Label(panel.transform, "Level", "", 60, 170, 730, 55, 34,TextAnchor.MiddleCenter);
            upgradeLevel.color = Gold;
            var slot=Image(panel.transform,"Weapon display frame",null,Gold,55,255,235,225);
            PopupVisualStyle.Frame(slot,true,false);
            upgradeIcon = Image(panel.transform, "Weapon icon", null, Color.white, 78, 275, 190, 182);
            upgradeDescription = Label(panel.transform, "Description", "", 330, 260, 450, 210, 30);
            upgradeDescription.fontStyle=FontStyle.BoldAndItalic;
            upgradeDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
            upgradeCaption = Label(badge.transform, "Duration", "", 15, 10, 400, 45, 25,TextAnchor.MiddleCenter);
            upgradeCaption.color = Ink;
            var action = Image(panel.transform, "Continue", null, Gold, 55, 515, 740, 83);
            PopupVisualStyle.Frame(action,true,false);
            action.raycastTarget = true;
            upgradeButton = action.gameObject.AddComponent<Button>();
            upgradeButton.targetGraphic = action;
            upgradeButton.onClick.AddListener(() => BattleGame.Instance.ContinueUpgradeReveal());
            upgradeButtonLabel = Label(action.transform, "Label", "", 25, 10, 690, 63, 30, TextAnchor.MiddleCenter);
            upgradeButtonLabel.color = Ink;
            PopupVisualStyle.Typography(upgradeTitle,true);PopupVisualStyle.Typography(upgradeLevel,true);
            PopupVisualStyle.Typography(upgradeCaption);PopupVisualStyle.Typography(upgradeButtonLabel);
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

            upgradeTitle.text = permanent ? weapon + " SLOT PERMANENTLY UNLOCKED"
                : ready ? weapon + " READY"
                : offer ? newSlot ? weapon + (game.UpgradeRole == CrewRole.Commando ? " SLOT" : "") + " UNLOCKED!" : "TANK LEVEL UP!"
                : opening ? "OPENING " + (newSlot ? weapon + " SLOT" : "TANK UPGRADE")
                : newSlot ? weapon + " SLOT OPEN" : "TANK LEVEL INCREASED";
            upgradeLevel.text = permanent ? "ACCOUNT LEVEL " + game.UpgradeToLevel
                : ready ? (member != null ? member.displayName.ToUpperInvariant() + " IS ABOARD" : "CREW ABOARD")
                : offer ? "TANK LEVEL " + game.UpgradeFromLevel + " → " + game.UpgradeToLevel
                : "LV " + game.UpgradeToLevel + " FOR THIS STAGE";
            upgradeDescription.text = permanent ? "Available from the start of future stages."
                : ready ? (member != null ? member.displayName : "Your crew") + " is manning the " + weapon + ".\nReady to fight with the tank."
                : !newSlot ? "Your tank gains one level for the rest of this stage."
                : game.UpgradeRole == CrewRole.Commando ? "Opens the commando's slot.\nOlive will join the fight."
                : offer ? "Unlock the " + weapon.ToLowerInvariant() + " slot and equip the default weapon."
                : "Default " + weapon + " equipped.\n" + (member == null ? "Crew needed to fire." : "Crew ready to fire.");
            upgradeCaption.text = permanent ? "PERMANENT UNLOCK"
                : ready ? "CREW READY" : "THIS STAGE ONLY";
            upgradeButtonLabel.text = offer ? newSlot && game.UpgradeRole!=CrewRole.Commando ? "EQUIP " + weapon + " & CONTINUE" : "APPLY UPGRADE & CONTINUE" : opening ? "UNLOCKING..." : "CONTINUE";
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
