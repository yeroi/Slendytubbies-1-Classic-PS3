using UnityEngine;
using System.Collections.Generic;

public static class BetaSkin {
    public static readonly string[] Names={"Purple","Green","Yellow","Red","Blue","Orange","Pink","White","Black","Sky","Lime","Gray","Teal","Brown","Gold","Maroon"};
    public static readonly Color32[] Palette={
     new Color32(103,54,149,255),new Color32(39,155,69,255),new Color32(248,210,47,255),new Color32(213,52,40,255),
     new Color32(60,92,198,255),new Color32(241,132,34,255),new Color32(239,131,176,255),new Color32(247,245,237,255),
     new Color32(39,38,43,255),new Color32(92,195,244,255),new Color32(145,199,62,255),new Color32(150,145,145,255),
     new Color32(28,154,144,255),new Color32(135,91,58,255),new Color32(203,148,27,255),new Color32(127,34,46,255)};
    public static readonly string[] Hats={"Guardian","Top hat","Cap","Crown","None","Triangle","Straight","Curl","Ring"};
    public static readonly string[] Faces={"Normal","Laa Laa","Po","Tinky"};
    public static readonly string[] Screens={"Normal","Static","Broken"};
    public static readonly string[] Sets={"Classic","Green","Sky blue","Dark","Custom"};
    public static readonly int[] Limits={16,16,16,4,16,4,3,5};
    public static int[] values={7,7,11,0,7,0,0,0};
    static readonly int[][] defaults={new int[]{7,7,11,0,7,0,0,0},new int[]{1,1,2,1,3,0,0,1},new int[]{9,9,7,1,2,0,0,2},new int[]{8,0,3,3,14,3,2,3}};
    // Keep the four existing network IDs and all saved outfits stable.
    const int WithoutHat=15728640;
    const int VariantSize=3932160;
    public const int CodeLimit=WithoutHat+5*VariantSize;
    static readonly int[] purple={0,0,11,5,0,3,0,4};
    static bool IsPurple(){
        for(int i=0;i<7;i++)if(values[i]!=purple[i])return false;
        return true;
    }
    public static int Code{
        get{
            bool bare=values[3]>=4;
            int n=0;
            for(int i=7;i>=0;i--)if(i!=3||!bare)n=n*Limits[i]+values[i];
            return bare?n+WithoutHat+(values[3]-4)*VariantSize:n;
        }
    }
    public static int[] Decode(int n){
        if(n<0||n>=CodeLimit)return (int[])defaults[0].Clone();
        bool bare=n>=WithoutHat;
        int accessory=0;
        if(bare){n-=WithoutHat;accessory=4+n/VariantSize;n%=VariantSize;}
        int[] parts=new int[8];for(int i=0;i<8;i++){
            if(i==3&&bare){parts[3]=accessory;continue;}
            parts[i]=n%Limits[i];n/=Limits[i];
        }
        return parts;
    }
    public static void Read(){
        int saved=PlayerPrefs.GetInt("BetaAppearance",Code);
        // Old classic preset used red for a hidden, unused accessory.
        values=Decode(saved==52087?117623:saved);
    }
    public static void Step(int row,int amount){
        int next=ConsolePad.Wrap(values[row]+amount,row==3?Hats.Length:Limits[row]);
        if(row==7){
            int preset=IsPurple()?4:values[7]==4?(amount>0?-1:0):values[7];
            next=ConsolePad.Wrap(preset+amount,5);
            values=(int[])(next==4?purple:defaults[next]).Clone();
        }else if(row==0 && next==0 && values[7]==0){
            values=(int[])purple.Clone();
        }else{values[row]=next;values[7]=4;}
    }
    public static void ChooseColor(int row,int color){
        if(row==0&&color==0&&values[7]==0){values=(int[])purple.Clone();return;}
        values[row]=color;values[7]=4;
    }
    public static string Value(int i){
        if(i==7&&IsPurple())return "Tinky Winky";
        return (i==3?Hats:i==5?Faces:i==6?Screens:i==7?Sets:Names)[values[i]];
    }
    public static GameObject CopyModel(GameObject prefab,bool monster,Transform parent){
        if(!prefab)return null;
        Transform src=prefab.transform.Find(monster?"Tinkywinky":"multiplayertubby");
        if(!src){
            Renderer r=prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(!r)return null;
            src=r.transform;while(src.parent&&src.parent!=prefab.transform)src=src.parent;
        }
        if(src==prefab.transform)return null;
        var copy=(GameObject)Object.Instantiate(src.gameObject);
        copy.name=src.name;copy.transform.SetParent(parent,false);copy.transform.localPosition=src.localPosition;
        copy.transform.localRotation=src.localRotation;copy.transform.localScale=src.localScale;
        foreach(Behaviour b in copy.GetComponentsInChildren<Behaviour>(true))if(!(b is Animation))b.enabled=false;
        foreach(Collider c in copy.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(Transform t in copy.GetComponentsInChildren<Transform>(true))t.tag="Untagged";
        foreach(Renderer r in copy.GetComponentsInChildren<Renderer>(true)){
            if(r is MeshRenderer || r is SkinnedMeshRenderer)r.enabled=true;
        }
        copy.SetActive(true);
        return copy;
    }
    public static void Apply(GameObject actor,int code,string name,bool preview){
        if(!actor)return;
        var b=actor.GetComponent<BetaAppearance>();
        if(!b)b=actor.AddComponent<BetaAppearance>();
        b.Configure(code,name,preview);
        if(!preview&&!actor.GetComponent<TeamVisuals>())actor.AddComponent<TeamVisuals>();
    }
}

