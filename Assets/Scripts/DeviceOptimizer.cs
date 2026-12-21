using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering.Universal;
#endif

[DefaultExecutionOrder(-300)]
public sealed class DeviceOptimizer : MonoBehaviour
{
    public Camera View { get; private set; }
    public float Edge { get; private set; }
    public Vector2 Tilt { get; private set; }
    readonly BoxCollider[] bounds = new BoxCollider[6];
    bool gyro;
    int sw, sh;
    Vector2 neutral;
    bool calibrated;

    void Awake()
    {
        Application.targetFrameRate = 120;
        QualitySettings.vSyncCount = 0;
        Screen.orientation = ScreenOrientation.Portrait;
        Time.fixedDeltaTime = 1f / 60f;
        Input.simulateMouseWithTouches = false;
        gyro = SystemInfo.supportsGyroscope;
        if (gyro) { Input.gyro.enabled = true; Input.gyro.updateInterval = 1f / 60f; }
        View = Camera.main;
        View.orthographic = true;
        View.clearFlags = CameraClearFlags.SolidColor;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.58f, .56f, .56f);
        for (int i = 0; i < bounds.Length; ++i)
        {
            var wall = new GameObject("Boundary " + i);
            wall.transform.SetParent(transform, false);
            bounds[i] = wall.AddComponent<BoxCollider>();
        }
        Fit();
        Aim();
    }

    void Wall(int id, Vector3 pos, Vector3 size)
    {
        bounds[id].transform.position = pos;
        bounds[id].size = size;
    }

    void Fit()
    {
        sw = Screen.width; sh = Screen.height;
        float aspect = Mathf.Max(.1f, View.aspect);
        View.orthographicSize = Mathf.Max(1.86f, .835f / aspect);
        Edge = View.orthographicSize * aspect - .052f;
        // x — края экрана, y — пол и потолок, z — глубина игровой зоны.
        float w = Edge * 2f + .4f;
        Wall(0, new Vector3(0,-.10f,0), new Vector3(w,.20f,3));
        Wall(1, new Vector3(0,3.04f,0), new Vector3(w,.20f,3));
        for (int k = 0; k < 2; k++)
        {
            float s = k * 2 - 1;
            Wall(2+k, new Vector3(s*(Edge+.1f),1.5f,0), new Vector3(.2f,3.4f,3));
            Wall(4+k, new Vector3(0,1.5f,s*1.04f), new Vector3(w,3.4f,.2f));
        }
    }

    void Aim()
    {
        var rotation = Quaternion.Euler(12 + Tilt.y*2, -Tilt.x*2.6f, 0);
        Vector3 focus = new Vector3(0,1.34f,0);
        View.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * 6f, rotation);
    }

    void Update()
    {
        if (sw != Screen.width || sh != Screen.height) Fit();
        Vector3 g = gyro ? Input.gyro.gravity : Input.acceleration;
        if (g.sqrMagnitude < .04f) g = Input.acceleration;
        Vector2 v = new Vector2(g.x, g.z);
        if (!calibrated && g.sqrMagnitude > .2f) { neutral = v; calibrated = true; }
        var target = calibrated ? Vector2.ClampMagnitude((v-neutral)*2.1f,1) : Vector2.zero;
        Tilt = Vector2.Lerp(Tilt,target,1-Mathf.Exp(-9*Time.deltaTime));
        Aim();
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused) { calibrated = false; Application.targetFrameRate = 120; }
    }
}

// Общие примитивы без физических коллайдеров и повторного создания материалов.
public static class Nursery
{
    static readonly System.Collections.Generic.Dictionary<int,Material> palette =
        new System.Collections.Generic.Dictionary<int,Material>();
    public static Color Tint(int rgb)
    {
        return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    }

    public static Transform Joint(Transform parent, string label, Vector3 at)
    {
        Transform t = new GameObject(label).transform;
        t.SetParent(parent,false);
        t.localPosition = at;
        return t;
    }

    public static Transform Part(Transform parent,string label,Vector3 at,Vector3 size,
                                 int rgb, PrimitiveType shape = PrimitiveType.Sphere)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = label;
        var col = go.GetComponent<Collider>();
        if (col) { col.enabled = false; Object.Destroy(col); }
        var t = go.transform;
        t.SetParent(parent,false);
        t.localPosition = at;
        t.localScale = size;
        Material m;
        if (!palette.TryGetValue(rgb,out m) || !m)
        {
            m = new Material(Resources.Load<Material>("MalishSolid"));
            m.SetColor("_BaseColor",Tint(rgb));
            palette[rgb] = m;
        }
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return t;
    }

    public static Material Clear(Color c)
    {
        var m = new Material(Resources.Load<Material>("MalishGlass"));
        m.SetColor("_BaseColor",c);
        return m;
    }
}

#if UNITY_EDITOR
// Устанавливает URP на чистом агенте Build Automation и при первом открытии.
// В APK код редактора не включается.
public sealed class MalishPipelineSetup : IPreprocessBuildWithReport
{
    public int callbackOrder => -10000;
    const string Dir = "Assets/Resources/";
    [InitializeOnLoadMethod]
    static void Register() { EditorApplication.delayCall += Prepare; }
    public void OnPreprocessBuild(BuildReport report) { Prepare(); }

    static void MakeMaterial(string name,string shaderName,bool glass)
    {
        string path = Dir + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
        var shader = Shader.Find("Universal Render Pipeline/" + shaderName);
        if (!shader) throw new BuildFailedException("Missing URP shader " + shaderName);
        var mat = new Material(shader);
        if (glass)
        {
            mat.SetFloat("_Surface",1);
            mat.SetFloat("_ZWrite",0);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType","Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            mat.SetColor("_SpecColor",new Color(.035f,.035f,.035f,1));
            mat.SetFloat("_Smoothness",.22f);
        }
        AssetDatabase.CreateAsset(mat,path);
    }

    static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        // UIOrientation в редакторе и ScreenOrientation в плеере — разные enum.
        if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets","Resources");
        // В headless-режиме до сборки может ни разу не создаваться камера редактора.
        // В URP 14 конкретный класс глобальных настроек является внутренним.
        if (!GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>())
        {
            const string path = "Assets/UniversalRenderPipelineGlobalSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<RenderPipelineGlobalSettings>(path);
            if (!settings)
            {
                var type = typeof(UniversalRenderPipelineAsset).Assembly.GetType(
                    "UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings",true);
                settings = (RenderPipelineGlobalSettings)ScriptableObject.CreateInstance(type);
                AssetDatabase.CreateAsset(settings,path);
            }
            GraphicsSettings.RegisterRenderPipelineSettings<UniversalRenderPipeline>(settings);
        }
        const string rp = "Assets/MalishPipeline.asset";
        const string rd = "Assets/MalishRenderer.asset";
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rd);
        if (!data)
        {
            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            ResourceReloader.ReloadAllNullIn(data, "Packages/com.unity.render-pipelines.universal");
            AssetDatabase.CreateAsset(data,rd);
        }
        var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rp);
        if (!pipe)
        {
            pipe = UniversalRenderPipelineAsset.Create(data);
            pipe.supportsHDR = false;
            pipe.msaaSampleCount = 2;
            pipe.renderScale = 1f;
            AssetDatabase.CreateAsset(pipe,rp);
        }
        if (GraphicsSettings.defaultRenderPipeline != pipe) GraphicsSettings.defaultRenderPipeline = pipe;
        if (QualitySettings.renderPipeline != pipe) QualitySettings.renderPipeline = pipe;
        MakeMaterial("MalishSolid","Simple Lit",false);
        MakeMaterial("MalishGlass","Unlit",true);
        AssetDatabase.SaveAssets();
    }
}
#endif
