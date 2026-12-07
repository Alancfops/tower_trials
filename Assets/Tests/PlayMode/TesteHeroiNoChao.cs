using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// O herói tem que pisar no chão de verdade: os pés visíveis do sprite ficam no topo do
// colisor do piso (TM_plataformas), não flutuando acima dele.
public class TesteHeroiNoChao
{
    static readonly string[] Cenas =
    {
        "SampleScene", "scene2", "SceneGoblinFinal", "SceneGolemInicial",
        "SceneGolemFinal", "SceneGuardiaoInicial", "SceneFinalGame"
    };

    [UnityTest]
    public IEnumerator PesNoChao([ValueSource(nameof(Cenas))] string cena)
    {
        SceneManager.LoadScene(cena);
        // Sem soltar o tempo: o menu principal pausa o jogo e o herói tem que já estar no chão.
        yield return new WaitForSecondsRealtime(0.5f);

        var player = GameObject.FindGameObjectWithTag("Player");
        Assert.IsNotNull(player);
        var sr = player.GetComponent<SpriteRenderer>();
        var piso = GameObject.Find("TM_plataformas").GetComponent<Collider2D>();
        float topo = piso.bounds.max.y;
        float pes = PesVisiveis(sr);
        var col = player.GetComponent<Collider2D>();
        Debug.Log($"[Chao] {cena}: piso={topo:0.00} pes={pes:0.00} colisor={col.bounds.min.y:0.00} sprite={sr.sprite.name}");
        if (System.Environment.GetEnvironmentVariable("CAPTURA_CHEFES") == "1")
            CapturaTelas.Foto($"Capturas/chao_{cena}.png");
        Time.timeScale = 1f;
        Assert.That(Mathf.Abs(pes - topo), Is.LessThan(0.25f), $"pés a {pes - topo:0.00} do piso");
    }

    /// <summary>Altura do pixel opaco mais baixo do quadro atual, em coordenadas de mundo.</summary>
    static float PesVisiveis(SpriteRenderer sr)
    {
        var s = sr.sprite; var t = s.texture; var r = s.textureRect;
        int baixo = (int)r.height;
        var rt = RenderTexture.GetTemporary(t.width, t.height, 0);
        Graphics.Blit(t, rt);
        var copia = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        copia.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
        RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
        var px = copia.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
        Object.Destroy(copia);
        for (int y = 0; y < r.height && baixo == (int)r.height; y++)
            for (int x = 0; x < r.width; x++)
                if (px[y * (int)r.width + x].a > 0.5f) { baixo = y; break; }
        float local = (baixo - s.pivot.y) / s.pixelsPerUnit;
        return sr.transform.TransformPoint(new Vector3(0, local, 0)).y;
    }
}
