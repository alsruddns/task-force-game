using UnityEngine;

namespace TaskForce.Art.DistancePreview
{
    // Opt-in, isolated visual preview: one stable looping state on a cosmetic rig.
    // Never attach to a production/gameplay animator. No transforms, movement or gameplay clocks are owned here.
    [DefaultExecutionOrder(240)]
    public sealed class Art55VisualClockPreview : MonoBehaviour
    {
        Animator visual;
        Art48ImpostorPreview runner;
        Art49HoundPreview hound;
        RuntimeAnimatorController approvedController;
        float start,phase,rate;
        int hash;
        bool configured,allowed;
        public bool Suspended { get; private set; }
        public float RestoredPhase { get; private set; }
        public bool Allowed => allowed;
        public Animator Visual => visual;

        public void Configure(Animator source)
        {
            if(Suspended)Resume(Time.time);
            visual=source;
            runner=GetComponent<Art48ImpostorPreview>();
            hound=GetComponent<Art49HoundPreview>();
            approvedController=source==null?null:source.runtimeAnimatorController;
            configured=source!=null && source.gameObject==gameObject && (runner!=null ^ hound!=null);
            allowed=false;
        }
        public void SetAllowed(bool value,float visualTime)
        {
            allowed=value;
            if(!value)Resume(visualTime);
        }
        public void Tick(float visualTime)
        {
            bool ultra=runner!=null?runner.Ultra:hound!=null&&hound.Ultra;
            bool picture=runner!=null?runner.PictureRenderer.enabled:hound!=null&&hound.PictureRenderer.enabled;
            if(!configured || !allowed || !ultra || !picture){Resume(visualTime);return;}
            if(Suspended){if(visual.runtimeAnimatorController!=approvedController)Resume(visualTime);return;}
            if(!visual.enabled || !visual.isInitialized || visual.applyRootMotion || visual.layerCount!=1 ||
                visual.updateMode!=AnimatorUpdateMode.Normal || visual.runtimeAnimatorController!=approvedController ||
                visual.IsInTransition(0) || visual.speed<=0)return;
            var state=visual.GetCurrentAnimatorStateInfo(0);
            if(!state.loop || state.length<=0 || state.speed<=0 || state.speedMultiplier<=0)return;
            if(visual.GetCurrentAnimatorClipInfoCount(0)!=1)return;
            hash=state.fullPathHash;phase=state.normalizedTime;rate=visual.speed*state.speed*state.speedMultiplier/state.length;
            start=visualTime;visual.enabled=false;Suspended=true;
        }
        void Resume(float visualTime)
        {
            if(!Suspended)return;
            Suspended=false;
            if(visual==null)return;
            visual.enabled=true;
            if(visual.runtimeAnimatorController!=approvedController)return;
            RestoredPhase=phase+Mathf.Max(0,visualTime-start)*rate;
            visual.Play(hash,0,RestoredPhase);
            visual.Update(0);
        }
        void LateUpdate()=>Tick(Time.time);
        void OnDisable()=>Resume(Time.time);
    }
}

