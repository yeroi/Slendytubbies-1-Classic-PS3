using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class TerrainToMesh
{
    const string Folder = "Assets/ConvertedTerrains";
    const int Chunks = 8, Resolution = 32, TextureSize = 1024;
    static void Save(Object obj, string name) {
        AssetDatabase.CreateAsset(obj, AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + name + ".asset"));
    }
    [MenuItem("Tools/Convert ALL Terrains")]
    static void ConvertAll() {
        if (!EditorUtility.DisplayDialog("Terrain converter", "All enabled build scenes will be modified. Make a backup first!", "Convert", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "ConvertedTerrains");
        string original = SceneManager.GetActiveScene().path;
        int count = 0;
        try {
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes) {
                if (!entry.enabled) continue;
                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Terrain t in root.GetComponentsInChildren<Terrain>(true)) { ConvertTerrain(t); count++; }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Cannot save " + entry.path);
            }
            Debug.Log("Terrenos convertidos: " + count);
        } finally {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
        }
    }
    static GameObject Child(Transform parent, string name) {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        return go;
    }
    static Material MakeMaterial(string shaderName, Texture2D texture) {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new System.Exception("Missing shader: " + shaderName);
        Material mat = new Material(shader);
        mat.mainTexture = texture;
        return mat;
    }
    static void ConvertTerrain(Terrain t) {
        TerrainData d = t.terrainData;
        if (d == null) throw new System.Exception("Missing TerrainData: " + t.name);
        EditorUtility.DisplayProgressBar("Terrain converter", t.name, 0.1f);
        Material mat = MakeMaterial("Legacy Shaders/Diffuse", BakeTexture(d));
        Save(mat, "TerrainMaterial");
        GameObject root = Child(t.transform, "ConvertedTerrain");
        root.SetActive(false);
        try {
            for (int z=0; z<Chunks; z++) for (int x=0; x<Chunks; x++) {
                int r=Resolution;
                Vector3[] verts=new Vector3[(r+1)*(r+1)], normals=new Vector3[verts.Length];
                Vector2[] uv=new Vector2[verts.Length]; int[] tris=new int[r*r*6];
                for(int j=0;j<=r;j++) for(int i=0;i<=r;i++) {
                    float u=(x+(float)i/r)/Chunks, v=(z+(float)j/r)/Chunks; int k=j*(r+1)+i;
                    verts[k]=new Vector3(u*d.size.x,d.GetInterpolatedHeight(u,v),v*d.size.z);
                    normals[k]=d.GetInterpolatedNormal(u,v); uv[k]=new Vector2(u,v);
                }
                int n=0;
                for(int j=0;j<r;j++) for(int i=0;i<r;i++) {
                    int a=j*(r+1)+i,b=a+r+1;
                    tris[n++]=a;tris[n++]=b;tris[n++]=a+1;tris[n++]=a+1;tris[n++]=b;tris[n++]=b+1;
                }
                Mesh mesh=new Mesh(); mesh.vertices=verts;mesh.normals=normals;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateBounds();
                Save(mesh,"GroundMesh");
                GameObject go=Child(root.transform,"Ground_"+x+"_"+z);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                TerrainCollider old=t.GetComponent<TerrainCollider>();
                if(old!=null) { MeshCollider c=go.AddComponent<MeshCollider>();c.sharedMesh=mesh;c.sharedMaterial=old.sharedMaterial;c.enabled=old.enabled; }
                go.isStatic=t.gameObject.isStatic;
            }
            ConvertTrees(d,root.transform);
            ConvertGrass(d,root.transform);
        } catch { Object.DestroyImmediate(root); throw; }
        TerrainCollider collider=t.GetComponent<TerrainCollider>();
        if(collider!=null) Object.DestroyImmediate(collider);
        Object.DestroyImmediate(t);
        root.SetActive(true);
    }
    static Texture2D ReadTexture(Texture2D source) {
        RenderTexture rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32);
        RenderTexture previous=RenderTexture.active;
        try {
            Graphics.Blit(source,rt);RenderTexture.active=rt;
            Texture2D copy=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            copy.ReadPixels(new Rect(0,0,source.width,source.height),0,0);copy.Apply();return copy;
        } finally { RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt); }
    }
    static Texture2D BakeTexture(TerrainData d) {
        SplatPrototype[] layers=d.splatPrototypes;
        if(layers.Length==0) return null;
        float[,,] alpha=d.GetAlphamaps(0,0,d.alphamapWidth,d.alphamapHeight);
        Texture2D[] copies=new Texture2D[layers.Length];
        try {
            for(int i=0;i<layers.Length;i++) if(layers[i].texture!=null) copies[i]=ReadTexture(layers[i].texture);
            Texture2D result=new Texture2D(TextureSize,TextureSize,TextureFormat.RGB24,true);
            Color[] pixels=new Color[TextureSize*TextureSize];
            for(int y=0;y<TextureSize;y++) for(int x=0;x<TextureSize;x++) {
                float u=(x+0.5f)/TextureSize,v=(y+0.5f)/TextureSize;
                int ax=Mathf.RoundToInt(u*(d.alphamapWidth-1)),ay=Mathf.RoundToInt(v*(d.alphamapHeight-1));
                Color c=Color.black;
                for(int i=0;i<layers.Length;i++) {
                    if(copies[i]==null) continue;
                    float tx=Mathf.Repeat((u*d.size.x+layers[i].tileOffset.x)/Mathf.Max(.001f,layers[i].tileSize.x),1);
                    float ty=Mathf.Repeat((v*d.size.z+layers[i].tileOffset.y)/Mathf.Max(.001f,layers[i].tileSize.y),1);
                    c+=copies[i].GetPixelBilinear(tx,ty)*alpha[ay,ax,i];
                }
                c.a=1;pixels[y*TextureSize+x]=c;
            }
            result.SetPixels(pixels);result.wrapMode=TextureWrapMode.Clamp;result.Apply();Save(result,"GroundTexture");return result;
        } finally { foreach(Texture2D copy in copies) if(copy!=null) Object.DestroyImmediate(copy); }
    }
    static void ConvertTrees(TerrainData d, Transform parent) {
        Transform root=Child(parent,"Trees").transform;
        foreach(TreeInstance tree in d.treeInstances) {
            if(tree.prototypeIndex<0 || tree.prototypeIndex>=d.treePrototypes.Length) continue;
            GameObject prefab=d.treePrototypes[tree.prototypeIndex].prefab;
            if(prefab==null) continue;
            GameObject go=Object.Instantiate(prefab) as GameObject;
            go.transform.SetParent(root,false);go.transform.localPosition=Vector3.Scale(tree.position,d.size);
            go.transform.localRotation=Quaternion.Euler(0,tree.rotation*Mathf.Rad2Deg,0);
            go.transform.localScale=Vector3.Scale(prefab.transform.localScale,new Vector3(tree.widthScale,tree.heightScale,tree.widthScale));
        }
    }
    static void ConvertGrass(TerrainData d, Transform parent) {
        Transform root=Child(parent,"Grass").transform;
        System.Random random=new System.Random(12345);
        int width=d.detailWidth,height=d.detailHeight;
        if(width==0 || height==0) return;
        for(int layer=0;layer<d.detailPrototypes.Length;layer++) {
            DetailPrototype detail=d.detailPrototypes[layer];
            int[,] density=d.GetDetailLayer(0,0,width,height,layer);
            Material mat=null;
            if(detail.prototypeTexture!=null) { mat=MakeMaterial("Legacy Shaders/Transparent/Cutout/Diffuse",detail.prototypeTexture);mat.SetFloat("_Cutoff",.4f);Save(mat,"GrassMaterial"); }
            for(int cz=0;cz<height;cz+=32) for(int cx=0;cx<width;cx+=32) {
                List<Vector3> verts=new List<Vector3>();List<Vector2> uv=new List<Vector2>();List<int> tris=new List<int>();
                for(int z=cz;z<Mathf.Min(cz+32,height);z++) for(int x=cx;x<Mathf.Min(cx+32,width);x++) {
                    if(density[z,x]==0) continue;
                    float u=(x+(float)random.NextDouble())/width,v=(z+(float)random.NextDouble())/height;
                    Vector3 pos=new Vector3(u*d.size.x,d.GetInterpolatedHeight(u,v),v*d.size.z);
                    float w=Mathf.Lerp(detail.minWidth,detail.maxWidth,(float)random.NextDouble()),h=Mathf.Lerp(detail.minHeight,detail.maxHeight,(float)random.NextDouble());
                    float angle=(float)random.NextDouble()*Mathf.PI*2;
                    if(detail.usePrototypeMesh && detail.prototype!=null) {
                        GameObject go=Object.Instantiate(detail.prototype) as GameObject;go.transform.SetParent(root,false);go.transform.localPosition=pos;go.transform.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);go.transform.localScale=Vector3.Scale(detail.prototype.transform.localScale,new Vector3(w,h,w));continue;
                    }
                    if(mat==null) continue;
                    for(int plane=0;plane<2;plane++) {
                        float a=angle+plane*Mathf.PI*.5f;Vector3 side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*w*.5f;
                        for(int face=0;face<2;face++) {
                            int k=verts.Count;verts.Add(pos-side);verts.Add(pos+side);verts.Add(pos-side+Vector3.up*h);verts.Add(pos+side+Vector3.up*h);
                            uv.Add(new Vector2(0,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(0,1));uv.Add(new Vector2(1,1));
                            if(face==0) tris.AddRange(new int[]{k,k+2,k+1,k+1,k+2,k+3});else tris.AddRange(new int[]{k+1,k+2,k,k+3,k+2,k+1});
                        }
                    }
                }
                if(verts.Count==0) continue;
                Mesh mesh=new Mesh();mesh.vertices=verts.ToArray();mesh.uv=uv.ToArray();mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh,"GrassMesh");
                GameObject chunk=Child(root,"Grass_"+layer+"_"+cx+"_"+cz);chunk.AddComponent<MeshFilter>().sharedMesh=mesh;chunk.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }
    }
}
