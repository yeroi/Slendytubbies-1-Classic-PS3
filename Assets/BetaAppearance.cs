using UnityEngine;
using System.Collections.Generic;
public sealed class BetaAppearance: MonoBehaviour {
    string alias;
    int last=-1;
    GameObject hat;
    Renderer originalHat,faceMesh;
    Transform headBone;
    bool useOriginal,visible=true;
    GUIStyle font;
    bool preview;
    readonly List<Material> created=new List<Material>();
    readonly Dictionary<Renderer,Material[]> original=new Dictionary<Renderer,Material[]>();
    Material Mat(Color color,Texture tex,bool face){
        Shader shader=face?Resources.Load<Shader>("Perfil/Face"):null;
        if(!shader||!shader.isSupported)shader=Shader.Find("Legacy Shaders/Diffuse");
        if(!shader)shader=Shader.Find("Diffuse");
        Material mat=new Material(shader);created.Add(mat);
        if(face&&mat.HasProperty("_Hood"))mat.SetColor("_Hood",color);
        else mat.color=face?Color.white:color;
        if(face){
            float exposure=preview?.93f:.74f;
            if(mat.HasProperty("_Exposure"))mat.SetFloat("_Exposure",exposure);
            else if(mat.HasProperty("_Color"))mat.color=new Color(exposure,exposure,exposure,1);
        }
        if(tex)mat.mainTexture=tex;
        return mat;
    }
    void Release(){
        if(hat){hat.SetActive(false);Destroy(hat);}
        foreach(var m in created)if(m)Destroy(m);
        created.Clear();
    }
    void OnDestroy(){Release();}
    public void ShowHat(bool show){
        visible=show;
        if(originalHat)originalHat.enabled=useOriginal&&show;
        if(hat&&hat.activeSelf!=show)hat.SetActive(show);
    }
    Transform Part(PrimitiveType type,Vector3 pos,Vector3 scale,Material material){
        var go=GameObject.CreatePrimitive(type);
        var col=go.GetComponent<Collider>();if(col){col.enabled=false;Destroy(col);}
        go.transform.SetParent(hat.transform,false);go.transform.localPosition=pos;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material;go.layer=hat.layer;return go.transform;
    }
    void Segment(Vector3 a,Vector3 b,Material fabric){
        Vector3 axis=b-a;
        var link=Part(PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(.024f,axis.magnitude*.5f,.024f),fabric);
        link.localRotation=Quaternion.FromToRotation(Vector3.up,axis);
    }
    void Antenna(int shape,Material fabric){
        var points=new List<Vector3>();
        points.Add(new Vector3(0,-.038f,0));
        if(shape==5){
            points.Add(new Vector3(0,.044f,0));points.Add(new Vector3(-.085f,.169f,0));
            points.Add(new Vector3(.085f,.169f,0));points.Add(points[1]);
        }else if(shape==6)points.Add(new Vector3(-.022f,.186f,0));
        else if(shape==7){
            points.Add(new Vector3(0,.043f,0));
            for(int i=0;i<=12;i++){
                float angle=-Mathf.PI*.5f+i*.41f;
                float r=.074f-i*.0034f;
                points.Add(new Vector3(r*Mathf.Cos(angle),.130f+r*Mathf.Sin(angle),0));
            }
        }else{
            for(int i=0;i<=16;i++){
                float angle=i*Mathf.PI/8;
                points.Add(new Vector3(.066f*Mathf.Sin(angle),.116f-.066f*Mathf.Cos(angle),0));
            }
        }
        for(int i=1;i<points.Count;i++){
            Segment(points[i-1],points[i],fabric);
            Part(PrimitiveType.Sphere,points[i],Vector3.one*.024f,fabric);
        }
    }
    public void Configure(int code,string display,bool demo){
        alias=display;preview=demo;
        if(last==code)return;
        last=code;int[] s=BetaSkin.Decode(code);
        Transform rig=transform.Find("multiplayertubby");if(!rig)return;
        if(!headBone)foreach(var joint in rig.GetComponentsInChildren<Transform>(true))
            if(joint.name=="Bip001 Head"){headBone=joint;break;}
        if(original.Count==0)foreach(var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))original[r]=r.sharedMaterials;
        Release();
        var body=Mat(BetaSkin.Palette[s[0]],null,false);
        var head=Mat(BetaSkin.Palette[s[1]],null,false);
        var face=Mat(BetaSkin.Palette[s[1]],Resources.Load<Texture2D>("Perfil/"+new string[]{"face_3","face_0","face_2","face2"}[s[5]]),true);
        
        var screen=Mat(BetaSkin.Palette[s[2]],s[6]==0?null:Resources.Load<Texture2D>("Perfil/"+(s[6]==1?"TV_0":"TV_2")),false);
        foreach(var pair in original){
            var r=pair.Key;if(!r)continue;
            if(r.name=="headmesh")faceMesh=r;
            if(r.name=="Cylinder002"){
                originalHat=r;
                useOriginal=s[3]==0;
                r.sharedMaterials=pair.Value;
                if(useOriginal && s[4]!=7 && pair.Value.Length>0 && pair.Value[0]){
                    var dyed=new Material(pair.Value[0]);created.Add(dyed);
                    dyed.color=BetaSkin.Palette[s[4]];
                    r.sharedMaterial=dyed;
                }
                r.enabled=visible&&useOriginal;
                continue;
            }
            var materials=(Material[])pair.Value.Clone();
            for(int i=0;i<materials.Length;i++){
                string name=materials[i]?materials[i].name:"";
                if(name.EndsWith("#38"))materials[i]=face;
                else if(name.EndsWith("#37")){
                    Material ear=new Material(materials[i]);created.Add(ear);
                    if(ear.HasProperty("_Color"))ear.color=Color.Lerp(Color.white,BetaSkin.Palette[s[1]],.65f);
                    materials[i]=ear;
                }
                else if(name.EndsWith("#40"))materials[i]=screen;
                else if(name.EndsWith("#39"))materials[i]=r.name=="headmesh"?head:body;
            }
            r.sharedMaterials=materials;
        }
        if(s[3]>=1&&s[3]!=4){
            hat=new GameObject("Accesorio");hat.SetActive(visible);hat.layer=preview?29:30;
            hat.transform.SetParent(rig,false);hat.transform.localPosition=new Vector3(-.011f,.827f,.067f);
            foreach(var joint in rig.GetComponentsInChildren<Transform>(true))
                if(joint.name=="Bip001 Head"){hat.transform.SetParent(joint,true);break;}
            var cloth=Mat(BetaSkin.Palette[s[4]],null,false);
            if(s[3]>=5){Antenna(s[3],cloth);return;}
            var trim=Mat(new Color(.105f,.07f,.09f),null,false);
            if(s[3]==1){
                Part(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.255f,.008f,.24f),cloth);
                Part(PrimitiveType.Cylinder,new Vector3(0,.068f,0),new Vector3(.175f,.066f,.17f),cloth);
                Part(PrimitiveType.Cylinder,new Vector3(0,.03f,0),new Vector3(.18f,.014f,.176f),trim);
            }else if(s[3]==2){
                Part(PrimitiveType.Sphere,Vector3.zero,new Vector3(.216f,.141f,.215f),cloth);
                Part(PrimitiveType.Cylinder,new Vector3(0,-.013f,.083f),new Vector3(.204f,.008f,.19f),cloth);
            }else{
                Part(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.228f,.029f,.217f),cloth);
                for(int i=0;i<6;i++)Part(PrimitiveType.Sphere,new Vector3(Mathf.Sin(i*1.0472f)*.093f,.043f,Mathf.Cos(i*1.0472f)*.093f),new Vector3(.043f,.068f,.043f),cloth);
            }
        }
    }
    void OnGUI(){
        if(preview||string.IsNullOrEmpty(alias)||ConsolePad.Blocked||Event.current.type!=EventType.Repaint)return;
        Camera c=Player.View;if(!c||!c.enabled)return;
        Vector3 p=headBone?headBone.position:transform.position+Vector3.up*1.30f;
        if(faceMesh && faceMesh.enabled){
            Bounds b=faceMesh.bounds;
            if(b.size.y>.05f&&b.size.y<1.6f){p=b.center;p.y=b.max.y;}
            else if(headBone)p.y+=.32f;
        }else if(headBone)p.y+=.32f;
        if(originalHat && originalHat.enabled)p.y=Mathf.Max(p.y,originalHat.bounds.max.y);
        if(hat && hat.activeInHierarchy)p.y=Mathf.Max(p.y,hat.transform.position.y+.38f);
        Vector3 screen=c.WorldToScreenPoint(p);
        int range=ConsoleMenu.NameRange;
        if(screen.z<.3f||(range>0&&(transform.position-c.transform.position).sqrMagnitude>range*range)||Physics.Linecast(c.transform.position,p,1,QueryTriggerInteraction.Ignore))return;
        if(font==null){font=new GUIStyle(GUI.skin.label);font.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");font.alignment=TextAnchor.MiddleCenter;font.richText=false;}
        font.fontSize=Mathf.RoundToInt(Mathf.Clamp(Screen.height/30f,18,42));
        float height=font.fontSize*1.35f;
        Rect r=new Rect(Mathf.Round(screen.x)-169,Mathf.Round(Screen.height-screen.y-height-5),340,height);
        font.normal.textColor=Color.black;GUI.Label(r,alias,font);r.y-=2;r.x-=1;
        font.normal.textColor=Color.white;GUI.Label(r,alias,font);
    }
}


