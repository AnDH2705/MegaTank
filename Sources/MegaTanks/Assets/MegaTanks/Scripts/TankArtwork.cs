using UnityEngine;

namespace MegaTanks
{
    public sealed class TankArtwork : MonoBehaviour
    {
        [SerializeField] TankPaintPalette paintPalette;
        public TankPaintPalette PaintPalette => paintPalette;
        public void SetPaintPalette(TankPaintPalette palette)
        {
            paintPalette = palette;
            foreach (var paint in GetComponentsInChildren<WeaponPaintMask>(true))
                if (paint.enabled) paint.Apply();
        }
        void OnValidate()
        {
            foreach (var paint in GetComponentsInChildren<WeaponPaintMask>(true))
                if (paint.isActiveAndEnabled) paint.Apply();
        }

        [SerializeField] GunArtwork machineGun;
        [SerializeField] GunArtwork mainGun;
        [SerializeField] SpriteRenderer stockMainGunMantlet;
        [SerializeField] SpriteRenderer bakedMainGunMantletFrame;
        [SerializeField] RectInt bakedMainGunMantletRect;
        [SerializeField] MainGunVisualOverride[] mainGunVisualOverrides = System.Array.Empty<MainGunVisualOverride>();
        [SerializeField] Vector2 integratedMainGunOffset;
        [SerializeField, HideInInspector] GunArtwork replacementMainGun;
        [SerializeField, HideInInspector] GunArtwork mainGunVisualPrefab;
        [SerializeField, HideInInspector] GunArtwork replacementMortarGun;
        [SerializeField, HideInInspector] GunArtwork mortarVisualPrefab;
        [SerializeField, HideInInspector] GunArtwork replacementMachineGun;
        [SerializeField, HideInInspector] GunArtwork machineGunVisualPrefab;
        [SerializeField] MortarArtwork mortar;
        [SerializeField] TankTrackAnimator tracks;
        [SerializeField] Transform body;
        [SerializeField] BossCrewSeat[] bossCrewSeats = System.Array.Empty<BossCrewSeat>();
        [SerializeField] SpriteClipPlayer[] exhaustPuffs;
        Vector3 bodyRest;
        SpriteRenderer[] wheels;
        (SpriteRenderer renderer, Sprite sprite)[] openMountFrame;
        Quaternion[] wheelRest;
        bool initialized;
        float smokeTimer;
        int nextPuff;
        public GunArtwork MachineGun => replacementMachineGun != null ? replacementMachineGun : machineGun;
        public EnemyEntity EnemyOwner { get; set; }
        public GunArtwork MainGun => replacementMainGun != null ? replacementMainGun : mainGun;
        public GunArtwork MissilePack => replacementMortarGun;
        public MortarArtwork Mortar => mortar;
        public void BindMortar(MortarArtwork visual) { mortar = visual; }
        public TankTrackAnimator Tracks => tracks;
        public void BindTracks(TankTrackAnimator animation) { tracks = animation; }

        [System.Serializable]
        public struct MainGunVisualOverride
        {
            public GunDefinition weapon;
            public GunArtwork artwork;
        }

        [System.Serializable]
        public struct BossCrewSeat
        {
            public CrewRole role;
            public Vector3 position;
            [Min(.01f)] public float size;
            public int sortingOrder;

            public BossCrewSeat(CrewRole role, Vector3 position, float size, int sortingOrder)
            {
                this.role = role;
                this.position = position;
                this.size = size;
                this.sortingOrder = sortingOrder;
            }
        }

        public void ConfigureBossCrewSeats(BossCrewSeat[] seats) => bossCrewSeats = seats;

        internal void AddBossCrewArtwork(BossEncounterSettings settings)
        {
            foreach (var seat in bossCrewSeats)
            {
                var member = settings.CrewMember(seat.role);
                if (seat.role == CrewRole.Commando || member == null || member.equippedSprite == null) continue;
                var visual = new GameObject($"Boss crew - {seat.role}").AddComponent<SpriteRenderer>();
                visual.gameObject.layer = body.gameObject.layer;
                visual.sprite = member.equippedSprite;
                visual.sortingOrder = seat.sortingOrder;
                visual.transform.SetParent(body, false);
                visual.transform.localPosition = seat.position;
                var spriteSize = visual.sprite.bounds.size;
                visual.transform.localScale = Vector3.one * (seat.size / Mathf.Max(spriteSize.x, spriteSize.y));
            }
        }

        public GunArtwork GetMainGunVisual(GunDefinition definition)
        {
            if (definition == null) return null;
            foreach (var visual in mainGunVisualOverrides)
                if (visual.weapon == definition && visual.artwork != null) return visual.artwork;
            return definition.artworkPrefab;
        }

        public void EquipMachineGunVisual(GunDefinition definition)
        {
            var prefab = definition != null ? definition.artworkPrefab : null;
            bool showStock = prefab == null || !prefab.IncludesMachineGunReceiver;
            foreach (var part in GetComponentsInChildren<SpriteRenderer>(true))
                if (part.name == "33_roof_gun_mount" || part.name == "34_roof_gun_grips" || part.name == "35_roof_gun_receiver") part.enabled = showStock;
            if (prefab == machineGunVisualPrefab) return;
            machineGun.ResetVisual();
            // Keep the mount and its AutoTurret alive while hiding the original artwork.
            foreach (Transform part in machineGun.transform) part.gameObject.SetActive(prefab == null);
            if (replacementMachineGun != null)
            {
                replacementMachineGun.gameObject.SetActive(false);
                Destroy(replacementMachineGun.gameObject);
            }
            replacementMachineGun = null;
            machineGunVisualPrefab = prefab;
            if (prefab == null) return;
            replacementMachineGun = Instantiate(prefab, machineGun.transform.parent, false);
            replacementMachineGun.transform.localPosition = machineGun.transform.localPosition;
            foreach (var part in replacementMachineGun.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = machineGun.gameObject.layer;
            replacementMachineGun.ResetVisual();
        }

        public void EquipMainGunVisual(GunDefinition definition)
        {
            var prefab = GetMainGunVisual(definition);
            if (prefab == mainGunVisualPrefab) return;
            mainGun.ResetVisual();
            bool includesMantlet = prefab != null && prefab.IncludesMantlet;
            SetStockMantletVisible(!includesMantlet || !mainGun.gameObject.activeSelf);
            foreach (Transform part in mainGun.transform) part.gameObject.SetActive(prefab == null);
            if (replacementMainGun != null)
            {
                replacementMainGun.gameObject.SetActive(false);
                Destroy(replacementMainGun.gameObject);
            }
            replacementMainGun = null;
            mainGunVisualPrefab = prefab;
            if (prefab == null) return;
            replacementMainGun = Instantiate(prefab, mainGun.transform.parent, false);
            replacementMainGun.transform.localPosition = mainGun.transform.localPosition
                + (includesMantlet ? (Vector3)integratedMainGunOffset : Vector3.zero);
            foreach (var part in replacementMainGun.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = mainGun.gameObject.layer;
            replacementMainGun.gameObject.SetActive(mainGun.gameObject.activeSelf);
            replacementMainGun.ResetVisual();
        }

        void SetStockMantletVisible(bool visible)
        {
            if (stockMainGunMantlet != null) stockMainGunMantlet.enabled = visible;
            if (bakedMainGunMantletFrame == null) return;
            var roof = bakedMainGunMantletFrame.GetComponent<TankRoofOutline>();
            if (roof != null)
            {
                var hole=bakedMainGunMantletRect;
                roof.SetCannonCutout(!visible,new Rect(hole.x,hole.y,hole.width,hole.height));
                return;
            }
            if (!visible && openMountFrame == null)
            {
                // Keep the three regions of the hull frame outside the baked mantlet.
                var source = bakedMainGunMantletFrame.sprite;
                var cut = bakedMainGunMantletRect;
                float rightWidth = source.rect.width - cut.xMin;
                openMountFrame = new[]
                {
                    CreateFrameRegion(new Rect(0, 0, cut.xMin, source.rect.height)),
                    CreateFrameRegion(new Rect(cut.xMin, 0, rightWidth, cut.yMin)),
                    CreateFrameRegion(new Rect(cut.xMin, cut.yMax, rightWidth, source.rect.height - cut.yMax))
                };
            }
            bakedMainGunMantletFrame.enabled = visible;
            if (openMountFrame != null)
                foreach (var region in openMountFrame) region.renderer.enabled = !visible;
        }

        (SpriteRenderer renderer, Sprite sprite) CreateFrameRegion(Rect region)
        {
            var frame = bakedMainGunMantletFrame;
            var source = frame.sprite;
            var piece = new GameObject("Hull frame around cannon mount").AddComponent<SpriteRenderer>();
            piece.gameObject.layer = frame.gameObject.layer;
            piece.transform.SetParent(frame.transform, false);
            piece.transform.localPosition = (region.position - source.pivot) / source.pixelsPerUnit;
            region.position += source.rect.position;
            piece.sprite = Sprite.Create(source.texture, region, Vector2.zero, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            piece.sharedMaterial = frame.sharedMaterial;
            piece.color = frame.color;
            piece.sortingLayerID = frame.sortingLayerID;
            piece.sortingOrder = frame.sortingOrder;
            return (piece, piece.sprite);
        }

        void OnDestroy()
        {
            if (openMountFrame == null) return;
            foreach (var region in openMountFrame) Destroy(region.sprite);
        }

        public void EquipMortarVisual(GunDefinition definition)
        {
            var prefab = definition != null ? definition.artworkPrefab : null;
            if (prefab == mortarVisualPrefab) return;
            mortar.ResetVisual();
            foreach (Transform part in mortar.transform) part.gameObject.SetActive(prefab == null);
            if (replacementMortarGun != null)
            {
                replacementMortarGun.gameObject.SetActive(false);
                Destroy(replacementMortarGun.gameObject);
            }
            replacementMortarGun = null;
            mortarVisualPrefab = prefab;
            if (prefab == null) return;
            replacementMortarGun = Instantiate(prefab, mortar.transform.parent, false);
            replacementMortarGun.transform.localPosition = mortar.transform.localPosition;
            foreach (var part in replacementMortarGun.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = mortar.gameObject.layer;
            replacementMortarGun.ResetVisual();
        }

        public void Configure(GunArtwork mg, GunArtwork cannon, Transform hull, SpriteClipPlayer[] smoke,
            SpriteRenderer cannonMantlet = null, Vector2 integratedMountOffset = default)
        {
            machineGun = mg;
            mainGun = cannon;
            stockMainGunMantlet = cannonMantlet;
            integratedMainGunOffset = integratedMountOffset;
            body = hull;
            exhaustPuffs = smoke;
        }

        public void ConfigureMainGunOverrides(SpriteRenderer frame, RectInt mantlet, MainGunVisualOverride[] overrides)
        {
            bakedMainGunMantletFrame = frame;
            bakedMainGunMantletRect = mantlet;
            mainGunVisualOverrides = overrides;
        }

        internal void ShowWeaponSlots(bool main, bool sub, bool special)
        {
            mainGun.gameObject.SetActive(main);
            if (replacementMainGun != null) replacementMainGun.gameObject.SetActive(main);
            SetStockMantletVisible(!main || mainGunVisualPrefab == null || !mainGunVisualPrefab.IncludesMantlet);
            machineGun.gameObject.SetActive(sub);
            if (replacementMachineGun != null) replacementMachineGun.gameObject.SetActive(sub);
            mortar.gameObject.SetActive(special);
            if (replacementMortarGun != null) replacementMortarGun.gameObject.SetActive(special);
        }

        internal void StopCombatEffects()
        {
            MachineGun.ResetVisual();
            MainGun.ResetVisual();
            if (replacementMortarGun != null) replacementMortarGun.ResetVisual();
            if (mortar != null) mortar.ResetVisual();
            foreach (var puff in exhaustPuffs) puff.Stop();
        }

        public void ResetVisual()
        {
            if (!initialized)
            {
                bodyRest = body.localPosition;
                wheels = System.Array.FindAll(GetComponentsInChildren<SpriteRenderer>(), renderer => renderer.name.Contains("_wheel_"));
                wheelRest = new Quaternion[wheels.Length];
                for (int i = 0; i < wheels.Length; i++) wheelRest[i] = wheels[i].transform.localRotation;
                initialized = true;
            }
            for (int i = 0; i < wheels.Length; i++) wheels[i].transform.localRotation = wheelRest[i];
            body.localPosition = bodyRest;
            StopCombatEffects();
            if (tracks != null) tracks.ResetVisual();
            smokeTimer = 0;
            nextPuff = 0;
        }

        void Update()
        {
            var game = BattleGame.Instance;
            if (game == null) return;
            float travel = EnemyOwner != null ? -EnemyOwner.Velocity.x * Time.deltaTime : game.TankTravelThisFrame;
            if (!game.Running && (EnemyOwner != null || travel == 0)) return;
            if (!initialized) ResetVisual();
            body.localPosition = bodyRest + Vector3.up * (Mathf.Sin(Time.time * 17) * .007f);
            foreach (var wheel in wheels)
            {
                float radius = wheel.sprite.bounds.size.y * Mathf.Abs(wheel.transform.lossyScale.y) * .5f;
                wheel.transform.Rotate(0, 0, -travel / Mathf.Max(.01f, radius) * Mathf.Rad2Deg);
            }
            smokeTimer -= Time.deltaTime;
            if (smokeTimer <= 0 && exhaustPuffs.Length > 0)
            {
                exhaustPuffs[nextPuff].Play(continueOutsideCombat: EnemyOwner == null);
                nextPuff = (nextPuff + 1) % exhaustPuffs.Length;
                smokeTimer = .3f;
            }
        }
    }
}
