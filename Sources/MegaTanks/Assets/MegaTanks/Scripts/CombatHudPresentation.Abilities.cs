using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed partial class CombatHudPresentation
    {
        sealed class AbilityTile
        {
            public Image frame, icon, progress;
            public Text timer;
            public CrewDefinition member;
            public int seconds = -1;
            public bool charging;
            public float remaining;
            public Outline tutorialOutline;
        }

        readonly AbilityTile[] abilityTiles = new AbilityTile[5];
        RectTransform abilityStrip;
        Text abilityInfo;
        float infoUntil;
        CrewDefinition inspectedAbility;
        Toggle autoCast;
        RectTransform check;
        Image autoCastLight, autoCastBox;
        Text autoCastState;
        PopupMetalFrame autoCastFrame;
        bool? displayedAutoCast;
        BattleGame abilityGame;

        void BuildAbilityStrip()
        {
            abilityStrip = Rect(transform, "Crew abilities", 0, 0, 0, 109);
            abilityStrip.anchorMin = abilityStrip.anchorMax = new Vector2(.5f, 0);
            abilityStrip.anchoredPosition = new Vector2(0, 144);
            abilityStrip.localScale = Vector3.one * 1.15f;
            foreach (CrewRole role in System.Enum.GetValues(typeof(CrewRole)))
            {
                var tile = abilityTiles[(int)role] = new AbilityTile();
                tile.frame = Image(abilityStrip, role.ToString(), ShapeFactory.CircleSprite, Ink, 0, 0, 92, 92);
                var root = tile.frame.transform;
                tile.frame.raycastTarget = true;
                tile.tutorialOutline = tile.frame.gameObject.AddComponent<Outline>();
                tile.tutorialOutline.effectColor = Gold;
                tile.tutorialOutline.effectDistance = new Vector2(4, -4);
                tile.tutorialOutline.enabled = false;
                var button = root.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    if (tile.charging && tile.remaining <= 0)
                    {
                        inspectedAbility = null;
                        abilityGame.UseAbility(tile.member);
                    }
                    else InspectAbility(tile.member);
                });
                tile.progress = Image(root, "Charge", ShapeFactory.CircleSprite, Gold, 2, 2, 88, 88);
                tile.progress.type = UnityEngine.UI.Image.Type.Filled;
                tile.progress.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                tile.progress.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                var mask = Image(root, "Round mask", ShapeFactory.CircleSprite, Color.white, 7, 7, 78, 78);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                tile.icon = Image(mask.transform, "Icon", null, Color.white, 0, 0, 78, 78);
                Plate(root, "Timer backing", Ink, 0, 79, 92, 30);
                tile.timer = Label(root, "Cooldown", "", 0, 79, 92, 30, 20, TextAnchor.MiddleCenter);
            }
            var control = Image(abilityStrip, "Auto Cast", null, Color.clear, 0, 17, 188, 70);
            control.raycastTarget = true;
            autoCast = control.gameObject.AddComponent<Toggle>();
            autoCast.transition = Selectable.Transition.ColorTint;
            autoCast.targetGraphic = control;
            var shades=autoCast.colors;
            shades.normalColor=Color.clear;
            shades.highlightedColor=new Color(1,1,1,.08f);
            shades.pressedColor=new Color(1,.8f,.2f,.18f);
            shades.selectedColor=Color.clear;
            shades.fadeDuration=.08f;
            autoCast.colors=shades;
            autoCast.toggleTransition = Toggle.ToggleTransition.None;
            autoCastFrame=Rect(control.transform,"Metal frame",0,0,188,70).gameObject.AddComponent<PopupMetalFrame>();
            autoCastFrame.bolts=false;
            autoCastFrame.raycastTarget=false;
            Plate(control.transform,"Dark face",new Color(.1f,.12f,.15f),6,6,176,58);
            Image(control.transform, "Box rim", null, new Color(.04f,.05f,.06f), 14, 16, 39, 39);
            autoCastBox=Image(control.transform, "Box", null, Gold, 16, 18, 35, 35);
            Image(control.transform, "Inset", null, Ink, 19, 21, 29, 29);
            check = Rect(control.transform, "Check", 21, 37, 0, 0);
            check.localRotation = Quaternion.Euler(0, 0, -45);
            Image(check, "Short stroke", null, Gold, 0, 0, 14, 6);
            Image(check, "Long stroke", null, Gold, 8, -17, 6, 23);
            Label(control.transform, "Label", "AUTO CAST", 64, 13, 112, 26, 19);
            autoCastLight=Image(control.transform,"Status light",ShapeFactory.CircleSprite,Gold,65,44,9,9);
            autoCastState=Label(control.transform,"Mode","ON",81,38,92,23,15);
            autoCast.onValueChanged.AddListener(value =>
            {
                abilityGame.SetAutoCast(value);
                autoCast.SetIsOnWithoutNotify(abilityGame.AutoCast);
                RefreshAutoCast(abilityGame.AutoCast);
            });
            var panel = Image(abilityStrip, "Ability details", null, Ink, -270, -138, 540, 126);
            abilityInfo = Label(panel.transform, "Description", "", 14, 5, 512, 116, 22);
            abilityInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            abilityInfo.resizeTextForBestFit = true;
            abilityInfo.resizeTextMinSize = 16;
            abilityInfo.resizeTextMaxSize = 22;
            panel.gameObject.SetActive(false);
        }

        void RefreshAutoCast(bool enabled)
        {
            if(displayedAutoCast==enabled)return;
            displayedAutoCast=enabled;
            check.gameObject.SetActive(enabled);
            autoCastFrame.gold=enabled;
            autoCastFrame.SetVerticesDirty();
            var accent=enabled?Gold:new Color(.65f,.7f,.75f);
            autoCastBox.color=autoCastLight.color=autoCastState.color=accent;
            autoCastState.text=enabled?"ON":"MANUAL";
        }

        void InspectAbility(CrewDefinition member)
        {
            if (member == null) return;
            inspectedAbility = inspectedAbility == member ? null : member;
            infoUntil = Time.unscaledTime + 5;
            abilityInfo.text = $"{member.displayName}  •  {member.abilityName}  ({member.abilityCooldown:0.#}s)\n{member.abilityDescription}";
        }

        void RefreshAbilityStrip(BattleGame game)
        {
            abilityGame = game;
            bool combat = game.Stage.Mode == StageMode.Combat && game.Hull > 0;
            abilityStrip.gameObject.SetActive(combat);
            if (!combat) { inspectedAbility = null; return; }
            int visible = 0;
            float earliest = float.PositiveInfinity;
            bool inspectedVisible = false;
            for (int i = 0; i < game.AlliedCrew.Count; i++)
            {
                var unit = game.AlliedCrew[i];
                var tile = abilityTiles[(int)unit.Role];
                var member = game.IsWeaponSlotOpen(unit.Role) ? game.ActiveCrew(unit.Role) : null;
                tile.frame.gameObject.SetActive(member != null);
                tile.member = member;
                tile.tutorialOutline.enabled = game.AwaitingTutorialSkill && unit.Role == CrewRole.Gunner;
                if (member == null) continue;
                inspectedVisible |= member == inspectedAbility;
                visible++;
                tile.icon.sprite = member.abilityIcon;
                tile.remaining = game.AbilityRemaining(member);
                tile.charging = BattleGame.CanChargeAbility(unit);
                if (tile.charging && tile.remaining > 0) earliest = Mathf.Min(earliest, tile.remaining);
            }
            autoCast.gameObject.SetActive(visible > 0 && game.AutoCastAvailable);
            // Center just the equipped abilities. Auto Cast sits outside the row.
            float halfWidth = (visible * 100 - 8) * .5f;
            ((RectTransform)autoCast.transform).anchoredPosition = new Vector2(halfWidth + 18, -25);
            autoCast.SetIsOnWithoutNotify(game.AutoCast);
            RefreshAutoCast(game.AutoCast);
            if (!inspectedVisible || Time.unscaledTime >= infoUntil) inspectedAbility = null;
            abilityInfo.transform.parent.gameObject.SetActive(inspectedAbility != null);
            float x = -halfWidth;
            for (int i = 0; i < game.AlliedCrew.Count; i++)
            {
                var tile = abilityTiles[(int)game.AlliedCrew[i].Role];
                if (tile.member == null) continue;
                tile.frame.rectTransform.anchoredPosition = new Vector2(x, 0);
                x += 100;
                int seconds = tile.remaining <= 0 ? 0 : tile.charging ? Mathf.CeilToInt(tile.remaining) : -2;
                bool next = tile.charging && tile.remaining == earliest;
                Color accent = seconds == 0 ? new Color(.35f, 1, .65f) : next ? Gold : Color.white;
                tile.frame.color = Ink;
                tile.icon.color = tile.charging ? Color.white : Color.gray;
                tile.timer.color = accent;
                tile.progress.color = accent;
                tile.progress.fillAmount = 1 - Mathf.Clamp01(tile.remaining / Mathf.Max(1, tile.member.abilityCooldown));
                if (tile.seconds == seconds) continue;
                tile.seconds = seconds;
                tile.timer.text = seconds < 0 ? "HOLD" : seconds == 0 ? "READY" : seconds + "s";
            }
        }
    }
}
