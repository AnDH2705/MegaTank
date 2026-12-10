using UnityEngine;

namespace MegaTanks
{
    public sealed class GunArtwork : MonoBehaviour
    {
        [SerializeField] Transform recoilPart;
        [SerializeField] Transform muzzle;
        [SerializeField] SpriteClipPlayer muzzleEffect;
        [SerializeField] float artworkAngle;
        [SerializeField] float recoilDistance = .06f;
        [SerializeField] Transform secondBarrel;
        [SerializeField] Transform secondMuzzle;
        [SerializeField] SpriteClipPlayer secondEffect;
        [SerializeField] bool includesMantlet;
        [SerializeField] bool includesMachineGunReceiver;
        [SerializeField] Transform[] barrels;
        [SerializeField] Transform[] muzzles;
        [SerializeField] Transform[] muzzleEffectSockets;
        [SerializeField] Transform aimingPart;
        Transform AimTransform => aimingPart != null ? aimingPart : transform;
        Vector3[] barrelRest;
        float[] barrelRecoil;
        int selectedBarrel;
        bool MultiBarrel => barrels != null && barrels.Length > 0 && muzzles != null && muzzles.Length == barrels.Length;
        Vector3 secondRest;
        float secondRecoil;
        bool alternate;
        Vector3 restPosition;
        bool initialized;
        float recoil;
        BattleVfxEffect activeMuzzle;
        int muzzleVersion;
        public Transform Muzzle => MultiBarrel ? muzzles[selectedBarrel] : alternate && secondMuzzle != null ? secondMuzzle : muzzle;
        public bool IncludesMantlet => includesMantlet;
        public bool IncludesMachineGunReceiver => includesMachineGunReceiver;
        public void SetIncludesMachineGunReceiver(bool value) => includesMachineGunReceiver = value;
        public Vector2 FireDirection => AimTransform.TransformVector(Quaternion.Euler(0, 0, artworkAngle) * Vector3.right).normalized;
        public bool EffectPlaying => (activeMuzzle!=null&&activeMuzzle.IsPlaying(muzzleVersion))||(muzzleEffect != null && muzzleEffect.Playing)||(secondEffect != null && secondEffect.Playing);

        public void Configure(Transform barrel, Transform socket, SpriteClipPlayer effect, float angle, float distance, bool includesMantlet = false)
        {
            recoilPart = barrel;
            muzzle = socket;
            muzzleEffect = effect;
            artworkAngle = angle;
            recoilDistance = distance;
            this.includesMantlet = includesMantlet;
        }

        public void ConfigureSecondBarrel(Transform barrel, Transform socket, SpriteClipPlayer effect)
        { secondBarrel = barrel; secondMuzzle = socket; secondEffect = effect; }

        public void ConfigureBarrels(Transform[] movingParts, Transform[] sockets)
        { barrels = movingParts; muzzles = sockets; }

        public void ConfigureMuzzleEffects(Transform[] sockets) => muzzleEffectSockets = sockets;
        public void ConfigureAimingPart(Transform part) => aimingPart = part;

        public void SelectBarrel(int shotIndex)
        {
            selectedBarrel = MultiBarrel ? Mathf.Abs(shotIndex % barrels.Length) : 0;
            alternate = secondMuzzle != null && (shotIndex & 1) != 0;
        }

        void Initialize()
        {
            if (initialized) return;
            restPosition = recoilPart.localPosition;
            if (secondBarrel != null) secondRest = secondBarrel.localPosition;
            if (MultiBarrel)
            {
                barrelRest = new Vector3[barrels.Length]; barrelRecoil = new float[barrels.Length];
                for (int i = 0; i < barrels.Length; i++) barrelRest[i] = barrels[i].localPosition;
            }
            initialized = true;
        }

        public void Aim(Vector2 direction)
        {
            var aiming = AimTransform;
            Vector3 local = aiming.parent != null ? aiming.parent.InverseTransformVector(direction) : (Vector3)direction;
            aiming.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg - artworkAngle);
        }

        public void Fire(bool heavy=false)
        {
            Initialize();
            if (MultiBarrel) barrelRecoil[selectedBarrel] = recoilDistance;
            else if (alternate && secondBarrel != null) secondRecoil = recoilDistance;
            else recoil = recoilDistance;
            StopMuzzle();
            muzzleEffect.Stop();
            if (secondEffect != null) secondEffect.Stop();
            var effectSocket = MultiBarrel && muzzleEffectSockets != null && muzzleEffectSockets.Length == muzzles.Length
                ? muzzleEffectSockets[selectedBarrel] : Muzzle;
            activeMuzzle=BattleGame.Instance?.Vfx?.Muzzle(effectSocket,FireDirection,heavy);
            if(activeMuzzle==null)(alternate && secondEffect != null ? secondEffect : muzzleEffect).Play();
            else muzzleVersion=activeMuzzle.Version;
        }

        public void ResetVisual()
        {
            Initialize();
            recoil = 0;
            secondRecoil = 0;
            alternate = false;
            selectedBarrel = 0;
            if (MultiBarrel) for (int i = 0; i < barrels.Length; i++) { barrels[i].localPosition = barrelRest[i]; barrelRecoil[i] = 0; }
            if (secondBarrel != null) secondBarrel.localPosition = secondRest;
            if (secondEffect != null) secondEffect.Stop();
            recoilPart.localPosition = restPosition;
            transform.localRotation = Quaternion.identity;
            if (aimingPart != null) aimingPart.localRotation = Quaternion.identity;
            muzzleEffect.Stop();
            StopMuzzle();
        }

        void StopMuzzle()
        {
            if(activeMuzzle==null)return;
            activeMuzzle.Cancel(muzzleVersion);activeMuzzle=null;
        }

        void LateUpdate()
        {
            if (BattleGame.Instance == null || !BattleGame.Instance.Running) return;
            Initialize();
            recoil = Mathf.MoveTowards(recoil, 0, recoilDistance / .16f * Time.deltaTime);
            Vector3 axis = Quaternion.Euler(0, 0, artworkAngle) * Vector3.right;
            recoilPart.localPosition = restPosition - axis * recoil;
            secondRecoil = Mathf.MoveTowards(secondRecoil, 0, recoilDistance / .16f * Time.deltaTime);
            if (secondBarrel != null) secondBarrel.localPosition = secondRest - axis * secondRecoil;
            if (MultiBarrel) for (int i = 0; i < barrels.Length; i++)
            {
                barrelRecoil[i] = Mathf.MoveTowards(barrelRecoil[i], 0, recoilDistance / .16f * Time.deltaTime);
                barrels[i].localPosition = barrelRest[i] - axis * barrelRecoil[i];
            }
        }
    }
}
