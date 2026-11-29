using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootTransitionGate : MonoBehaviour
    {
        [SerializeField] private CanvasGroup inputBlocker;
        private int lockCount;

        public bool IsLocked => lockCount > 0;

        public bool TryAcquire()
        {
            if (lockCount > 0) return false;
            Acquire();
            return true;
        }

        public void Acquire()
        {
            lockCount++;
            ApplyBlockerState();
        }

        public void Release()
        {
            if (lockCount > 0) lockCount--;
            ApplyBlockerState();
        }

        public void ForceUnlock()
        {
            lockCount = 0;
            ApplyBlockerState();
        }

        private void OnDisable()
        {
            ForceUnlock();
        }

        private void ApplyBlockerState()
        {
            if (inputBlocker == null) return;
            bool locked = lockCount > 0;
            inputBlocker.blocksRaycasts = locked;
            inputBlocker.interactable = !locked;
        }
    }
}
