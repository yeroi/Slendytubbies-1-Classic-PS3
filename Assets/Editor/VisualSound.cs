using UnityEngine;
using UnityEditor;
using System.IO;
public static class VisualSound {
 public static void Ensure(){
   string p="Assets/PS3 Submission Package/SND0.AT3";
   var data=File.ReadAllBytes(p);
   if(data.Length<80 || System.BitConverter.ToUInt32(data,24)!=48000 || System.BitConverter.ToUInt16(data,22)!=2 || System.BitConverter.ToUInt16(data,20)!=65534)throw new System.Exception("Invalid XMB sound");
   var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
   so.FindProperty("ps3SoundPath").stringValue="SND0.AT3";so.ApplyModifiedProperties();AssetDatabase.SaveAssets();
   Debug.Log("XMB AUDIO "+data.Length+" "+so.FindProperty("ps3SoundPath").stringValue);
 }
}