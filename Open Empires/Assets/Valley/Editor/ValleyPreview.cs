using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class ValleyPreview
{
    static bool M03 => System.Environment.GetEnvironmentVariable("VALE_M03")=="1";
    static string ScenePath => M03?"Assets/Scenes/ValleyM03.unity": "Assets/Scenes/Valley.unity";

    static bool Lab => System.Environment.GetEnvironmentVariable("VALE_LAB")=="1";
    [MenuItem("OpenEmpires/Valley/Render pilot")]
    public static void Render()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup = EditorSceneManager.GetSceneManagerSetup();
        int previous = QualitySettings.GetQualityLevel();
        var originalTarget = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(1600, 900, 24);
        Texture2D shot = null;
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var pilot = Object.FindAnyObjectByType<ValleyPilot>();
            if (!pilot || !pilot.surface || !pilot.air || !pilot.water || !pilot.villager)
                throw new InvalidDataException("Valley scene has missing references.");

            if(M03 && !pilot.refined) throw new InvalidDataException("M03 is disabled");
            if(M03 && (pilot.crags==null || pilot.crags.Length==0))
            {
                pilot.crags=new Mesh[6];
                for(int i=0;i<6;i++)
                {
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Valley/M03/Gneiss{i}.obj");
                    pilot.crags[i]=model.GetComponentInChildren<MeshFilter>().sharedMesh;
                }
                EditorSceneManager.SaveScene(pilot.gameObject.scene);
            }
            if(Lab)
            {
                pilot.laboratory=true;
                EditorSceneManager.SaveScene(pilot.gameObject.scene,"Assets/Scenes/QuarryLab.unity",true);
            }
            QualitySettings.SetQualityLevel(0);
            var cam = pilot.Generate();
            var map = pilot.Map;
            var floor = pilot.GetComponentInChildren<MeshCollider>();
            if (!floor || floor.sharedMesh != floor.GetComponent<MeshFilter>().sharedMesh)
                throw new InvalidDataException("Terrain mesh and collision differ.");
            int river = 0, cliffs = 0;
            for (int i = 18; i < 78; i++)
            for (int j = 18; j < 78; j++)
            {
                var tile = map.Tiles[i, j];
                if (tile == OpenEmpires.TileType.River) river++;
                else if (tile == OpenEmpires.TileType.Cliff) cliffs++;
                else continue;
                if (map.IsWalkable(i, j) || map.IsBuildable(i, j))
                    throw new InvalidDataException($"Accessible hazard at {i},{j}");
            }
            if (river == 0 || cliffs == 0 || !map.IsWalkable(48, 48))
                throw new InvalidDataException("Check the channel, slope thresholds and village clearing.");
            Debug.Log($"Valley stats: {river} river and {cliffs} cliff cells checked");

            cam.targetTexture = rt;
            cam.Render();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 5; i++) cam.Render();
            RenderTexture.active = rt;
            shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            Debug.Log("Valley stats: 5 renders plus readback ms " + timer.ElapsedMilliseconds);
            Directory.CreateDirectory("../logs");
            File.WriteAllBytes("../logs/valley.png", shot.EncodeToPNG());
            if(Lab)
            {
                var names=new[]{"cliff","material","moss","grass","tree","bank"};
                var centers=new[]{new Vector3(-3,1,7),new Vector3(-2,0,3),new Vector3(1,2,7),new Vector3(-1,0,-6),new Vector3(-7,1,-4),new Vector3(5,0,-3)};
                for(int k=0;k<names.Length;k++)
                {
                    SaveShot(cam,shot,rt,"lab-"+names[k],k==4?3.7f:2.4f,centers[k]);
                    SaveShot(cam,shot,rt,"lab-"+names[k]+"-rts",11.4f,centers[k]);
                }
            }
            else if(M03)
            {
                Shader.SetGlobalFloat("_ReferenceSampling",1);
                try { SaveShot(cam,shot,rt,"reference",11.4f,Vector3.zero); }
                finally { Shader.SetGlobalFloat("_ReferenceSampling",0); }
                SaveShot(cam, shot, rt, "close", 6.9f, new Vector3(3.2f,0,2.7f));
                SaveShot(cam, shot, rt, "forest", 6.2f, new Vector3(-6.6f,0,-5.2f));
                SaveShot(cam, shot, rt, "rocks", 6.0f, new Vector3(-2.8f,0,6.4f));
                SaveShot(cam, shot, rt, "water", 6.0f, new Vector3(4.9f,0,7.8f));
                SaveShot(cam, shot, rt, "zoomout", 13.0f, Vector3.zero);
                SaveShot(cam, shot, rt, "zoomin", 5.0f, new Vector3(-6.6f,0,-5.2f));
            }
            cam.targetTexture = null;
        }
        finally
        {
            RenderTexture.active = originalTarget;
            RenderTexture.ReleaseTemporary(rt);
            if (shot) Object.DestroyImmediate(shot);
            QualitySettings.SetQualityLevel(previous);
            if (setup.Length > 0 && !string.IsNullOrEmpty(setup[0].path))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            else
                EditorSceneManager.OpenScene(ScenePath);
        }
    }

    // Additional review frames used to inspect foliage, crags and the falls at
    // close range. The RTS frame (valley.png) remains the composition reference.
    static void SaveShot(Camera cam, Texture2D shot, RenderTexture rt, string name, float size, Vector3 offset)
    {
        Vector3 basePosition = cam.transform.position;
        float baseSize = cam.orthographicSize;
        cam.orthographicSize = size;
        cam.transform.position = basePosition + offset;
        cam.Render();
        RenderTexture.active = rt;
        shot.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        File.WriteAllBytes("../logs/" + name + ".png", shot.EncodeToPNG());
        cam.transform.position = basePosition;
        cam.orthographicSize = baseSize;
    }
}

