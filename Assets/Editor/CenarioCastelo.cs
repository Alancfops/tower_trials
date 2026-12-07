using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Cenário de fundo dos andares do castelo, feito com as folhas de pixel art refeitas
/// (Assets/castelo-backgrounds/remake). Substitui o fundo antigo montado com pedaços do
/// main_tileset, que deixava cortes visíveis entre um pedaço e outro e trazia canos e
/// plataformas verdes de esgoto que não combinavam com o castelo.
///
/// Estrutura (de trás para a frente):
///   parede de tijolos contínua (textura que repete sem emenda) → rodapé e cornijas →
///   pilastras e colunas que "seguram" a cornija → vitrais/estandartes em cima e
///   móveis/portas/armaduras embaixo, variando por andar.
/// Tudo na mesma densidade de pixel (12,5 px por unidade), sem escalar sprite.
/// Chamado por MelhoriasAndares (menu Tower Trials/Aplicar cenário do castelo).
/// </summary>
public static class CenarioCastelo
{
    const string Pasta = "Assets/castelo-backgrounds/remake/";
    const float Ppu = 12.5f;
    const string NomeRaiz = "Cenario do Castelo (gerado)";

    // Ordem de desenho (camada Default). Player e piso ficam em 3.
    const int OrdemCeu = -7, OrdemParede = -6, OrdemFaixas = -5, OrdemNicho = -4, OrdemNaParede = -3, OrdemColuna = -2, OrdemChao = -1;

    const float LarguraVao = 12f;     // distância entre colunas
    const float AlturaSalao = 5.68f;  // altura da coluna (71 px)
    const float AlturaParede = 19f;

    // nome, x, y (de baixo), largura, altura em px na folha castelo_pecas.png
    static readonly (string nome, int x, int y, int w, int h)[] Pecas =
    {
        ("vitral", 1, 84, 47, 86),
        ("coluna", 50, 99, 32, 71),
        ("coluna_gargula", 84, 105, 20, 65),
        ("porta_arco", 106, 114, 34, 56),
        ("estandarte_vermelho", 142, 136, 14, 34),
        ("estandarte_azul", 158, 143, 15, 27),
        ("braseiro", 175, 147, 15, 23),
        ("barril", 192, 149, 20, 21),
        ("caixote", 214, 158, 14, 12),
        ("bau", 230, 158, 16, 12),
        ("armas", 248, 146, 20, 24),
        ("armas_2", 270, 147, 28, 23),
        ("cortina_azul", 300, 128, 17, 42),
        ("cortina_azul_2", 319, 132, 11, 38),
        ("armadura", 332, 142, 13, 28),
        ("armadura_2", 347, 142, 14, 28),
        ("estante_armas", 363, 146, 24, 24),
        ("escudo", 389, 157, 10, 13),
        ("barris", 1, 66, 20, 16),
        ("bau_aberto", 23, 64, 18, 18),
        ("mesa", 43, 68, 23, 14),
        ("bigorna", 68, 68, 14, 14),
        ("estandarte_azul_2", 84, 58, 14, 24),
        ("estandarte_vermelho_2", 100, 64, 17, 18),
        ("estandarte_haste", 119, 53, 15, 29),
        ("estante_livros", 136, 43, 34, 39),
        ("estante_livros_2", 172, 43, 35, 39),
        ("caldeirao", 209, 63, 23, 19),
        ("cortina_vermelha", 234, 32, 23, 50),
        ("velas", 259, 70, 14, 12),
        ("pocoes", 275, 67, 39, 15),
        ("escrivaninha", 316, 60, 35, 22),
        ("globo", 353, 58, 20, 24),
        ("cadeira", 375, 56, 14, 26),
        ("estante_livros_3", 1, 2, 29, 28)

    };

    /// <summary>Peças de cada andar. "parede" = presa na parede (altura do centro acima
    /// do chão); senão fica apoiada no chão.</summary>
    public class Estilo
    {
        public string[] embaixo;               // uma por vão, em ciclo
        public string[] miudos = { };          // objetos pequenos no chão, em ciclo
        public string[] emCima = { "vitral" }; // uma por vão, em ciclo
        public Color tintaPecas = Color.white;
    }

    static readonly Dictionary<string, float> NaParede = new()
    {
        { "estandarte_vermelho", 3.2f }, { "estandarte_azul", 3.4f }, { "estandarte_azul_2", 3.2f },
        { "estandarte_vermelho_2", 3.4f }, { "cortina_vermelha", 3.4f }, { "cortina_azul", 3.6f },
        { "cortina_azul_2", 3.6f }, { "escudo", 3.4f }, { "pocoes", 3.0f },
    };

    // ------------------------------------------------------------------ importação

    public static void ImportarTexturas()
    {
        foreach (var n in new[] { "castelo_parede", "castelo_rodape", "castelo_pilastra", "castelo_nicho" })
            Configurar(Pasta + n + ".png", repetir: true);
        Configurar(Pasta + "castelo_cornija.png", repetir: true);
        Configurar(Pasta + "castelo_ameias.png", repetir: true);
        Configurar(Pasta + "castelo_plataforma.png", repetir: true);
        Configurar(Pasta + "castelo_misula.png", repetir: false);
        Configurar(Pasta + "castelo_portal_fechado.png", repetir: false);
        Configurar(Pasta + "castelo_portal_aberto.png", repetir: false);
        Configurar(Pasta + "castelo_pecas.png", repetir: false, Pecas);
        foreach (var n in new[] { "castelo_muralha_janelas", "castelo_biblioteca_alquimia", "castelo_torre_salao", "castelo_arsenal_arcos" })
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(Pasta + n + ".png");
            if (imp && !Mathf.Approximately(imp.spritePixelsPerUnit, Ppu)) { imp.spritePixelsPerUnit = Ppu; imp.SaveAndReimport(); }
        }
    }

    static void Configurar(string caminho, bool repetir, (string nome, int x, int y, int w, int h)[] fatias = null)
    {
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = fatias == null ? SpriteImportMode.Single : SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = Ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        var conf = new TextureImporterSettings();
        imp.ReadTextureSettings(conf);
        conf.spriteMeshType = SpriteMeshType.FullRect;   // necessário para o modo Tiled
        conf.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        imp.SetTextureSettings(conf);
        imp.SaveAndReimport();
        if (fatias == null) return;

        var fab = new SpriteDataProviderFactories(); fab.Init();
        var dp = fab.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var antigos = dp.GetSpriteRects().ToDictionary(r => r.name);
        var novos = fatias.Select(f =>
        {
            var r = antigos.TryGetValue(f.nome, out var a) ? a : new SpriteRect { spriteID = GUID.Generate() };
            r.name = f.nome; r.rect = new Rect(f.x, f.y, f.w, f.h);
            r.alignment = SpriteAlignment.BottomCenter; r.pivot = new Vector2(0.5f, 0f);
            return r;
        }).ToArray();
        dp.SetSpriteRects(novos);
        var nomes = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nomes?.SetNameFileIdPairs(novos.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        dp.Apply();
        imp.SaveAndReimport();
    }

    static Sprite Unico(string nome) => AssetDatabase.LoadAssetAtPath<Sprite>(Pasta + nome + ".png");
    static Sprite Peca(string nome) =>
        AssetDatabase.LoadAllAssetsAtPath(Pasta + "castelo_pecas.png").OfType<Sprite>().FirstOrDefault(s => s.name == nome);

    // ------------------------------------------------------------------ montagem

    /// <summary>Esconde o fundo antigo e monta o novo. yChao = topo do piso.</summary>
    public static void Montar(float yChao, Estilo estilo, Color tintaParede)
    {
        var velho = GameObject.Find(NomeRaiz);
        if (velho) Object.DestroyImmediate(velho);
        var raiz = new GameObject(NomeRaiz).transform;

        float xMin = -30f, xMax = 0f, xPorta = float.NaN;
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (!sr.sprite) continue;
            string caminho = AssetDatabase.GetAssetPath(sr.sprite);
            if (caminho.StartsWith("Assets/castelo-backgrounds/") && !caminho.Contains("/remake/"))
            {
                sr.gameObject.SetActive(false);           // fundo antigo (com cortes, canos e limo)
                EditorUtility.SetDirty(sr.gameObject);
            }
            else if (caminho.EndsWith("Background/layer_1.png"))
            {
                sr.sortingOrder = OrdemCeu; EditorUtility.SetDirty(sr);
            }
            else if (sr.transform.parent && sr.transform.parent.name.StartsWith("porta_passagem"))
            {
                // A saída antiga (cápsula preta, quadrado do gatilho, porta solta) some;
                // no lugar entra o portal que só abre com a área limpa.
                if (sr.name == "entrada" && sr.gameObject.activeInHierarchy) xPorta = sr.transform.position.x;
                sr.enabled = false; EditorUtility.SetDirty(sr);
            }
        }
        // fim do andar: a porta de saída (fica igual se a ferramenta rodar de novo)
        xMax = float.IsNaN(xPorta) ? 140f : xPorta + 15f;
        var piso = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>().FirstOrDefault(t => t.name == "TM_plataformas");
        if (piso) EstenderPiso(piso, yChao, xMin, xMax);

        // Parede contínua
        Faixa(raiz, "Parede", Unico("castelo_parede"), xMin, xMax, yChao - 0.5f, AlturaParede + 0.5f, OrdemParede, tintaParede);
        // Fundação escura abaixo do piso (antes aparecia o céu por baixo do chão)
        Faixa(raiz, "Fundacao", Unico("castelo_rodape"), xMin, xMax, yChao - 10f, 9.5f, OrdemParede, tintaParede * new Color(0.45f, 0.45f, 0.5f, 1f));
        Faixa(raiz, "Rodape", Unico("castelo_rodape"), xMin, xMax, yChao - 0.6f, 24f / Ppu, OrdemFaixas, tintaParede);
        Faixa(raiz, "Cornija do salao", Unico("castelo_cornija"), xMin, xMax, yChao + AlturaSalao - 0.2f, 16f / Ppu, OrdemFaixas, tintaParede);
        Faixa(raiz, "Cornija alta", Unico("castelo_cornija"), xMin, xMax, yChao + AlturaParede - 2.2f, 16f / Ppu, OrdemFaixas, tintaParede);

        var tinta = estilo.tintaPecas;
        int vao = 0, miudo = 0;
        for (float x = xMin + 2f; x < xMax; x += LarguraVao, vao++)
        {
            // Coluna embaixo, pilastra em cima: o ritmo que disfarça a repetição da parede.
            Colocar(raiz, "coluna", x, yChao, OrdemColuna, tinta);
            float yPil = yChao + AlturaSalao - 0.2f + 16f / Ppu;
            Faixa(raiz, "Pilastra", Unico("castelo_pilastra"), x - 24f / Ppu / 2f, x + 24f / Ppu / 2f, yPil,
                  yChao + AlturaParede - 2.2f - yPil, OrdemFaixas, tintaParede);

            float meio = x + LarguraVao / 2f;
            if (!float.IsNaN(xPorta) && Mathf.Abs(meio - xPorta) < LarguraVao * 0.75f) continue; // deixa a saída limpa

            Faixa(raiz, "Nicho", Unico("castelo_nicho"), meio - 88f / Ppu / 2f, meio + 88f / Ppu / 2f, yChao - 0.2f, 60f / Ppu, OrdemNicho, tintaParede);
            string cima = estilo.emCima[vao % estilo.emCima.Length];
            if (cima == "vitral")
            {
                var v = Colocar(raiz, cima, meio, yChao + AlturaSalao + 1.6f, OrdemNaParede, tinta);
                // luar entrando pela janela
                var luar = new GameObject("Luar").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                luar.transform.SetParent(v.transform, false);
                luar.transform.localPosition = new Vector3(0f, 3.4f, 0f);
                luar.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                luar.color = new Color(0.55f, 0.66f, 1f); luar.intensity = 0.55f;
                luar.pointLightOuterRadius = 6.5f; luar.pointLightInnerRadius = 0.5f;
            }
            else Pendurar(raiz, cima, meio, yChao + AlturaSalao + 4.2f, tinta);

            string baixo = estilo.embaixo[vao % estilo.embaixo.Length];
            if (NaParede.TryGetValue(baixo, out float h)) Pendurar(raiz, baixo, meio, yChao + h, tinta);
            else Colocar(raiz, baixo, meio, yChao, OrdemChao, tinta);

            if (estilo.miudos.Length > 0 && vao % 2 == 1)
                Colocar(raiz, estilo.miudos[miudo++ % estilo.miudos.Length], meio + 3.4f, yChao, OrdemChao, tinta);
        }

        if (!float.IsNaN(xPorta)) CriarPortal(raiz, xPorta, yChao, OrdemChao);
    }

    /// <summary>Portal de pedra com porta de madeira: fechado até a área ser limpa.</summary>
    public static GameObject CriarPortal(Transform raiz, float x, float yChao, int ordem)
    {
        var fechado = Unico("castelo_portal_fechado");
        var sr = new GameObject("Portal de saida").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(raiz);
        sr.sprite = fechado;
        sr.sortingOrder = ordem;
        sr.transform.position = new Vector3(Mathf.Round(x * Ppu) / Ppu, yChao, 0f);

        var luz = new GameObject("Luz do portal").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        luz.transform.SetParent(sr.transform, false);
        luz.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        luz.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        luz.color = new Color(1f, 0.72f, 0.42f); luz.intensity = 1.1f;
        luz.pointLightOuterRadius = 5f; luz.pointLightInnerRadius = 0.4f;
        luz.enabled = false;

        var portal = sr.gameObject.AddComponent<PortalDeSaida>();
        portal.porta = sr; portal.fechado = fechado; portal.aberto = Unico("castelo_portal_aberto"); portal.luz = luz;
        return sr.gameObject;
    }

    static void Faixa(Transform raiz, string nome, Sprite s, float x0, float x1, float y0, float altura, int ordem, Color cor)
    {
        if (!s) { Debug.LogWarning("[Castelo] sprite faltando: " + nome); return; }
        var sr = new GameObject(nome).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(raiz);
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(x1 - x0, altura);
        sr.sortingOrder = ordem;
        sr.color = cor;
        sr.transform.position = new Vector3((x0 + x1) / 2f, y0, 0f); // pivô embaixo no centro
    }

    static GameObject Colocar(Transform raiz, string peca, float x, float y, int ordem, Color cor)
    {
        var s = Peca(peca);
        if (!s) { Debug.LogWarning("[Castelo] peça faltando: " + peca); return new GameObject(peca); }
        var sr = new GameObject(peca).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(raiz);
        sr.sprite = s;
        sr.sortingOrder = ordem;
        sr.color = cor;
        // alinha à grade de pixels para não "tremer" nem borrar
        sr.transform.position = new Vector3(Mathf.Round(x * Ppu) / Ppu, Mathf.Round(y * Ppu) / Ppu, 0f);
        return sr.gameObject;
    }

    static void Pendurar(Transform raiz, string peca, float x, float yCentro, Color cor)
    {
        var s = Peca(peca);
        if (!s) { Debug.LogWarning("[Castelo] peça faltando: " + peca); return; }
        Colocar(raiz, peca, x, yCentro - s.bounds.size.y / 2f, OrdemNaParede, cor);
    }

    // ------------------------------------------------------------------ cena inicial

    /// <summary>Cena inicial (cidade à noite → portão da torre). O céu era duas cópias
    /// desencontradas (uma virava um quadrado solto à direita do portão), o piso acabava
    /// logo depois do portão e a abertura era um retângulo preto chapado.</summary>
    [MenuItem("Tower Trials/Melhorar cena inicial")]
    public static void MelhorarEntrada()
    {
        ImportarTexturas();
        var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var velho = GameObject.Find(NomeRaiz);
        if (velho) Object.DestroyImmediate(velho);
        var raiz = new GameObject(NomeRaiz).transform;

        var chao = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>().First(t => t.name == "TM_plataformas");
        chao.CompressBounds();
        float yChao = chao.CellToWorld(new Vector3Int(chao.cellBounds.xMin, chao.cellBounds.yMax, 0)).y;

        // 1) Céu: as duas cópias lado a lado, a segunda espelhada (a emenda casa pixel a pixel).
        var ceus = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include)
            .Where(r => r.sprite && AssetDatabase.GetAssetPath(r.sprite).EndsWith("Background/layer_1.png"))
            .OrderBy(r => r.name.Length).ToList();
        if (ceus.Count >= 2)
        {
            var a = ceus[0]; var b = ceus[1];
            b.transform.localScale = a.transform.localScale;
            b.transform.rotation = a.transform.rotation;
            b.flipX = !a.flipX;
            b.transform.position = a.transform.position + new Vector3(a.bounds.size.x, 0f, 0f);
            Physics2D.SyncTransforms();
            float dx = a.bounds.max.x - b.bounds.min.x;           // encosta exatamente
            b.transform.position += new Vector3(dx, 0f, 0f);
            EditorUtility.SetDirty(b.transform); EditorUtility.SetDirty(b);
        }
        var cam = Camera.main;
        if (cam) { cam.backgroundColor = new Color(0.05f, 0.07f, 0.16f); EditorUtility.SetDirty(cam); }

        // 2) Entrada da torre. O portão de colunas gigante com a abertura preta saiu; no
        //    lugar fica a base da torre (pedra ao luar, ameias) com o portal no meio.
        var abertura = GameObject.Find("chamarProximaCena");
        foreach (var tr in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapRenderer>(FindObjectsInactive.Include))
            if (tr.name.StartsWith("colunas_inicial")) { tr.enabled = false; EditorUtility.SetDirty(tr); }
        if (abertura)
        {
            foreach (var sr in abertura.GetComponentsInChildren<SpriteRenderer>(true)) { sr.enabled = false; EditorUtility.SetDirty(sr); }
            float xPortal = abertura.GetComponent<Collider2D>() ? abertura.GetComponent<Collider2D>().bounds.center.x : abertura.transform.position.x;
            float x0 = xPortal - 7f, x1 = xPortal + 60f, topo = yChao + 11.5f;
            var pedra = new Color(0.62f, 0.66f, 0.84f);   // luar
            Faixa(raiz, "Torre", Unico("castelo_parede"), x0, x1, yChao - 0.5f, topo - yChao + 0.5f, 2, pedra);
            Faixa(raiz, "Rodape da torre", Unico("castelo_rodape"), x0, x1, yChao - 0.6f, 24f / Ppu, 2, pedra);
            Faixa(raiz, "Cornija da torre", Unico("castelo_cornija"), x0 - 0.4f, x1, topo - 0.3f, 16f / Ppu, 2, pedra);
            Faixa(raiz, "Ameias", Unico("castelo_ameias"), x0 - 0.4f, x1, topo + 16f / Ppu - 0.3f, 18f / Ppu, 2, pedra);
            Faixa(raiz, "Quina da torre", Unico("castelo_pilastra"), x0 - 0.4f, x0 + 24f / Ppu - 0.4f, yChao - 0.5f, topo - yChao + 0.3f, 2, pedra);
            CriarPortal(raiz, xPortal, yChao, 2);
            foreach (float dx in new[] { -4.2f, 4.2f })
            {
                var br = Colocar(raiz, "braseiro", xPortal + dx, yChao, 2, Color.white);
                var fogo = new GameObject("Fogo").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                fogo.transform.SetParent(br.transform, false);
                fogo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                fogo.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                fogo.color = new Color(1f, 0.62f, 0.3f); fogo.intensity = 1.2f;
                fogo.pointLightOuterRadius = 4.5f; fogo.pointLightInnerRadius = 0.3f;
            }

            // Mesma ordem da rua (2): o desempate é pela distância (z). Torre na frente da
            // cidade e da rua; portal e braseiros na frente da torre; herói (3) na frente de tudo.
            foreach (Transform t in raiz)
            {
                float z = t.name == "Torre" ? -0.1f : t.name.StartsWith("Portal") || t.name == "braseiro" ? -0.3f : -0.2f;
                t.position = new Vector3(t.position.x, t.position.y, z);
            }
        }

        // 3) Cidade e rua continuam dos dois lados (cópias espelhadas: a emenda casa
        //    pixel a pixel). Antes a câmera mostrava vazio à esquerda e depois do portão.
        foreach (var nome in new[] { "layer_2_0", "layer_3_0" })
        {
            var orig = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include)
                .FirstOrDefault(r => r.name == nome && r.transform.parent && r.transform.parent.name == "cenarioNovoInicial");
            if (!orig) continue;
            foreach (int lado in new[] { -1, 1 })
            {
                var c = Object.Instantiate(orig.gameObject, raiz).GetComponent<SpriteRenderer>();
                c.name = nome + (lado < 0 ? " (esquerda)" : " (direita)");
                c.transform.SetPositionAndRotation(orig.transform.position, orig.transform.rotation);
                c.transform.localScale = orig.transform.lossyScale;
                c.flipX = !orig.flipX;
                Physics2D.SyncTransforms();
                c.transform.position += new Vector3(lado * orig.bounds.size.x, 0f, 0f);
            }
        }
        // céu à esquerda também
        if (ceus.Count >= 1)
        {
            var a0 = ceus[0];
            var c = Object.Instantiate(a0.gameObject, raiz).GetComponent<SpriteRenderer>();
            c.name = "layer_1_0 (esquerda)";
            c.transform.SetPositionAndRotation(a0.transform.position - new Vector3(a0.bounds.size.x, 0f, 0f), a0.transform.rotation);
            c.transform.localScale = a0.transform.lossyScale;
            c.flipX = !a0.flipX;
        }
        Faixa(raiz, "Fundacao", Unico("castelo_rodape"), -60f, 90f, yChao - 10f, 9.5f, -5, new Color(0.2f, 0.22f, 0.32f));

        // 4) Piso dos dois lados (acabava logo depois do portão e antes do começo).
        EstenderPiso(chao, yChao, -40f, 75f);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
        Debug.Log("[Castelo] cena inicial melhorada");
    }

    /// <summary>Estende a fileira do piso repetindo o padrão do meio (as pontas são peças
    /// de borda). Copia também a escala de cada célula.</summary>
    static void EstenderPiso(UnityEngine.Tilemaps.Tilemap chao, float yChao, float xEsq, float xDir)
    {
        chao.CompressBounds();
        int y0 = chao.cellBounds.yMax - 1, xi = chao.cellBounds.xMin + 1, xf = chao.cellBounds.xMax - 2;
        var padrao = Enumerable.Range(xi, xf - xi + 1).Select(x => chao.GetTile(new Vector3Int(x, y0, 0))).ToArray();
        int alvoE = chao.WorldToCell(new Vector3(xEsq, yChao - 0.5f, 0f)).x, alvoD = chao.WorldToCell(new Vector3(xDir, yChao - 0.5f, 0f)).x;
        for (int x = alvoE; x <= alvoD; x++)
        {
            if (x >= xi && x <= xf) continue;
            int origem = xi + ((x - xi) % padrao.Length + padrao.Length) % padrao.Length;
            var celula = new Vector3Int(x, y0, 0);
            chao.SetTile(celula, padrao[origem - xi]);
            chao.SetTileFlags(celula, UnityEngine.Tilemaps.TileFlags.None);
            chao.SetTransformMatrix(celula, chao.GetTransformMatrix(new Vector3Int(origem, y0, 0)));
            chao.SetColor(celula, chao.GetColor(new Vector3Int(origem, y0, 0)));
        }
        EditorUtility.SetDirty(chao);
    }

    // ------------------------------------------------------------------ plataformas

    /// <summary>Alcance do pulo do herói, lido da cena (força, massa, gravidade, velocidade).</summary>
    public static (float altura, float vao) AlcancePulo()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        var rb = p.GetComponent<Rigidbody2D>();
        var so = new SerializedObject(p.GetComponent<TesteJogo>());
        float forca = so.FindProperty("forcaPulo").floatValue;
        float vel = so.FindProperty("velocidade").intValue;
        float vy = forca * Time.fixedDeltaTime / rb.mass;
        float g = -Physics2D.gravity.y * rb.gravityScale;
        float altura = vy * vy / (2f * g);
        float tempoSubida = vy / g;
        return (altura, vel * tempoSubida);
    }

    /// <summary>
    /// Plataformas de pedra (lajes com mísulas) em grupos ao longo do andar: escada,
    /// ponte e saltos. Alturas e vãos ficam dentro do alcance do pulo, com folga.
    /// São vazadas por baixo (PlatformEffector2D): o herói atravessa pulando e pousa em cima.
    /// Parte das plataformas grandes recebe um inimigo, que a porta trancada obriga a enfrentar.
    /// </summary>
    public static void CriarPlataformas(Transform raiz, float yChao, float xIni, float xFim, int semente)
    {
        var (altura, vao) = AlcancePulo();
        float passo = Mathf.Min(altura * 0.74f, 2.4f);      // subida entre níveis
        float gap = Mathf.Min(vao * 0.55f, 2.2f);           // vão horizontal entre plataformas
        Debug.Log($"[Castelo] pulo: altura {altura:0.00}, alcance {vao:0.00} → passo {passo:0.00}, vão {gap:0.00}");

        var rng = new System.Random(semente);
        var chefes = Object.FindObjectsByType<EnemyLife>(FindObjectsSortMode.None).Where(e => e.EhChefe).Select(e => e.transform.position.x).ToList();
        var paraInimigo = new List<(float cx, float topo, float larg)>();
        int grupo = 0;
        for (float x = xIni; x < xFim - 8f; grupo++)
        {
            if (chefes.Any(c => Mathf.Abs(c - x) < 14f)) { x += 6f; continue; }   // arena do chefe livre
            int tipo = rng.Next(3);
            float y1 = yChao + passo;
            if (tipo == 0)        // escada: baixa → alta (inimigo em cima)
            {
                Laje(raiz, x, y1, 4f);
                Laje(raiz, x + 4f + gap, y1 + passo, 6f);
                paraInimigo.Add((x + 4f + gap + 3f, y1 + passo, 6f));
                x += 4f + gap + 6f;
            }
            else if (tipo == 1)   // ponte comprida
            {
                Laje(raiz, x, y1, 9f);
                paraInimigo.Add((x + 4.5f, y1, 9f));
                x += 9f;
            }
            else                  // saltos: três lajes curtas, a do meio mais alta
            {
                Laje(raiz, x, y1, 3f);
                Laje(raiz, x + 3f + gap, y1 + passo * 0.6f, 3.5f);
                Laje(raiz, x + 6.5f + 2f * gap, y1, 3f);
                x += 9.5f + 2f * gap;
            }
            x += 9f + (float)rng.NextDouble() * 6f;
        }

        // Um inimigo em cada plataforma grande, alternando (o resto continua no chão).
        var livres = Object.FindObjectsByType<EnemyLife>(FindObjectsSortMode.None)
            .Where(e => !e.EhChefe && e.gameObject.activeInHierarchy).ToList();
        for (int i = 0; i < paraInimigo.Count; i += 1)
        {
            if (i % 3 == 2) continue;
            var (cx, topo, larg) = paraInimigo[i];
            var alvo = livres.OrderBy(e => Mathf.Abs(e.transform.position.x - cx)).FirstOrDefault();
            if (alvo == null || Mathf.Abs(alvo.transform.position.x - cx) > 30f) continue;
            livres.Remove(alvo);
            var corpo = alvo.GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger && c.enabled);
            if (corpo == null) continue;
            if (corpo.bounds.size.x > larg * 0.6f) continue;          // grande demais para a laje
            Physics2D.SyncTransforms();
            float folga = alvo.transform.position.y - corpo.bounds.min.y;
            float desloc = alvo.transform.position.x - corpo.bounds.center.x;
            alvo.transform.position = new Vector3(cx + desloc, topo + folga + 0.02f, alvo.transform.position.z);
            EditorUtility.SetDirty(alvo.transform);
            Debug.Log($"[Castelo] {alvo.name} subiu na plataforma em x={cx:0.0}");
        }
    }

    static void Laje(Transform raiz, float x0, float topo, float largura)
    {
        float alt = 5f / Ppu;   // laje fina
        var laje = new GameObject("Plataforma");
        laje.transform.SetParent(raiz);
        laje.layer = LayerMask.NameToLayer("chao");
        Faixa(laje.transform, "Laje", Unico("castelo_plataforma"), x0, x0 + largura, topo - alt, alt, OrdemChao, Color.white);
        foreach (float px in new[] { x0 + 0.6f, x0 + largura - 0.6f })
        {
            var m = Unico("castelo_misula");
            var sr = new GameObject("Misula").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(laje.transform);
            sr.sprite = m; sr.sortingOrder = OrdemChao - 1;
            sr.transform.position = new Vector3(px, topo - alt - m.bounds.size.y, 0f);
        }
        var col = laje.AddComponent<BoxCollider2D>();
        col.offset = new Vector2(x0 + largura / 2f, topo - alt / 2f);
        col.size = new Vector2(largura, alt);
        col.usedByEffector = true;
        var ef = laje.AddComponent<PlatformEffector2D>();
        ef.useOneWay = true; ef.surfaceArc = 160f;
    }
}
