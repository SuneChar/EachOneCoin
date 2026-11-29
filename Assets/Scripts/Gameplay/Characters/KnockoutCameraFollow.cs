using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // Keeps the camera glued to the character normally, and lets it drift after a knocked-out body
    // during the respawn wait. While following it is detached so the body's spin does not drag the view.
    public sealed class KnockoutCameraFollow : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float followSmoothSeconds = 0.3f;
        [SerializeField, Min(0.05f)] private float returnSmoothSeconds = 0.28f;
        private Transform owner;
        private Transform follow;
        private Vector3 anchoredLocalPosition;
        private Quaternion anchoredLocalRotation;
        private Vector3 followOffset;
        private Quaternion followRotation;
        private bool following;
        private bool returning;

        public bool IsFollowing => following;

        private void Awake()
        {
            owner = transform.parent;
            anchoredLocalPosition = transform.localPosition;
            anchoredLocalRotation = transform.localRotation;
            CaptureAnchor();
        }

        private void CaptureAnchor()
        {
            followRotation = transform.rotation;
            followOffset = owner != null ? transform.position - owner.position : transform.position;
        }

        public void BeginFollow(Transform target)
        {
            if (owner == null) owner = transform.parent;
            follow = target;
            if (follow == null) return;
            // Capture once, while the camera still sits at its authored anchor.
            if (!following && !returning) CaptureAnchor();
            following = true;
            returning = false;
            transform.SetParent(follow.parent, true);
        }

        public void Release()
        {
            if (following) returning = true;
            following = false;
            follow = null;
            if (owner == null) return;
            transform.SetParent(owner, true);
            if (!returning) transform.localPosition = anchoredLocalPosition;
        }

        private void LateUpdate()
        {
            // The body is destroyed after its lifespan; without this the camera would freeze in place.
            if (following && follow == null) { Release(); return; }
            if (following && follow != null)
            {
                Vector3 desired = follow.position + followOffset;
                transform.position = Vector3.Lerp(transform.position, desired, SmoothFactor(followSmoothSeconds));
                transform.rotation = Quaternion.Slerp(transform.rotation, followRotation, SmoothFactor(followSmoothSeconds));
                return;
            }
            if (!returning || owner == null) return;
            Vector3 home = owner.TransformPoint(anchoredLocalPosition);
            Quaternion homeRotation = owner.rotation * anchoredLocalRotation;
            transform.position = Vector3.Lerp(transform.position, home, SmoothFactor(returnSmoothSeconds));
            transform.rotation = Quaternion.Slerp(transform.rotation, homeRotation, SmoothFactor(returnSmoothSeconds));
            if ((transform.position - home).sqrMagnitude > 0.0004f || Quaternion.Angle(transform.rotation, homeRotation) > 1f) return;
            transform.localPosition = anchoredLocalPosition;
            transform.localRotation = anchoredLocalRotation;
            returning = false;
        }

        private static float SmoothFactor(float seconds)
        {
            if (seconds <= 0f) return 1f;
            return 1f - Mathf.Exp(-Time.unscaledDeltaTime / seconds);
        }
    }
}
