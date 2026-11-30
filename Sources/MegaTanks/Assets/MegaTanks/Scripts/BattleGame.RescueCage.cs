using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        bool cageEvent, cageReleased;
        float cageOpacity;
        SpriteRenderer cagePrisoner;
        void ConfigureRescueCage()
        {
            cageEvent = Stage.CampType == TentType.RescueCrew;
            cageReleased = false;
            cageOpacity = 1;
            bool workshop = Stage.CampType == TentType.Upgrade || Stage.CampType == TentType.TemporaryLevelUp;
            campTent.sprite = Resources.Load<Sprite>(cageEvent ? "Events/PrisonerCage" : workshop ? "Events/UpgradeStation" : "Events/CampTent");
            campTent.sortingOrder = cageEvent ? 40 : -10;
            campTent.transform.localScale = Vector3.one * (cageEvent ? 2.3f / campTent.sprite.bounds.size.y : (workshop ? 9.6f : 10f) / campTent.sprite.bounds.size.x);
            if (cagePrisoner == null)
                cagePrisoner = CreateCampSprite("Captive cat crew", campTent.transform, null, 39);
            var member = Stage.RescueMember;
            cagePrisoner.gameObject.SetActive(cageEvent && Crew.IsCatalogMember(member));
            if (!cagePrisoner.gameObject.activeSelf) return;
            cagePrisoner.sprite = member.equippedSprite != null ? member.equippedSprite : member.portrait;
            var size = cagePrisoner.sprite.bounds.size;
            float scale = campTent.transform.localScale.x;
            cagePrisoner.transform.localScale = Vector3.one * (1.15f / (Mathf.Max(size.x, size.y) * scale));
            cagePrisoner.transform.localPosition = Vector3.zero;
            var bounds = cagePrisoner.bounds;
            // Equipped sprites have authored pivots, so align their actual feet rather than assuming a center pivot.
            cagePrisoner.transform.position += new Vector3(campTent.transform.position.x - .08f - bounds.center.x,
                campTent.transform.position.y + .35f - bounds.min.y, 0);
        }
        Vector3? ReleaseCagePrisoner()
        {
            if (!cageEvent || campTent == null || !campTent.gameObject.activeSelf) return null;
            cageReleased = true;
            cagePrisoner.gameObject.SetActive(false);
            // The supplied cage is one piece; dissolve it instead of inventing a hinged door.
            return new Vector3(cagePrisoner.transform.position.x, GroundHeight, 0);
        }
        void AdvanceCageRelease(float seconds)
        {
            if (!cageEvent || !cageReleased || campTent == null) return;
            cageOpacity = Mathf.Max(0, cageOpacity - seconds / .3f);
            campTent.color = new Color(1, 1, 1, cageOpacity);
        }
    }
}
