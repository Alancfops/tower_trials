using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Mede o desempenho de cada cena (só com MEDIR_DESEMPENHO=1): tempo de quadro (mediana,
/// p95, pior), picos (quadros > 2x a mediana), lixo alocado por quadro (GC), coletas de
/// lixo, batches e SetPass. Escreve uma linha por cena no log, com o prefixo [Desempenho].
/// </summary>
public class MedirDesempenho
{
    static readonly string[] Cenas = { "scene2", "SceneGoblinFinal", "SceneGolemInicial", "SceneGolemFinal", "SceneGuardiaoInicial", "SceneFinalGame" };

    [UnityTest]
    public IEnumerator Medir([ValueSource(nameof(Cenas))] string cena)
    {
        if (System.Environment.GetEnvironmentVariable("MEDIR_DESEMPENHO") != "1")
            Assert.Ignore("defina MEDIR_DESEMPENHO=1");

        SceneManager.LoadScene(cena);
        yield return null;
        yield return null;
        var menu = Object.FindAnyObjectByType(System.Type.GetType("MenuController, Assembly-CSharp"));
        if (menu != null) menu.GetType().GetMethod("IniciarJogo").Invoke(menu, null);
        yield return new WaitForSeconds(1.5f);   // deixa a cena assentar

        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        using var setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        using var principal = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);

        var dts = new List<float>();
        var gcs = new List<long>();
        var bs = new List<long>();
        var sps = new List<long>();
        int coletas0 = System.GC.CollectionCount(0);
        float fim = Time.realtimeSinceStartup + 6f;
        while (Time.realtimeSinceStartup < fim)
        {
            yield return null;
            dts.Add(Time.unscaledDeltaTime * 1000f);
            if (gc.Valid) gcs.Add(gc.LastValue);
            if (batches.Valid) bs.Add(batches.LastValue);
            if (setpass.Valid) sps.Add(setpass.LastValue);
        }
        int coletas = System.GC.CollectionCount(0) - coletas0;

        dts.Sort();
        float med = dts[dts.Count / 2], p95 = dts[(int)(dts.Count * 0.95f)], pior = dts[^1];
        int picos = dts.Count(d => d > med * 2f);
        string Media(List<long> l) => l.Count > 0 ? l.Average().ToString("0") : "-";
        Debug.Log($"[Desempenho] {cena}: quadros={dts.Count} fps~{1000f / med:0} mediana={med:0.0}ms p95={p95:0.0}ms pior={pior:0.0}ms " +
                  $"picos(>2x)={picos} gc/quadro={Media(gcs)}B coletas={coletas} batches={Media(bs)} setpass={Media(sps)}");
    }
}
