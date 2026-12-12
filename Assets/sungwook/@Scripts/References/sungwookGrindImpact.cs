using GGW.Codes;
using UnityEngine;

namespace sungwook
{
    public class sungwookGrindImpact : MonoBehaviour
    {
        private static RandomHitParticle hitEffect;

        private void Start()
        {
            if (hitEffect == null)
                hitEffect = FindAnyObjectByType<RandomHitParticle>();

            if (hitEffect != null)
                hitEffect.PlayingParticles();
        }
    }
}
