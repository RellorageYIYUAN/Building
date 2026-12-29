using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
namespace Workshop.BArt
{
    public static partial class R2Studio
    {
        public static void Build()
        {
            Prepare();Gate(false);
            var cam=Studio();
            var gate=Spawn(Door);
            GateTest(gate);
            GateViews(cam,gate,"Gate");
            GatePlan(cam,gate);
            Object.DestroyImmediate(gate.gameObject);
            foreach(string id in new[]{"MarkerNeutral","BadgeLocked","SealPassed"}) Texture(Icons+id+".png",true);
            Thumb(cam,"Frame",-25,32);Thumb(cam,"Base",-26,28);Thumb(cam,"Pillar",-13,12);
            Thumb(cam,"Bracket",-23,28);Thumb(cam,"Roof",-24,19);Thumb(cam,"Ridge",-12,10);
            LampMask();LanternShots(cam);AssetDatabase.SaveAssets();
            Debug.Log("[B2] Formal assets PASS");
        }
    }
}
