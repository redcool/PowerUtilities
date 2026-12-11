using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

#if UNITY_EDITOR
using UnityEditor;

[CustomEditor(typeof(SHGen))]
public class SHGenEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var inst = target as SHGen;
        if (!inst)
            return;
        base.OnInspectorGUI();

        GUILayout.BeginVertical("Box");
        if (GUILayout.Button("Bake SH 16"))
        {
            if (inst.shGenShader == null || inst.cubemap == null)
            {
                Debug.LogWarning("[PowerSH] Please assign both shGenShader and cubemap before baking.", inst);
            }
            else
            {
                Undo.RecordObject(inst, "Bake SH 16");
                using (var buf = inst.CalcSH(SHGen.DEGREE, inst.shGenShader))
                {
                    if (buf != null)
                    {
                        inst.bakedSHDatas = new Vector4[(SHGen.DEGREE + 1) * (SHGen.DEGREE + 1)];
                        buf.GetData(inst.bakedSHDatas);
                    }
                }
                EditorUtility.SetDirty(inst);
                inst.ApplySHBuffer();
            }
        }
        GUILayout.EndVertical();
    }
}
#endif

public class SHGen : MonoBehaviour
{
    public const int DEGREE = 3;
    public ComputeShader shGenShader;
    public Cubemap cubemap;

    [Range(8, 64)]
    [Tooltip("Deterministic integration grid resolution per cubemap face (32 => 6*32*32 = 6144 exact solid-angle samples)")]
    public int integrationFaceSize = 32;

    [Tooltip("False = Raw Radiance (sharper SH16); True = Pre-convolved Lambert Diffuse Irradiance (energy-conserving PBR)")]
    public bool convolveLambert = false;

    [Range(0f, 1f)]
    [Tooltip("Hanning anti-ringing window strength to suppress negative ringing under extreme HDR sun contrast")]
    public float hanningWindow = 0f;

    public bool outputSHDatas;
    public Vector4[] bakedSHDatas;

    private ComputeBuffer _shBuffer;

    public void CalcSH(ComputeShader shGenShader, ComputeBuffer buffer, Cubemap cubemap, int coefNum = 16)
    {
        if (shGenShader == null || buffer == null || cubemap == null)
        {
            Debug.LogWarning("[PowerSH] CalcSH skipped: shGenShader, buffer, or cubemap is null.", this);
            return;
        }

        int faceSize = Mathf.Clamp(integrationFaceSize, 8, 64);
        float sampleMip = 0f;
        if (cubemap.mipmapCount > 1 && cubemap.width > faceSize)
        {
            sampleMip = Mathf.Clamp(Mathf.Log((float)cubemap.width / faceSize, 2f), 0f, cubemap.mipmapCount - 1);
        }

        var mainId = shGenShader.FindKernel("CSMain");
        shGenShader.SetBuffer(mainId, "RWSHBuffer", buffer);
        shGenShader.SetTexture(mainId, "_Cubemap", cubemap);
        shGenShader.SetInt("_FaceSize", faceSize);
        shGenShader.SetFloat("_SampleMip", sampleMip);
        shGenShader.SetFloat("_WindowingStrength", Mathf.Clamp01(hanningWindow));
        shGenShader.SetInt("_ConvolveLambert", convolveLambert ? 1 : 0);

        shGenShader.Dispatch(mainId, 1, 1, 1);
    }

    public ComputeBuffer CalcSH(int degree, ComputeShader shGenShader)
    {
        if (shGenShader == null || cubemap == null)
        {
            Debug.LogWarning("[PowerSH] CalcSH skipped: shGenShader or cubemap is null.", this);
            return null;
        }

        var n = (degree + 1) * (degree + 1);
        var buf = new ComputeBuffer(n, sizeof(float) * 4);
        CalcSH(shGenShader, buf, cubemap, n);
        return buf;
    }

    public void ApplySHBuffer()
    {
        int n = (DEGREE + 1) * (DEGREE + 1);
        if (_shBuffer == null || !_shBuffer.IsValid() || _shBuffer.count != n)
        {
            ReleaseBuffer();
            _shBuffer = new ComputeBuffer(n, sizeof(float) * 4);
        }

        if (bakedSHDatas != null && bakedSHDatas.Length == n)
        {
            _shBuffer.SetData(bakedSHDatas);
        }
        else if (shGenShader != null && cubemap != null)
        {
            CalcSH(shGenShader, _shBuffer, cubemap, n);
        }
        else
        {
            Debug.LogWarning("[PowerSH] No bakedSHDatas and shGenShader/cubemap is unassigned.", this);
            return;
        }

        Shader.SetGlobalBuffer("_SHBuffer", _shBuffer);

        if (outputSHDatas)
        {
            var datas = new Vector4[n];
            _shBuffer.GetData(datas);
            var sb = new StringBuilder();
            foreach (var item in datas)
            {
                sb.AppendLine(item.ToString("F5"));
            }
            Debug.Log(sb);
        }
    }

    public void OnEnable()
    {
        ApplySHBuffer();
    }

    private void OnDisable()
    {
        ReleaseBuffer();
    }

    private void OnDestroy()
    {
        ReleaseBuffer();
    }

    private void ReleaseBuffer()
    {
        if (_shBuffer != null)
        {
            _shBuffer.Release();
            _shBuffer = null;
        }
    }
}

