// A plugin window that folds to a small button, the same in all my plugins (TroopLanding has its own, older code for it).
// It starts as the button: click to open, "-" to fold, drag by the dots or the title. Open or folded, and where it stands, is kept in the plugin's config.
// It also takes clicks over the maximised map: the game's interface (Noesis) takes every click that lies over something of its own. While the mouse is over the window, the
// game's own switch for that is set (MouseControlState.setMouseIsOverUIWindow), as the game's debug windows do.
// Each plugin is built with its own copy of this file.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using SeaPower;
using UnityEngine;

namespace Folding
{
    internal class FoldWindow
    {
        static readonly List<FoldWindow> all = new List<FoldWindow>();
        static bool hover; static float hoverNext;

        readonly int id; readonly float wide;
        readonly ConfigEntry<bool> open; readonly ConfigEntry<int> x, y;
        readonly GUI.WindowFunction big, button;
        Rect r; bool flip, moved; int drawn = -10; string small = ""; Action draw;

        // two windows with the same section stand in the same place and open together
        public FoldWindow(ConfigFile config, string section, int id, float wide, int x, int y)
        {
            this.id = id; this.wide = wide;
            open = config.Bind(section, "Open", false, "The window is open. False: only a small button is shown until it is clicked. Changed by clicking in the game.");
            this.x = config.Bind(section, "X", x, "Where the window or its button stands, from the left edge of the screen. Changed by dragging it in the game.");
            this.y = config.Bind(section, "Y", y, "The same, from the top.");
            r = new Rect(this.x.Value, this.y.Value, wide, 10);
            big = n => { if (GUI.Button(new Rect(wide - 26, 1, 22, 16), "-")) flip = true; draw(); GUI.DragWindow(); };
            button = n =>
            {
                GUI.Label(new Rect(5, 3, 14, 22), "::");
                if (GUI.Button(new Rect(20, 3, r.width - 23, 22), small)) flip = true;
                GUI.DragWindow(new Rect(0, 0, 20, 28));
            };
            all.Add(this);
        }

        // from OnGUI. title: of the open window; small: on the button; draw: what is in the open window
        public void Show(string title, string small, Action draw)
        {
            float k = Mathf.Max(1f, Screen.height / 1080f); var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            if (flip && Event.current.type == EventType.Layout) { flip = false; open.Value = !open.Value; r.width = wide; r.height = 10; }      // only here: the drawing has to follow the same layout
            bool held = Input.GetMouseButton(0);
            if (held) moved = true;
            else
            {
                if (moved && (x.Value != (int)r.x || y.Value != (int)r.y)) { x.Value = (int)r.x; y.Value = (int)r.y; }      // once, when the button is let go: each change is written to the file
                moved = false; r.x = x.Value; r.y = y.Value;
            }
            r.x = Mathf.Clamp(r.x, 0, Screen.width / k - 100); r.y = Mathf.Clamp(r.y, 0, Screen.height / k - 60);
            this.small = small; this.draw = draw;
            if (open.Value) r = GUILayout.Window(id, r, big, title, GUILayout.Width(wide));
            else
            {
                r.width = Mathf.Max(128f, GUI.skin.button.CalcSize(new GUIContent(small)).x + 29f); r.height = 28;
                r = GUI.Window(id + 0x100000, r, button, GUIContent.none, GUI.skin.box);
            }
            drawn = Time.frameCount;
            GUI.matrix = old;
        }

        // every frame from Update, also outside a mission: it must be able to let go. null, or what went wrong
        public static string Hover()
        {
            if (all.Count == 0) return null;
            float k = Mathf.Max(1f, Screen.height / 1080f); Vector3 m = Input.mousePosition; var at = new Vector2(m.x / k, (Screen.height - m.y) / k);
            bool shown = false, there = false;
            foreach (var w in all) if (Time.frameCount - w.drawn <= 2) { shown = true; if (w.r.Contains(at)) there = true; }
            bool held = Input.GetMouseButton(0) || Input.GetMouseButton(1), want = held ? hover && shown : there;      // not in the middle of a drag, neither the game's nor ours
            if (want == hover && !(want && Time.unscaledTime > hoverNext)) return null;      // said again now and then, in case the game has reset it
            hover = want; hoverNext = Time.unscaledTime + 0.5f;
            try { if (Singleton<MouseControlState>.InstanceExists(false)) Singleton<MouseControlState>.Instance.setMouseIsOverUIWindow(want); }
            catch (Exception e) { hoverNext = float.MaxValue; return "Mouse over the window: " + e.Message; }
            return null;
        }
    }
}
