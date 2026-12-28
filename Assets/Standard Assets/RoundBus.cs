using UnityEngine;
public static class RoundBus {
    // Sight drives the scare effect. A catch requires an uninterrupted close approach.
    public static bool InReach(Vector3 delta){
        return Mathf.Abs(delta.y)<=1.5f && delta.x*delta.x+delta.z*delta.z<=1.35f*1.35f;
    }
    public static bool CanReach(Transform enemy,Transform player){
        if(!enemy||!player||player.root==enemy.root||!InReach(player.position-enemy.position))return false;
        Vector3 height=Vector3.up*.45f;
        RaycastHit hit;
        if(!Physics.Linecast(enemy.position+height,player.position+height,out hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        return hit.transform.root==player.root;
    }
    public static System.Action<GameObject> Collect,Lan;
    public static bool LocalSession {get{return Lan!=null;}}
    public static void LocalPickup(GameObject item){if(Lan!=null)Lan(item);}
    public static System.Action Defeat;
    public static bool Active {get{return Collect!=null;}}
    public static void Pickup(GameObject obj){if(Collect!=null)Collect(obj);}
    public static void Lose(){if(Defeat!=null)Defeat();}
    public static System.Action<Transform> Caught;
    static readonly System.Collections.Generic.Dictionary<Transform,float> safe=new System.Collections.Generic.Dictionary<Transform,float>();
    public static void ResetSafe(){safe.Clear();}
    public static void CatchPlayer(Transform target){
        if(!target)return;
        float until;
        if(safe.TryGetValue(target,out until)&&Time.time<until)return;
        if(safe.Count>64)safe.Clear();
        safe[target]=Time.time+6;
        if(Active){if(Caught!=null)Caught(target);}
        else if(Network.isServer)target.SendMessage("CaughtHere",SendMessageOptions.DontRequireReceiver);
    }
    public static Transform Nearest(Vector3 pos){
        Transform result=null;float best=float.MaxValue;
        foreach(GameObject go in GameObject.FindGameObjectsWithTag("Player")){
            var tr=go.transform.root; float until; if(safe.TryGetValue(tr,out until)&&Time.time<until)continue;
            float distance=(tr.position-pos).sqrMagnitude;
            if(distance<best){best=distance;result=tr;}
        }
        return result;
    }
}
