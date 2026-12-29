using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Workshop.Assembly;
using Workshop.Round2;
using Workshop.Integration.Editor;
using Obj=UnityEngine.Object;
public static class VerifyFinal
{
 static void Verify(bool condition,string why)
 {
    if (!condition) throw new InvalidOperationException("[Final] "+why);
 }
 static void CheckScene(Scene s)
 {
    var roots=s.GetRootGameObjects();
    int broken=roots.Sum(root=>root.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
    Verify(broken==0,s.name+" missing="+broken);
    Debug.Log($"[Unified] {s.name} roots={roots.Length} missing_scripts={broken}");
 }
 static void CheckPanel(Transform panel)
 {
    var all=panel.GetComponentsInChildren<Transform>(true);
    const string art="Assets/Workshop/Art/UI/Round2/";
    foreach(var key in new[]{"Base","Pillar","Frame","Bracket","Roof","Ridge"})
    {
       var cell=all.Single(t=>t.name=="CodexCell_"+key);
       Image thumb=cell.Find("Thumb").GetComponent<Image>();
       Image padlock=cell.Find("Lock").GetComponent<Image>();
       Verify(thumb.sprite && AssetDatabase.GetAssetPath(thumb.sprite)==art+"Codex_"+key+".png" && !thumb.raycastTarget,"thumb "+key);
       Verify(padlock.sprite && AssetDatabase.GetAssetPath(padlock.sprite)==art+"BadgeLocked.png" && !padlock.raycastTarget,"lock "+key);
    }
    var seal=all.Single(t=>t.name=="Seal").GetComponent<Image>();
    Verify(seal.sprite && AssetDatabase.GetAssetPath(seal.sprite)==art+"SealPassed.png" && !seal.raycastTarget,"seal");
    var buttons=panel.GetComponentsInChildren<Button>(true).Where(x=>x.transition==Selectable.Transition.SpriteSwap).ToArray();
    Verify(buttons.Length>0,"missing buttons");
    foreach(var b in buttons) Verify(b.spriteState.disabledSprite && b.spriteState.disabledSprite!=b.image.sprite,"disabled art "+b.name);
    var preview=all.Single(t=>t.name=="RacePreviewPage");
    var labels=string.Join(" ",preview.GetComponentsInChildren<Text>(true).Select(x=>x.text));
    Verify(!labels.Contains("计时钟从首件开始") && labels.Contains("看样结束即开始计时"),"race preview: "+labels);
    Debug.Log($"[Unified] PANEL_PASS {panel.name} Codex=6 lock=6 seal=1 disabled={buttons.Length} raceText=ok");
 }
 public static void CheckSaved()
 {
    try
    {
       var main=EditorSceneManager.OpenScene(WorkshopGenerator.Path,OpenSceneMode.Single);
       CheckScene(main);
       WorkshopGenerator.ValidateScene(main);
       R2WorldBuilder.Validate(main,false);
       var root=WorkshopGenerator.Root(main,"WorkshopExtensions");
       var flow=root.GetComponentsInChildren<R2Flow>(true).Single();
       CheckPanel(flow.transform);
       Verify(Obj.FindObjectsByType<BuildManager>(FindObjectsInactive.Include).Length==1,"manager count");
       Verify(Obj.FindObjectsByType<BuildPiece>(FindObjectsInactive.Include).Length==9,"piece count");
       Verify(Obj.FindObjectsByType<BuildSocket>(FindObjectsInactive.Include).Length==9,"socket count");
       Verify(Obj.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length==1,"camera count");
       Verify(Obj.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length==1,"event system count");
       Verify(!main.GetRootGameObjects().Any(r=>r.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>c.GetType().Name is "R2MockWorld" or "R2OfflineConsole" or "R2TestPanel")),"mock in production");
       Debug.Log("[Unified] MAIN_PASS managers=1 pieces=9 sockets=9 cameras=1 events=1 mock=0");
       foreach(var name in new[]{"RulesTest","R2RulesTest","R2WorldTest","R2ArtPreview"})
       {
          var path="Assets/Workshop/Scenes/"+name+".unity";
          if (!System.IO.File.Exists(path)) {Debug.Log("[Unified] unavailable "+name);continue;}
          var opened=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
          CheckScene(opened);
          if(name=="R2RulesTest")CheckPanel(Obj.FindObjectsByType<R2Flow>(FindObjectsInactive.Include).Single().transform);
       }
       Debug.Log("[Unified] BINDINGS_PASS");
       EditorApplication.Exit(0);
    }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}
