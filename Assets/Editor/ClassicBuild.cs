using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ClassicBuild
{
    public static void PS3()
    {
 PlayerSettings.bundleVersion="1.0.2";
        VisualSound.Ensure();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.PS3)
            throw new InvalidOperationException("Selecciona PS3 antes de exportar.");
        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        if (scenes.Length != 11 || scenes[0] != "Assets/mainmeny.unity" || !scenes.All(File.Exists))
            throw new InvalidOperationException("Revisa las 11 escenas del Clasico y el menu inicial.");
        Debug.Log("CLASSIC SCENES " + string.Join(", ", scenes));
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        settings.FindProperty("ps3DLCConfigPath").stringValue = "DLCconfig.txt";
        settings.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        EditorUserBuildSettings.sceBuildSubtarget = SCEBuildSubtarget.HddTitle;
        EditorUserBuildSettings.development = false;
        SL1TerrainBuild.ApplyTarget();
        string output = Path.GetFullPath("../ExportOnline/SLTB00001");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string error = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.PS3, BuildOptions.None);
        if (!string.IsNullOrEmpty(error)) throw new Exception(error);
        Debug.Log("BUILD PASS PS3");
    }
}
