using System.Collections;
using UnityEngine;

namespace FlorestaRV
{
    public class ScareZone : MonoBehaviour
    {
        [Tooltip("Qual foto usar (0, 1, 2...)")]
        public int scareIndex = 0;
        [Tooltip("Segundos de suspense antes do susto")]
        public float delay = 1.5f;
        public float radius = 2f;

        public bool Fired { get; private set; }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<CharacterController>() != null) Fire();
        }

        public void Fire()
        {
            if (Fired || JumpScare.Instance == null) return;
            Fired = true;
            StartCoroutine(Routine());
        }

        IEnumerator Routine()
        {
            JumpScare.Instance.PlayHeartbeat();
            yield return new WaitForSeconds(delay);
            JumpScare.Instance.Play(scareIndex);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
