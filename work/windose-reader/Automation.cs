using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace WindoseReader
{
    // Local, opt-in observability for script-driven runtime checks. It is inert
    // unless WINDOSE_READER_AUTO names a directory. No game state is modified
    // except through the same Item.Press/Slider actions used by navigation.
    internal static class Automation
    {
        private static bool initialized;
        private static bool active;
        private static string root, commandPath, eventPath, snapshotPath;
        private static readonly List<string> Events = new List<string>();

        internal static bool Active
        {
            get
            {
                Init();
                return active;
            }
        }

        private static void Init()
        {
            if (initialized) return;
            initialized = true;
            try
            {
                string dir = Environment.GetEnvironmentVariable("WINDOSE_READER_AUTO");
                if (string.IsNullOrEmpty(dir)) return;
                root = dir.Trim();
                commandPath = Path.Combine(root, "command.txt");
                eventPath = Path.Combine(root, "events.log");
                snapshotPath = Path.Combine(root, "snapshot.txt");
                Events.Clear();
                active = true;
                Event("PROBE_READY", "instrumented");
            }
            catch
            {
                active = false;
            }
        }

        private static string OneLine(string value)
        {
            if (value == null) return "";
            return value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static void Append(string line)
        {
            Events.Add("t=" + Environment.TickCount.ToString() + " " + line);
            File.WriteAllText(eventPath, string.Join("\n", Events.ToArray()) + "\n");
        }

        internal static void Event(string kind, string detail)
        {
            if (!Active) return;
            try { Append(kind + " " + detail); } catch { }
        }

        internal static void OnSpeech(string text, bool interrupt)
        {
            if (!Active) return;
            try
            {
                Append("SPEECH interrupt=" + (interrupt ? "1" : "0") + " backend=" + (Prism.Name ?? "") + " text=" + OneLine(text));
            }
            catch { }
        }

        internal static void OnReport(string kind, int position, int count, bool moved)
        {
            Event("VIEW", "kind=" + kind + " pos=" + position + "/" + count + " moved=" + (moved ? "1" : "0"));
        }

        internal static Key Poll(Navigator nav)
        {
            if (!Active) return Key.None;
            try
            {
                if (!File.Exists(commandPath)) return Key.None;
                string raw = File.ReadAllText(commandPath).Trim();
                File.WriteAllText(commandPath, "");
                if (raw.Length == 0) return Key.None;
                string[] parts = raw.Split(new char[] { ' ', '\t' }, 2);
                string verb = parts[0].ToUpperInvariant();
                string arg = parts.Length > 1 ? parts[1] : "";
                if (verb == "TEXT")
                {
                    Event("ACK", "TEXT ok=" + (SetInputText(arg) ? "1" : "0"));
                    return Key.None;
                }
                if (verb == "SNAP")
                {
                    Snapshot(nav, false);
                    Event("ACK", "SNAP");
                    return Key.None;
                }
                if (verb == "TREE")
                {
                    Snapshot(nav, true);
                    Event("ACK", "TREE");
                    return Key.None;
                }
                Key key = ParseKey(verb);
                if (key == Key.None)
                {
                    Event("BAD_COMMAND", OneLine(raw));
                    return Key.None;
                }
                Event("COMMAND", verb);
                return key;
            }
            catch (Exception ex)
            {
                Event("PROBE_ERROR", ex.GetType().Name + ":" + OneLine(ex.Message));
                return Key.None;
            }
        }

        private static Key ParseKey(string name)
        {
            switch (name)
            {
                case "UP": return Key.Previous;
                case "DOWN": return Key.Next;
                case "LEFT": return Key.Left;
                case "RIGHT": return Key.Right;
                case "HOME": return Key.First;
                case "END": return Key.Last;
                case "ENTER": case "SPACE": case "Z": return Key.Accept;
                case "ESC": return Key.Back;
                case "R": return Key.Repeat;
                case "REVIEW": return Key.Review;
                case "TAB": return Key.Desktop;
                case "F1": return Key.Help;
                case "F2": return Key.Status;
                case "F3": return Key.Live;
                default: return Key.None;
            }
        }

        private static bool SetInputText(string value)
        {
            TMP_InputField[] inputs = UnityEngine.Object.FindObjectsOfType<TMP_InputField>();
            for (int i = 0; i < inputs.Length; i++)
            {
                TMP_InputField input = inputs[i];
                if (!input || !input.isActiveAndEnabled || !input.gameObject.activeInHierarchy) continue;
                input.text = value;
                return true;
            }
            return false;
        }

        private static void Snapshot(Navigator nav, bool tree)
        {
            var sb = new StringBuilder();
            sb.AppendLine("tick=" + Environment.TickCount.ToString());
            sb.AppendLine("focused=" + Application.isFocused + " runInBackground=" + Application.runInBackground);
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            sb.AppendLine("selected=" + (es && es.currentSelectedGameObject ? es.currentSelectedGameObject.name : "none"));
            DumpRuntime(sb);
            Panel current = GameUI.Current(false);
            DescribePanel(sb, "current", current);
            Panel desktop = GameUI.Current(true);
            if (!object.ReferenceEquals(desktop, current)) DescribePanel(sb, "desktop", desktop);
            if (tree) DumpTree(sb);
            File.WriteAllText(snapshotPath, sb.ToString());
        }

        private static void DumpRuntime(StringBuilder sb)
        {
            try
            {
                Type eventType = GameType("EventManager");
                UnityEngine.Object eventManager = eventType == null ? null : UnityEngine.Object.FindObjectOfType(eventType);
                if (eventManager != null)
                {
                    sb.AppendLine("runtime.executingAction=" + Convert.ToString(Member(eventManager, "executingAction")) +
                        " ending=" + Convert.ToString(Member(eventManager, "nowEnding")) +
                        " midokumushi=" + Convert.ToString(Member(eventManager, "midokumushi")) +
                        " isEventing=" + Convert.ToString(Member(eventManager, "isEventing")) +
                        " inNightBonus=" + Convert.ToString(Member(eventManager, "inNightBonus")) +
                        " isChipGetting=" + ReactiveValue(Member(eventManager, "isChipGetting")) +
                        " isResulting=" + ReactiveValue(Member(eventManager, "isResulting")));
                    ICollection queue = Member(eventManager, "eventQueue") as ICollection;
                    sb.AppendLine("runtime.eventQueue.Count=" + (queue == null ? "null" : queue.Count.ToString()));
                }
                Type statusType = GameType("StatusManager");
                UnityEngine.Object statusManager = statusType == null ? null : UnityEngine.Object.FindObjectOfType(statusType);
                IList statuses = statusManager == null ? null : Member(statusManager, "statuses") as IList;
                if (statuses != null) foreach (object status in statuses)
                {
                    string kind = Convert.ToString(Member(status, "statusType"));
                    if (kind != "DayPart" && kind != "DayIndex" && kind != "Stress" && kind != "Love") continue;
                    sb.AppendLine("runtime.status." + kind + "=" + ReactiveValue(Member(status, "currentValue")));
                }
                Type noteType = GameType("NotificationManager");
                UnityEngine.Object notes = noteType == null ? null : UnityEngine.Object.FindObjectOfType(noteType);
                Transform parent = Member(notes, "NotiferParent") as Transform;
                sb.AppendLine("runtime.notifications=" + (parent == null ? "null" : parent.childCount.ToString()));
            }
            catch (Exception ex)
            {
                sb.AppendLine("runtime.error=" + ex.GetType().Name + ":" + OneLine(ex.Message));
            }
        }

        private static string ReactiveValue(object source)
        {
            return source == null ? "null" : Convert.ToString(Member(source, "Value"));
        }

        private static void DescribePanel(StringBuilder sb, string which, Panel panel)
        {
            sb.AppendLine("== PANEL " + which + " ==");
            if (panel == null) { sb.AppendLine("null"); return; }
            sb.AppendLine("kind=" + panel.Kind);
            sb.AppendLine("title=" + OneLine(panel.Title));
            sb.AppendLine("prompt=" + OneLine(panel.Prompt));
            sb.AppendLine("scope=" + OneLine(panel.Scope));
            sb.AppendLine("allowDesktop=" + panel.AllowDesktop + " back=" + (panel.Back != null));
            sb.AppendLine("items=" + panel.Items.Count);
            for (int i = 0; i < panel.Items.Count; i++)
            {
                Item item = panel.Items[i];
                string type = item.Control == null ? "readonly" : item.Control.GetType().Name;
                sb.AppendLine("item[" + i + "] id=" + item.Id + " type=" + type + " label=" + OneLine(item.Label));
            }
        }

        private static Type GameType(string name)
        {
            return Type.GetType("ngov3." + name + ", Assembly-CSharp");
        }

        private static object Member(object owner, string name)
        {
            if (owner == null) return null;
            if (owner is UnityEngine.Object && !(UnityEngine.Object)owner) return null;
            Type type = owner.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo field = type.GetField(name, flags);
            if (field != null) return field.GetValue(owner);
            PropertyInfo property = type.GetProperty(name, flags);
            return property == null ? null : property.GetValue(owner, null);
        }

        private static void DumpTree(StringBuilder sb)
        {
            sb.AppendLine("== ACTIVE WINDOW TREES ==");
            Type wmType = GameType("WindowManager");
            UnityEngine.Object wm = wmType == null ? null : UnityEngine.Object.FindObjectOfType(wmType);
            IList windows = Member(wm, "WindowList") as IList;
            if (windows == null) { sb.AppendLine("WindowManager/WindowList unavailable"); return; }
            for (int i = windows.Count - 1; i >= 0; i--)
            {
                Component win = windows[i] as Component;
                if (!win || !win.gameObject.activeInHierarchy) continue;
                GameObject root = Member(win, "nakamiApp") as GameObject;
                sb.AppendLine("WINDOW index=" + i + " type=" + win.GetType().Name + " name=" + OneLine(win.name) +
                    " wname=" + OneLine(Convert.ToString(Member(win, "Wname"))) +
                    " appType=" + Convert.ToString(Member(win, "appType")) +
                    " state=" + Convert.ToString(Member(win, "windowState")));
                if (root && root.activeInHierarchy) DumpNode(root.transform, sb, 0);
            }
            GameObject main = GameObject.Find("MainPanel");
            if (main)
            {
                sb.AppendLine("== MAIN PANEL ==");
                DumpNode(main.transform, sb, 0);
            }
        }

        private static void DumpNode(Transform t, StringBuilder sb, int depth)
        {
            if (depth > 30) return;
            var components = new List<string>();
            Component[] all = t.GetComponents<Component>();
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i];
                if (c == null) { components.Add("Missing"); continue; }
                string n = c.GetType().Name;
                if (n == "RectTransform" || n == "CanvasRenderer" || n == "Transform") continue;
                string extra = "";
                TMP_Text tmp = c as TMP_Text;
                if (tmp != null) extra = " text=\"" + Shorten(tmp.text) + "\" enabled=" + tmp.isActiveAndEnabled;
                Text legacy = c as UnityEngine.UI.Text;
                if (legacy != null) extra = " text=\"" + Shorten(legacy.text) + "\" enabled=" + legacy.isActiveAndEnabled + " alpha=" + legacy.color.a;
                Selectable sel = c as Selectable;
                if (sel != null) extra += " interactable=" + sel.IsInteractable() + " enabled=" + sel.isActiveAndEnabled;
                SpriteRenderer sprite = c as SpriteRenderer;
                if (sprite != null && sprite.sprite != null) extra += " sprite=\"" + Shorten(sprite.sprite.name) + "\"";
                Image image = c as Image;
                if (image != null && image.sprite != null) extra += " sprite=\"" + Shorten(image.sprite.name) + "\"";
                if (n == "ActionButton")
                {
                    object status = Member(c, "actionStatus");
                    object bound = Member(c, "_button");
                    CanvasGroup group = Member(c, "_canvas") as CanvasGroup;
                    extra += " actionStatus=" + Convert.ToString(status) + " boundToSelf=" + object.ReferenceEquals(c, bound) +
                        " canvasInteractable=" + (group != null ? group.interactable.ToString() : "null") +
                        " canvasAlpha=" + (group != null ? group.alpha.ToString() : "null");
                }
                components.Add(n + extra);
            }
            sb.Append(' ', depth * 2).Append("- ").Append(OneLine(t.name)).Append(" | ").Append(string.Join(" ; ", components.ToArray())).AppendLine();
            for (int i = 0; i < t.childCount; i++) DumpNode(t.GetChild(i), sb, depth + 1);
        }

        private static string Shorten(string value)
        {
            if (value == null) return "";
            value = value.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\"", "'");
            return value.Length > 240 ? value.Substring(0, 240) + "..." : value;
        }
    }
}
