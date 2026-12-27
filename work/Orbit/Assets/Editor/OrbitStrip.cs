using UnityEditor.Build;
using UnityEngine;
using UnityEditor.Rendering;
using System.Collections.Generic;

// Full-frame procedural compositor has no mesh, lighting or post-processing camera passes.
public sealed class OrbitStrip : IPreprocessShaders, IPreprocessComputeShaders
{
    public int callbackOrder => 99999;

    public void OnProcessShader(Shader s, ShaderSnippetData p, IList<ShaderCompilerData> list)
    {
        if (s.name.Contains("HDRP/") || s.name.Contains("High Definition/"))
            list.Clear();
    }

    public void OnProcessComputeShader(ComputeShader s, string k, IList<ShaderCompilerData> list)
    {
        if (s.name != "Cosmos")
            list.Clear();
    }
}
