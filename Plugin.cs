using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace ChromaUs;

[BepInPlugin("br.chromaus", "ChromaUs", "1.1.0")]
public class Plugin : BasePlugin
{
    public override void Load() => AddComponent<Chroma>();
}

public class Chroma : MonoBehaviour
{
    public Chroma(IntPtr ptr) : base(ptr) { }

    // ajuste aqui se quiser mudar o lugar da entrada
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
    readonly Dictionary<Camera, int> hud = new();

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
            return;
        }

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
            if (item.Key) item.Key.cullingMask = item.Value;
        hud.Clear();
        me.NetTransform.SnapTo(Saida);
    }
}
