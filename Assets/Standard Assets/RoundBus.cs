using UnityEngine;
public static class RoundBus {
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
