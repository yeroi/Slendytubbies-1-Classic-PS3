using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
public static class UnityPC{
 public static void Build(){
   PlayerSettings.bundleVersion="1.0.1";
   SL1TerrainBuild.ApplyTarget();
   var scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();
   string id=new DirectoryInfo(Directory.GetCurrentDirectory()).Name;
   if(scenes.Length!=(id=="Anniversary"?6:11))throw new System.Exception("Scenes missing");
   Debug.Log("SCENES "+string.Join(",",scenes));
   var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
   so.FindProperty("displayResolutionDialog").intValue=1;so.ApplyModifiedProperties();AssetDatabase.SaveAssets();
   PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
   PlayerSettings.defaultIsFullScreen=false;PlayerSettings.runInBackground=true;
   string path=Path.GetFullPath("../PCOnline/"+id+"/"+id+".exe");Directory.CreateDirectory(Path.GetDirectoryName(path));
   string err=BuildPipeline.BuildPlayer(scenes,path,BuildTarget.StandaloneWindows64,BuildOptions.None);
   if(!string.IsNullOrEmpty(err))throw new System.Exception(err);
   Debug.Log("PC PASS "+id);
 }
}
