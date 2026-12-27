using UnityEngine;
public sealed class TeamVisuals : MonoBehaviour {
    Animation walk;
    string clip;
    Vector3 old;
    float movingUntil,seen;
    Light beam;
    Quaternion target;
    bool lit,walking;
    public void SetBeam(bool on, Quaternion rotation){
        if(!on){lit=false;return;}
        if(!beam){
            GameObject go=new GameObject("Teammate beam");
            go.transform.SetParent(transform,false);
            beam=go.AddComponent<Light>(); beam.type=LightType.Spot;
            beam.shadows=LightShadows.None; beam.intensity=1.15f;beam.range=27;beam.spotAngle=47;
            beam.renderMode=LightRenderMode.ForcePixel;beam.enabled=false;
            go.transform.rotation=rotation;
        }
        lit=on;target=rotation;seen=Time.realtimeSinceStartup;
    }
    void Start(){
        old=transform.position;
        foreach(var anim in GetComponentsInChildren<Animation>(true)){
            foreach(AnimationState x in anim){
                string id=x.name.ToLowerInvariant();
                if(id.Contains("walk")||id=="take 001"||anim.clip==x.clip&&anim.GetClipCount()==1){
                    walk=anim;clip=x.name;
                    if(id.Contains("walk"))break;
                }
            }
            if(walk)break;
        }
        if(walk){
            walk.playAutomatically=false; walk[clip].wrapMode=WrapMode.Loop;StopWalk();
            Debug.Log("Motion clip "+clip+" on "+name);
        }
    }
    void StopWalk(){
        walk.Play(clip);walk[clip].time=0;walk.Sample();walk.Stop(clip);walking=false;
    }
    void LateUpdate(){
        if(beam){
            beam.enabled=lit && Player.ShowBeams && Time.realtimeSinceStartup-seen<1.6f;
            if(beam.enabled){
                var b=beam.transform;b.rotation=Quaternion.Slerp(b.rotation,target,1-Mathf.Exp(-22*Time.deltaTime));
                b.position=transform.position+Vector3.up*.55f+transform.right*.24f+b.forward*.42f;
            }
        }
        Vector3 delta=transform.position-old;old=transform.position;delta.y=0;
        if(!walk||Time.deltaTime<=0)return;
        float d=delta.sqrMagnitude;
        if(d>Time.deltaTime*Time.deltaTime*.045f&&d<4f)movingUntil=Time.time+.09f;
        if(Time.time<movingUntil){
            if(!walking||!walk.IsPlaying(clip))walk.Play(clip);
            walking=true;
        }else if(walking||walk.IsPlaying(clip))StopWalk();
    }
}
