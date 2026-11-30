using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.Rendering.Universal;

namespace CrimsonKagura
{
    public sealed class KaguraCameraDirector : MonoBehaviour
    {
        public Camera Output;
        public float Yaw;
        float pitch=12, trauma;
        Transform pivot;
        CinemachineCamera rig;
        CinemachineThirdPersonFollow arm;
        CinemachineImpulseSource impulse;
        public void Build()
        {
            Output=Camera.main;
            if(!Output)
            {
                var go=new GameObject("Main Camera"); go.tag="MainCamera";
                Output=go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            }
            Output.allowHDR=true; Output.clearFlags=CameraClearFlags.Skybox; Output.backgroundColor=Palette.Sky;
            Output.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            if(!Output.GetComponent<CinemachineBrain>()) Output.gameObject.AddComponent<CinemachineBrain>();
            pivot=MaterialLibrary.Group(transform,"Shoulder pivot",Vector3.zero);
            var cameraObject=MaterialLibrary.Group(transform,"Kagura camera",Vector3.zero).gameObject;
            rig=cameraObject.AddComponent<CinemachineCamera>(); rig.Follow=pivot;
            arm=cameraObject.AddComponent<CinemachineThirdPersonFollow>();
            arm.ShoulderOffset=new Vector3(.55f,0,0); arm.VerticalArmLength=0; arm.CameraSide=1; arm.CameraDistance=5.8f;
            arm.Damping=new Vector3(.06f,.09f,.08f);
            cameraObject.AddComponent<CinemachineImpulseListener>(); impulse=gameObject.AddComponent<CinemachineImpulseSource>();
        }
        public void Frame(Vector3 player,Transform target,Vector2 look,bool title,float dt)
        {
            Yaw+=title?dt*12:look.x; pitch=Mathf.Clamp(pitch-look.y,-12,55);
            var aim=player+Vector3.up*1.45f;
            if(target)
            {
                aim=Vector3.Lerp(aim,target.position+Vector3.up*1.4f,.35f);
                var delta=target.position-player;
                Yaw=Mathf.LerpAngle(Yaw,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*10));
            }
            pivot.SetPositionAndRotation(aim,Quaternion.Euler(pitch,Yaw,0));
            float distance=title?8:5.8f;
            if(Physics.SphereCast(aim+pivot.right*.55f,.22f,-pivot.forward,out var hit,distance,1,QueryTriggerInteraction.Ignore))
                distance=Mathf.Max(.5f,hit.distance-.1f);
            arm.CameraDistance=Mathf.Lerp(arm.CameraDistance,distance,1-Mathf.Exp(-dt*18));
            trauma=Mathf.Max(0,trauma-dt*2); rig.Lens.FieldOfView=56+trauma*8;
        }
        public void Shake(float power){ trauma=Mathf.Max(trauma,power); impulse.GenerateImpulseWithForce(power*.22f); }
    }
}
