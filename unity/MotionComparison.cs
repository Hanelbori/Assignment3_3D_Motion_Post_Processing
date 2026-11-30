using System;
using System.IO;
using System.Globalization;
using UnityEngine;

public class MotionComparison : MonoBehaviour
{
    public Actor characterTemplate;
    public TextAsset rawCSV, baselineCSV, improvedCSV;
    public Camera comparisonCamera;
    public float humanScale = 5f;
    public float spacing = 9f;
    public float sourceFPS = 30f;
    private readonly string[] labels = { "RAW", "BASELINE", "IMPROVED" };
    private readonly Color[] colors = { new Color(1f,.45f,.45f), new Color(.4f,.75f,1f), new Color(.45f,1f,.65f) };
    private readonly Actor[] actors = new Actor[3];
    private readonly BlazeDataExtraction[] drivers = new BlazeDataExtraction[3];
    private readonly BlazePoseSkeletonBuilder[] maps = new BlazePoseSkeletonBuilder[3];
    private readonly Vector3[][][] motions = new Vector3[3][][];
    private int count, frame;
    private float cursor, speed = 1f;
    private bool playing = true, ready;

    void Start()
    {
        try
        {
            if (!characterTemplate || !rawCSV || !baselineCSV || !improvedCSV)
                throw new Exception("Assign the Actor and all three CSV assets.");
            TextAsset[] files = { rawCSV, baselineCSV, improvedCSV };
            for (int i=0; i<3; i++) motions[i] = LoadCSV(files[i]);
            count = motions[0].Length;
            if (motions[1].Length != count || motions[2].Length != count)
                throw new Exception("Frame counts do not match.");
            for (int i=0; i<3; i++)
            {
                actors[i] = Instantiate(characterTemplate, transform);
                actors[i].name = labels[i];
                actors[i].gameObject.SetActive(true);
                Animator anim = actors[i].GetComponentInChildren<Animator>();
                if (!anim || !anim.isHuman) throw new Exception("Humanoid Animator required.");
                maps[i] = ScriptableObject.CreateInstance<BlazePoseSkeletonBuilder>();
                maps[i].BuildHumanoidMapping(actors[i], anim);
                anim.enabled = false;
                if (maps[i].boneMap.Count == 0 || actors[i].Bones.Length <= 2)
                    throw new Exception("Actor bone mapping failed.");
                drivers[i] = actors[i].gameObject.AddComponent<BlazeDataExtraction>();
                drivers[i].enabled = false;
                drivers[i].Character = actors[i];
                drivers[i].human_size_scale = humanScale;
                drivers[i].CaptureRestPose(maps[i]);
            }
            characterTemplate.gameObject.SetActive(false);
            if (!comparisonCamera) comparisonCamera = Camera.main;
            if (comparisonCamera)
            {
                comparisonCamera.transform.position = new Vector3(0, 2, -35);
                comparisonCamera.transform.rotation = Quaternion.identity;
                comparisonCamera.orthographic = true;
                comparisonCamera.orthographicSize = Mathf.Max(8f, (spacing + 4f) / Mathf.Max(.1f, comparisonCamera.aspect));
                comparisonCamera.clearFlags = CameraClearFlags.SolidColor;
                comparisonCamera.backgroundColor = new Color(.09f,.12f,.16f);
            }
            // A thin horizontal reference line, not an opaque floor.
            var line = new GameObject("Ground Y=0").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(-spacing-4,0,-3));
            line.SetPosition(1, new Vector3(spacing+4,0,-3));
            line.startWidth = line.endWidth = .035f;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader) line.material = new Material(shader);
            line.startColor = line.endColor = Color.white;
            ready = true;
            ShowFrame(0);
        }
        catch (Exception e) { Debug.LogError("MotionComparison: " + e); enabled = false; }
    }

    static Vector3[][] LoadCSV(TextAsset asset)
    {
        string[] lines = asset.text.Split(new[]{'\r','\n'}, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 34 || (lines.Length-1)%33 != 0)
            throw new Exception("Invalid CSV: " + asset.name);
        int n = (lines.Length-1)/33;
        var result = new Vector3[n][];
        var seen = new bool[n,33];
        for(int f=0;f<n;f++) result[f] = new Vector3[33];
        for(int k=1;k<lines.Length;k++)
        {
            string[] s = lines[k].Split(',');
            if(s.Length<6) throw new Exception("Invalid CSV row: " + k);
            int f = int.Parse(s[0], CultureInfo.InvariantCulture);
            int j = int.Parse(s[1], CultureInfo.InvariantCulture);
            if(f<0 || f>=n || j<0 || j>=33 || seen[f,j]) throw new Exception("Invalid frame/landmark: " + k);
            float x=float.Parse(s[2], CultureInfo.InvariantCulture), y=float.Parse(s[3], CultureInfo.InvariantCulture), z=float.Parse(s[4], CultureInfo.InvariantCulture);
            if(float.IsNaN(x)||float.IsNaN(y)||float.IsNaN(z)||float.IsInfinity(x)||float.IsInfinity(y)||float.IsInfinity(z)) throw new Exception("Non-finite coordinate: " + k);
            result[f][j]=new Vector3(x,y,z);
            seen[f,j]=true;
        }
        return result;
    }

    void ShowFrame(int f)
    {
        frame = f;
        for(int i=0;i<3;i++)
        {
            drivers[i].UpdateBlazePose(maps[i], motions[i][f]);
            // The supplied retargeter resets pelvis world position on every call.
            actors[i].Bones[2].Transform.position += Vector3.right * ((i-1)*spacing);
        }
    }

    void Update()
    {
        if(!ready || !playing) return;
        cursor = Mathf.Repeat(cursor + Time.unscaledDeltaTime * Mathf.Max(1,sourceFPS)*speed, count);
        int next = Mathf.FloorToInt(cursor);
        if(next != frame) ShowFrame(next);
    }

    void OnGUI()
    {
        if(!ready) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize=20, alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
        for(int i=0;i<3;i++)
        {
            float x = Screen.width*(i+.5f)/3f;
            if(comparisonCamera) x = comparisonCamera.WorldToScreenPoint(new Vector3((i-1)*spacing,0,0)).x;
            style.normal.textColor=colors[i];
            GUI.Label(new Rect(x-100,12,200,32),labels[i],style);
        }
        GUILayout.BeginArea(new Rect(15,Screen.height-100,Screen.width-30,90),GUI.skin.box);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button(playing?"Pause":"Play",GUILayout.Width(85))) playing=!playing;
        if(GUILayout.Button("Restart",GUILayout.Width(85))) {cursor=0;ShowFrame(0);}
        foreach(float s in new[]{.25f,.5f,1f}) if(GUILayout.Button(s+"x",GUILayout.Width(65))) speed=s;
        GUILayout.Label("Speed: "+speed+"x   Frame: "+(frame+1)+" / "+count);
        GUILayout.EndHorizontal();
        float selected = GUILayout.HorizontalSlider(frame,0,count-1);
        int target = Mathf.RoundToInt(selected);
        if(target!=frame) {playing=false;cursor=target;ShowFrame(target);}
        GUILayout.EndArea();
    }
}
