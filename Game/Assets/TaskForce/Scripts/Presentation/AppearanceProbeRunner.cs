using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class AppearanceProbeRunner : MonoBehaviour
    {
        private void Start() => StartCoroutine(Map01Probe.VerifyAppearancePlayer());
    }
}
