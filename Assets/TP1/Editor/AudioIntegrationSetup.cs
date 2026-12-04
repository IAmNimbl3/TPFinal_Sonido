using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace TP1.Editor {
 public static class AudioIntegrationSetup {
  [MenuItem("TP1/Configurar Wwise")]
  public static void Configure() {
   var settings=AkWwiseEditorSettings.Instance;
   settings.WwiseProjectPath="F:/Sonido/TP1-Sonido/TP1.wproj";
   settings.WwiseInstallationPathWindows="C:/Audiokinetic/Wwise_2024.1.17.9170/Authoring/x64/Release/bin/Wwise.exe";
   settings.SoundbankPath="Wwise";
   settings.GeneratedSoundbanksPath="F:/Sonido/TP1-Sonido/GeneratedSoundBanks";
   settings.LoadSoundEngineInEditMode=false;
   settings.CopySoundBanksAsPreBuildStep=false;
   settings.SaveSettings();
   var init=AkWwiseInitializationSettings.Instance;
   init.UserSettings.m_BasePath="Wwise";
   init.AdvancedSettings.m_SuspendAudioDuringFocusLoss=false;
   init.AdvancedSettings.m_RenderDuringFocusLoss=true;
   EditorUtility.SetDirty(init);
   foreach(var pi in PluginImporter.GetAllImporters()) {
    if(!pi.assetPath.StartsWith("Assets/Wwise/")||!pi.assetPath.EndsWith(".dll"))continue;
    bool active=pi.assetPath.Contains("/Windows/x86_64/Profile/")||pi.assetPath.Contains("/Windows/x86_64/DSP/");
    pi.SetCompatibleWithAnyPlatform(false);pi.SetCompatibleWithEditor(active);
    pi.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64,active);
    if(active){pi.SetEditorData("CPU","x86_64");pi.SetEditorData("OS","Windows");pi.SetPlatformData(BuildTarget.StandaloneWindows64,"CPU","x86_64");}
    pi.SaveAndReimport();
   }
   var initializer=Object.FindFirstObjectByType<AkInitializer>();
   if(!initializer)initializer=new GameObject("WwiseGlobal").AddComponent<AkInitializer>();
   initializer.InitializationSettings=init;
   var camera=Camera.main;
   if(!camera.GetComponent<AkGameObj>())camera.gameObject.AddComponent<AkGameObj>();
   if(!camera.GetComponent<AkAudioListener>())camera.gameObject.AddComponent<AkAudioListener>();
   var explorer=Object.FindFirstObjectByType<ForestExplorer>();
   if(!explorer.GetComponent<AkGameObj>())explorer.gameObject.AddComponent<AkGameObj>();
   AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
  }
 }
}
