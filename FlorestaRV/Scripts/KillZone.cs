using UnityEngine;

namespace FlorestaRV
{
    public class KillZone : MonoBehaviour
    {
        public string message = "Splash! Você caiu na água.";

        void OnTriggerEnter(Collider other)
        {
            var cc = other.GetComponentInParent<CharacterController>();
            if (cc == null || GameManager.Instance == null) return;
            GameManager.Instance.RespawnPlayer(message);
        }
    }
}
