using UnityEngine;
using UnityEngine.Rendering;

// PS3 terrain shaders cannot compile the fog variants. Blend a single
// depth-tested mesh instead. The camera depth buffer stays on the GPU.
[RequireComponent(typeof(Camera))]
public sealed class SL1Mist : MonoBehaviour {
    int Layers {get{return ConsoleMenu.Optimized?10:16;}}
    Mesh mesh;
    Material material;
    MeshRenderer drawer;
    Camera view;
    GameObject sheets;
    float density;
    Color tint;
    void Awake(){
        view=GetComponent<Camera>();
        string level=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool dusk=level.Contains("Dusk");
        bool day=level.Contains("Day")||level.Contains("Morning");
        density=dusk?.05f:.04f;
        tint=RenderSettings.fogColor;
        if(!RenderSettings.fog||tint.maxColorComponent<.01f){
            tint=day?new Color(.83f,.83f,.83f):dusk?new Color(.164f,.131f,.062f):Color.black;
        }
        RenderSettings.fog=true;
        RenderSettings.fogColor=tint;
        RenderSettings.fogDensity=density;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
#if !UNITY_PS3 || UNITY_EDITOR
        // PC terrain and opaque objects already support native scene fog.
        return;
#else
        var shader=Resources.Load<Shader>("SL1Mist");
        if(!shader||!shader.isSupported){Debug.LogError("Missing mist shader");enabled=false;return;}
        material=new Material(shader);
        material.SetColor("_Mist",tint);
        sheets=new GameObject("Niebla");
        sheets.transform.SetParent(transform,false);
        sheets.layer=0;
        var vertices=new Vector3[Layers*4];
        var colors=new Color[Layers*4];
        var triangles=new int[Layers*6];
        // Midpoints of equal-opacity intervals for F(d)=1-exp(-(density*d)^2).
        for(int i=0;i<Layers;i++){
            int v=i*4,t=i*6;
            float d=Mathf.Sqrt(-Mathf.Log(1f-(i+.5f)/Layers))/density;
            vertices[v]=new Vector3(-1,-1,d);vertices[v+1]=new Vector3(-1,1,d);
            vertices[v+2]=new Vector3(1,1,d);vertices[v+3]=new Vector3(1,-1,d);
            for(int j=0;j<4;j++)colors[v+j]=new Color(1,1,1,1f/(Layers-i));
            triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;
            triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
        }
        mesh=new Mesh();mesh.name="Distancia de niebla";
        mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;
        mesh.bounds=new Bounds(Vector3.forward*24f,new Vector3(300,300,55));
        sheets.AddComponent<MeshFilter>().sharedMesh=mesh;
        drawer=sheets.AddComponent<MeshRenderer>();
        drawer.shadowCastingMode=ShadowCastingMode.Off;drawer.receiveShadows=false;
        drawer.sharedMaterial=material;
#endif
    }
    void OnPreCull(){
        if(!RenderSettings.fog)RenderSettings.fog=true;
        if(!drawer)return;
        drawer.enabled=RenderSettings.fog;
        float half=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
        Vector3 u=transform.InverseTransformDirection(Vector3.up);
        material.SetVector("_Elevation",new Vector4(u.x*view.aspect*half,u.y*half,u.z,0));
    }
    void OnDisable(){if(drawer)drawer.enabled=false;}
    void OnDestroy(){
        if(sheets)Destroy(sheets);
        if(material)Destroy(material);
        if(mesh)Destroy(mesh);
    }
}