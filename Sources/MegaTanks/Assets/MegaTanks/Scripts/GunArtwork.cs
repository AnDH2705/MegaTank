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
        Vector3 secondRest;
        float secondRecoil;
        bool alternate;
        Vector3 restPosition;
        bool initialized;
        float recoil;
        BattleVfxEffect activeMuzzle;
        int muzzleVersion;
        public Transform Muzzle => alternate && secondMuzzle != null ? secondMuzzle : muzzle;
        public bool IncludesMantlet => includesMantlet;
        public Vector2 FireDirection => transform.TransformVector(Quaternion.Euler(0, 0, artworkAngle) * Vector3.right).normalized;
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

        public void SelectBarrel(int shotIndex) { alternate = secondMuzzle != null && (shotIndex & 1) != 0; }

        void Initialize()
        {
            if (initialized) return;
            restPosition = recoilPart.localPosition;
            if (secondBarrel != null) secondRest = secondBarrel.localPosition;
            initialized = true;
        }

        public void Aim(Vector2 direction)
        {
            Vector3 local = transform.parent != null ? transform.parent.InverseTransformVector(direction) : (Vector3)direction;
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg - artworkAngle);
        }

        public void Fire(bool heavy=false)
        {
            Initialize();
            if (alternate && secondBarrel != null) secondRecoil = recoilDistance;
            else recoil = recoilDistance;
            StopMuzzle();
            muzzleEffect.Stop();
            if (secondEffect != null) secondEffect.Stop();
            activeMuzzle=BattleGame.Instance?.Vfx?.Muzzle(Muzzle,FireDirection,heavy);
            if(activeMuzzle==null)(alternate && secondEffect != null ? secondEffect : muzzleEffect).Play();
            else muzzleVersion=activeMuzzle.Version;
        }

        public void ResetVisual()
        {
            Initialize();
            recoil = 0;
            secondRecoil = 0;
            alternate = false;
            if (secondBarrel != null) secondBarrel.localPosition = secondRest;
            if (secondEffect != null) secondEffect.Stop();
            recoilPart.localPosition = restPosition;
            transform.localRotation = Quaternion.identity;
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
        }
    }
}
