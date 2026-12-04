using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tira screenshots das cenas (útil para revisar cenário em batchmode).
/// Menu: Tower Trials/Capturar cenas. Linha de comando:
///   Unity -batchmode -projectPath . -executeMethod CapturaCenas.Capturar -quit
/// Saída: Capturas/ na raiz do projeto (fora de Assets).
/// </summary>
public static class CapturaCenas
{
    static readonly string[] Cenas =
    {
        "Assets/Scenes/SampleScene.unity", "Assets/scene2.unity", "Assets/SceneGoblinFinal.unity",
        "Assets/SceneGolemInicial.unity", "Assets/SceneGolemFinal.unity",
        "Assets/SceneGuardiaoInicial.unity", "Assets/SceneFinalGame.unity"
    };

    [MenuItem("Tower Trials/Capturar cenas")]
    public static void Capturar()
    {
        string pasta = Path.Combine(Directory.GetCurrentDirectory(), "Capturas");
        Directory.CreateDirectory(pasta);
        string filtro = System.Environment.GetEnvironmentVariable("CAPTURA_CENAS");

        foreach (var caminho in Cenas)
        {
            string nome = Path.GetFileNameWithoutExtension(caminho);
            if (!string.IsNullOrEmpty(filtro) && !filtro.Contains(nome)) continue;

            EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null) { Debug.LogWarning($"[Captura] {nome}: sem Main Camera"); continue; }

            var player = GameObject.FindGameObjectWithTag("Player");
            float y = player ? player.transform.position.y + 3f : cam.transform.position.y;

            // Limites horizontais: do player até o objeto mais à direita com sprite.
            float minX = player ? player.transform.position.x : 0f, maxX = minX + 40f;
            foreach (var t in Object.FindObjectsByType<TrocaDeCena>(FindObjectsSortMode.None))
                maxX = Mathf.Max(maxX, t.transform.position.x);

            int idx = 0;
            for (float x = minX + 6f; x <= maxX + 6f; x += 22f, idx++)
                Render(cam, new Vector3(x, y, -10), 7f, Path.Combine(pasta, $"{nome}_{idx:00}.png"), 1280, 720);

            // Visão geral
            float cx = (minX + maxX) * 0.5f;
            float tam = (maxX - minX) * 0.5f / (16f / 9f) + 6f;
            Render(cam, new Vector3(cx, y, -10), tam, Path.Combine(pasta, $"{nome}_geral.png"), 1920, 1080);
        }
        Debug.Log("[Captura] concluída: " + pasta);
    }

    static void Render(Camera cam, Vector3 pos, float tamanho, string arquivo, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24);
        var posOrig = cam.transform.position; var tamOrig = cam.orthographicSize; var alvoOrig = cam.targetTexture;
        cam.transform.position = pos;
        cam.orthographicSize = tamanho;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(arquivo, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = alvoOrig; cam.transform.position = posOrig; cam.orthographicSize = tamOrig;
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
    }
}
