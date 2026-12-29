using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace ChromaUs;

[BepInPlugin("br.chromaus", "ChromaUs", "1.0.0")]
[BepInProcess("Among Us.exe")]
public class Plugin : BasePlugin
{
    public override void Load() => AddComponent<Chroma>();
}

public class Chroma : MonoBehaviour
{
    public Chroma(IntPtr ptr) : base(ptr) { }

    bool green, noHud, noClip, solo;
    float size = 1f;

    Camera cam;
    CameraClearFlags oldFlags;
    Color oldColor;
    int oldMask;
    Vector3 baseScale;
    PlayerControl scaled;
    readonly List<Camera> hiddenCams = new();

    void LateUpdate()
    {
        var me = PlayerControl.LocalPlayer;
        // só funciona no Freeplay (treino), de propósito
        if (!me || !AmongUsClient.Instance || AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay)
        {
            Restore();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F1)) green = !green;
        if (Input.GetKeyDown(KeyCode.F2)) noHud = !noHud;
        if (Input.GetKeyDown(KeyCode.F3)) noClip = !noClip;
        if (Input.GetKeyDown(KeyCode.F4)) { solo = !solo; if (!solo) ShowOthers(true); }
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) size = Mathf.Min(size + 0.25f, 6f);
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) size = Mathf.Max(size - 0.25f, 0.5f);
        if (Input.GetKeyDown(KeyCode.Alpha0)) size = 1f;

        if (scaled != me) { scaled = me; baseScale = me.transform.localScale; }
        me.transform.localScale = new Vector3(baseScale.x * size, baseScale.y * size, baseScale.z);

        if (me.Collider) me.Collider.enabled = !noClip;
        if (solo) ShowOthers(false);

        ApplyGreen();
        ApplyHud();
    }

    void ApplyGreen()
    {
        if (green)
        {
            if (!cam)
            {
                cam = Camera.main;
                if (!cam) return;
                oldFlags = cam.clearFlags;
                oldColor = cam.backgroundColor;
                oldMask = cam.cullingMask;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 1f, 0f, 1f);
            // desenha só os bonecos: mapa, sombras e tarefas somem
            cam.cullingMask = LayerMask.GetMask("Players", "Ghost");
        }
        else if (cam)
        {
            cam.clearFlags = oldFlags;
            cam.backgroundColor = oldColor;
            cam.cullingMask = oldMask;
            cam = null;
        }
    }

    void ApplyHud()
    {
        if (noHud)
        {
            foreach (var c in Camera.allCameras)
            {
                if (c == Camera.main) continue;
                c.enabled = false;
                hiddenCams.Add(c);
            }
        }
        else if (hiddenCams.Count > 0)
        {
            foreach (var c in hiddenCams) if (c) c.enabled = true;
            hiddenCams.Clear();
        }
    }

    void ShowOthers(bool show)
    {
        var all = PlayerControl.AllPlayerControls;
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            if (p && p != PlayerControl.LocalPlayer) p.Visible = show;
        }
    }

    // saiu do Freeplay: zera tudo
    void Restore()
    {
        green = noHud = noClip = solo = false;
        size = 1f;
        scaled = null;
        ApplyGreen();
        ApplyHud();
    }
}
