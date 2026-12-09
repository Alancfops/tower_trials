using UnityEngine;

/// <summary>
/// Trava o jogo no ritmo do monitor. Com vSync desligado e FPS livre (centenas de quadros
/// irregulares), a cópia de cada quadro da NVIDIA para a Intel (PRIME no Wayland) entregava
/// quadros fora do ritmo da tela: parecia queda de FPS mesmo com FPS alto.
/// </summary>
public static class RitmoDeQuadros
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Configurar()
    {
        QualitySettings.vSyncCount = 1;   // no build: espera o monitor
        // No Editor o vSync depende da opção da Game view; o limite garante o mesmo ritmo.
        double hz = Screen.currentResolution.refreshRateRatio.value;
        Application.targetFrameRate = hz >= 30 ? Mathf.RoundToInt((float)hz) : 60;
    }
}
