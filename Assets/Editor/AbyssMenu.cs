using Abyss;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static partial class AbyssBuilder
{
    static readonly Color Ink = new(.013f,.016f,.022f);
    static readonly Color Paper = new(.93f,.94f,.94f);
    static readonly Color Signal = new(.92f,.24f,.19f);

    static void Interface(GameFlow flow, FadingPlatform[] platforms)
    {
        var canvasObject = new GameObject("05  Interface", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,800);
        scaler.matchWidthOrHeight = .15f;
        var canvas = (RectTransform)canvasObject.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var start = ScreenPanel(canvas, "Start Screen", "A B Y S S", .71f);
        ButtonAt(start, "PLAY", -23, flow.Play);
        ButtonAt(start, "QUIT", -74, flow.Quit);
        Label(start, "Controls", "WASD   MOVE     /     MOUSE   LOOK     /     SPACE   JUMP     /     ESC   PAUSE",
            16, new Vector2(760,40), new Vector2(0,-164), new Color(.74f,.77f,.78f));

        var pause = ScreenPanel(canvas, "Pause Screen", "P A U S E D", .82f);
        ButtonAt(pause, "RESUME", -23, flow.Play);
        ButtonAt(pause, "RESTART", -74, flow.Restart);
        ButtonAt(pause, "QUIT", -125, flow.Quit);

        var finish = ScreenPanel(canvas, "Completion Screen", "ABYSS COMPLETE", .91f);
        var result = Label(finish, "Run statistics", "", 23, new Vector2(650,44), new Vector2(0,42), Paper);
        ButtonAt(finish, "RESTART", -23, flow.Restart);
        ButtonAt(finish, "QUIT", -74, flow.Quit);

        var hud = Rect("HUD", canvas, Vector2.zero, Vector2.zero);
        Stretch(hud);
        var blackout = Rect("Death fade", hud, Vector2.zero, Vector2.zero);
        Stretch(blackout);
        var flash = blackout.gameObject.AddComponent<CanvasGroup>();
        flash.alpha = 0f;
        flash.blocksRaycasts = false;
        Fill(blackout, Color.black);

        Fill(Rect("Reticle", hud, new Vector2(5,5), Vector2.zero), new Color(.96f,.97f,.98f,.78f));
        var notice = Label(hud, "Notice", "", 17, new Vector2(620,36), new Vector2(0,104), Paper);
        Anchor(notice.rectTransform, new Vector2(.5f,0));
        var stats = Label(hud, "Run HUD", "00:00     /     DEATHS  00", 17, new Vector2(329,44), new Vector2(-189,-44), Paper);
        stats.alignment = TextAnchor.MiddleRight;
        Anchor(stats.rectTransform, Vector2.one);
        var shade = stats.gameObject.AddComponent<Outline>();
        shade.effectColor = new Color(0,0,0,.7f);

        var plaque = Rect("Zone announcement", hud, new Vector2(560,63), new Vector2(0,-107));
        Anchor(plaque, new Vector2(.5f,1));
        var titleFade = plaque.gameObject.AddComponent<CanvasGroup>();
        titleFade.alpha = 0f;
        var zone = Label(plaque, "Zone title", "", 28, new Vector2(550,52), Vector2.zero, Paper);
        Fill(Rect("Zone rule", plaque, new Vector2(36,2), new Vector2(0,29)), Signal);

        flow.Configure(start.gameObject, pause.gameObject, finish.gameObject, hud.gameObject, notice, result,
            stats, zone, titleFade, flash, platforms);
        pause.gameObject.SetActive(false);
        finish.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
    }

    static void Anchor(RectTransform rect, Vector2 at) => rect.anchorMin = rect.anchorMax = at;

    static RectTransform ScreenPanel(RectTransform canvas, string name, string title, float opacity)
    {
        var panel = Rect(name, canvas, Vector2.zero, Vector2.zero);
        Stretch(panel);
        Fill(panel, new Color(Ink.r,Ink.g,Ink.b,opacity));
        Fill(Rect("Signal rule", panel, new Vector2(42,2), new Vector2(0,196)), Signal);
        Label(panel, "Title", title, 80, new Vector2(980,107), new Vector2(0,117), Paper);
        Fill(Rect("Divider", panel, new Vector2(256,1), new Vector2(0,62)), new Color(.7f,.74f,.78f,.22f));
        return panel;
    }

    static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void ButtonAt(RectTransform panel, string caption, float y, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(caption, panel, new Vector2(256,49), new Vector2(0,y));
        var target = Fill(rect, new Color(.07f,.075f,.085f,.68f));
        target.raycastTarget = true;
        var rule = Fill(Rect("Underline", rect, new Vector2(254,1), new Vector2(0,-23)), Signal);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rule;
        button.colors = new ColorBlock
        {
            normalColor = new Color(.4f,.4f,.4f,.52f),
            highlightedColor = Color.white,
            selectedColor = Color.white,
            pressedColor = new Color(.8f,.8f,.8f),
            disabledColor = new Color(.3f,.3f,.3f,.4f),
            colorMultiplier = 1,
            fadeDuration = .18f
        };
        UnityEventTools.AddPersistentListener(button.onClick, action);
        Label(rect, "Text", caption, 19, rect.sizeDelta, Vector2.zero, Paper);
    }
}
