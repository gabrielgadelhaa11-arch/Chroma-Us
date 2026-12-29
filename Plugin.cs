using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
 
namespace ChromaUs;
 
[BepInPlugin("br.chromaus", "ChromaUs", "1.2.0")]
public class Plugin : BasePlugin
{
    public override void Load() => AddComponent<Chroma>();
}
 
public class Chroma : MonoBehaviour
{
    public Chroma(IntPtr ptr) : base(ptr) { }
 
    // ajuste aqui se quiser mudar o lugar do buraco
    static readonly Vector2 Entrada = new(9.3f, -13.5f);
    static readonly Vector2 Saida = new(9.3f, -12.0f);
    static readonly Vector2 SalaVerde = new(100f, 100f);
 
    bool dentro;
    float size = 1f;
    Vector3 baseScale;
    Camera cam;
    CameraClearFlags oldFlags;
    Color oldColor;
    int oldMask;
    GameObject buraco;
    readonly Dictionary<Camera, int> hud = new();
    readonly List<GameObject> nomes = new();
 
    void LateUpdate()
    {
        var me = PlayerControl.LocalPlayer;
        if (!me || !AmongUsClient.Instance || !ShipStatus.Instance ||
            AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay ||
            ShipStatus.Instance.Type != ShipStatus.MapType.Ship)
        {
            dentro = false;
            cam = null;
            hud.Clear();
            nomes.Clear();
            return;
        }
 
        if (!buraco) CriarBuraco();
 
        if (!dentro)
        {
            if (Vector2.Distance(me.GetTruePosition(), Entrada) < 0.6f) Entrar(me);
            return;
        }
 
        // toque no alto da tela: esquerda diminui, meio sai, direita aumenta
        if (Input.GetMouseButtonDown(0))
        {
            float x = Input.mousePosition.x / Screen.width;
            float y = Input.mousePosition.y / Screen.height;
            if (y > 0.75f && x > 0.25f && x < 0.75f)
            {
                if (x < 0.42f) size = Mathf.Max(size - 0.5f, 1f);
                else if (x > 0.58f) size = Mathf.Min(size + 0.5f, 6f);
                else { Sair(me); return; }
            }
        }
 
        me.transform.localScale = new Vector3(baseScale.x * size, baseScale.y * size, baseScale.z);
 
        // some com o nome (e o texto de daltonico)
        foreach (var texto in me.GetComponentsInChildren<TMPro.TextMeshPro>())
        {
            nomes.Add(texto.gameObject);
            texto.gameObject.SetActive(false);
        }
 
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 1f, 0f, 1f);
        cam.cullingMask = LayerMask.GetMask("Players", "Ghost");
 
        // esconde a interface sem desligar (o joystick continua funcionando)
        foreach (var c in Camera.allCameras)
        {
            if (c == cam) continue;
            if (!hud.ContainsKey(c)) hud[c] = c.cullingMask;
            c.cullingMask = 0;
        }
    }
 
    void CriarBuraco()
    {
        var tex = new Texture2D(64, 40);
        for (int x = 0; x < 64; x++)
        {
            for (int y = 0; y < 40; y++)
            {
                float dx = (x - 31.5f) / 32f;
                float dy = (y - 19.5f) / 20f;
                float d = dx * dx + dy * dy;
                // meio preto, borda cinza, resto transparente
                var cor = d < 0.65f ? Color.black : d < 1f ? Color.gray : Color.clear;
                tex.SetPixel(x, y, cor);
            }
        }
        tex.Apply();
 
        buraco = new GameObject("BuracoVerde");
        buraco.layer = LayerMask.NameToLayer("Ship");
        buraco.transform.position = new Vector3(Entrada.x, Entrada.y, Entrada.y / 1000f + 0.001f);
        var sr = buraco.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 64, 40), new Vector2(0.5f, 0.5f), 64f);
    }
 
    void Entrar(PlayerControl me)
    {
        cam = Camera.main;
        if (!cam) return;
        oldFlags = cam.clearFlags;
        oldColor = cam.backgroundColor;
        oldMask = cam.cullingMask;
        baseScale = me.transform.localScale;
        size = 2f;
        dentro = true;
        me.NetTransform.SnapTo(SalaVerde);
    }
 
    void Sair(PlayerControl me)
    {
        dentro = false;
        me.transform.localScale = baseScale;
        cam.clearFlags = oldFlags;
        cam.backgroundColor = oldColor;
        cam.cullingMask = oldMask;
        foreach (var item in hud)
        {
            if (item.Key) item.Key.cullingMask = item.Value;
        }
        hud.Clear();
        foreach (var nome in nomes)
        {
            if (nome) nome.SetActive(true);
        }
        nomes.Clear();
        me.NetTransform.SnapTo(Saida);
    }
}
