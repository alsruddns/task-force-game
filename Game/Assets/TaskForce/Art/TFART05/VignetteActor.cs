using UnityEngine;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.EnvironmentPreview
{
    public sealed class VignetteActor : MonoBehaviour
    {
        [SerializeField] ArtEquipmentPreview equipment;
        [SerializeField] FaceAccessoryPreview face;
        [SerializeField] string armor, held;
        [SerializeField] FaceAccessoryPreview.Style faceStyle;
        [SerializeField] bool infected;
        public bool Infected=>infected;
        public FaceAccessoryPreview.Style FaceStyle=>faceStyle;
        public void Configure(ArtEquipmentPreview e,FaceAccessoryPreview f,string a,string h,FaceAccessoryPreview.Style s,bool i)
        {equipment=e;face=f;armor=a;held=h;faceStyle=s;infected=i;}
        void Start()
        {
            equipment.ApplyEquipment(armor,held);
            if(face!=null)face.Apply(faceStyle);
            var animator=GetComponent<Animator>();if(animator!=null)animator.SetFloat("Speed",1);
        }
    }

}
