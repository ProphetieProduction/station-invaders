#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public sealed class TerminusImpact : MonoBehaviour
    {
        internal GlueLab owner;
        internal int index;
        void OnCollisionEnter(Collision hit)
        {
            if(!owner || hit.contactCount==0)return;
            var contact=hit.GetContact(0);
            owner.Strike(index,contact.point,Mathf.Abs(Vector3.Dot(hit.relativeVelocity,contact.normal)));
        }
    }
}
#endif
