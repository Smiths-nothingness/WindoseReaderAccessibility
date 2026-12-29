using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace WindoseReader
{
    public sealed class Navigator : MonoBehaviour
    {
        private static Navigator instance;
        private readonly Focus focus = new Focus();
        private readonly CaptionBuffer captions = new CaptionBuffer();
        private readonly TransformationDescription describing = new TransformationDescription();
        private readonly TextEditFeedback editFeedback = new TextEditFeedback();
        private TMP_InputField editField;
        private EventSystem captured;
        private bool desktop, moved;
        private float refreshAt;
        private int listId, option;
        private string previousLabel = "";

        internal static void Install()
        {
            if (instance) return;
            var host = new GameObject("WindoseReader");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<Navigator>();
        }
        private static Key InputKey()
        {
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) return Key.None;
            if (Input.GetKeyDown(KeyCode.F1)) return Key.Help;
            if (Input.GetKeyDown(KeyCode.F2)) return Key.Status;
            if (Input.GetKeyDown(KeyCode.F3)) return Key.Live;
            if (Input.GetKeyDown(KeyCode.R)) return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? Key.Review : Key.Repeat;
            if (Input.GetKeyDown(KeyCode.Escape)) return Key.Back;
            if (Input.GetKeyDown(KeyCode.Tab)) return Key.Desktop;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z)) return Key.Accept;
            if (Input.GetKeyDown(KeyCode.Home)) return Key.First;
            if (Input.GetKeyDown(KeyCode.End)) return Key.Last;
            if (Input.GetKeyDown(KeyCode.UpArrow)) return Key.Previous;
            if (Input.GetKeyDown(KeyCode.DownArrow)) return Key.Next;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) return Key.Left;
            if (Input.GetKeyDown(KeyCode.RightArrow)) return Key.Right;
            return Key.None;
        }
        private static bool Editing(EventSystem es)
        {
            if (!es || !es.currentSelectedGameObject) return false;
            var selected = es.currentSelectedGameObject;
            var tmp = selected.GetComponentInParent<TMP_InputField>();
            var plain = selected.GetComponentInParent<InputField>();
            return (tmp && tmp.isFocused) || (plain && plain.isFocused);
        }
        private static EditOp EditCommand()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (ctrl && !shift && !alt)
            {
                if (Input.GetKeyDown(KeyCode.A)) return EditOp.SelectAll;
                if (Input.GetKeyDown(KeyCode.C)) return EditOp.Copy;
                if (Input.GetKeyDown(KeyCode.X)) return EditOp.Cut;
                if (Input.GetKeyDown(KeyCode.V)) return EditOp.Paste;
            }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                Input.GetKeyDown(KeyCode.Home) || Input.GetKeyDown(KeyCode.End) ||
                Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.PageDown)) return EditOp.Navigate;
            return EditOp.None;
        }
        private static string ClipboardText()
        {
            try { return GUIUtility.systemCopyBuffer ?? ""; }
            catch (Exception) { return ""; }
        }
        private static void SetClipboardText(string value)
        {
            try { GUIUtility.systemCopyBuffer = value ?? ""; }
            catch (Exception) { }
        }
        // Leave pointer events enabled. Suppress duplicate native navigation only
        // while our virtual cursor owns a screen and restore the previous state.
        private void Release()
        {
            if (captured) captured.sendNavigationEvents = true;
            captured = null;
        }
        private void OnDisable() { Release(); Speech.Browsing = false; }
        private void LateUpdate()
        {
            try
            {
                bool probe = Automation.Active;
                if (Application.isFocused || probe)
                {
                    string completed = captions.Observe(GameUI.LiveCaptionText(), Time.unscaledTime);
                    if (completed != null) Speech.Caption(completed);
                    bool dark;
                    float seconds;
                    if (GameUI.BankPlaying(out dark, out seconds))
                    {
                        string cue = describing.Observe(true, dark, seconds);
                        if (cue != null) Speech.Caption(cue);
                    }
                    else describing.Reset();
                }
                else
                {
                    captions.Reset();
                    describing.Reset();
                }
                var es = EventSystem.current;
                if (!probe && Application.isFocused && Editing(es))
                {
                    Release(); Speech.Browsing = false;
                    var selected = es.currentSelectedGameObject;
                    var tmp = selected ? selected.GetComponentInParent<TMP_InputField>() : null;
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        if (tmp) tmp.DeactivateInputField();
                        editFeedback.Reset(); editField = null;
                        previousLabel = Reader.PasswordField(tmp ? tmp.text : "");
                        Speech.Speak(Loc.T("login.input_ended", previousLabel), true);
                    }
                    else if (tmp)
                    {
                        if (editField != tmp) { editField = tmp; editFeedback.Reset(); }
                        if (Input.GetKeyDown(KeyCode.F1)) Speech.Speak(Loc.T("login.hint"), true);
                        string clipboardWrite;
                        string feedback = editFeedback.Observe(tmp.text, tmp.selectionStringAnchorPosition, tmp.selectionStringFocusPosition,
                            ClipboardText(), EditCommand(), out clipboardWrite);
                        if (clipboardWrite != null) SetClipboardText(clipboardWrite);
                        if (!string.IsNullOrEmpty(feedback)) Speech.Speak(feedback, true);
                    }
                    else { editFeedback.Reset(); editField = null; }
                    return;
                }
                editFeedback.Reset(); editField = null;
                if (!probe && (!Application.isFocused || Editing(es))) { Release(); Speech.Browsing = false; return; }
                Key key = probe ? Automation.Poll(this) : InputKey();
                if (key == Key.None && Time.unscaledTime < refreshAt) return;
                refreshAt = Time.unscaledTime + .2f;
                if (key == Key.Status) { Speech.Speak(GameUI.StatusReport()); return; }
                if (key == Key.Live) { Speech.Speak(GameUI.LiveReport()); return; }
                if (ReviewKey(key)) return;
                var panel = GameUI.Current(desktop);
                if (!panel.AllowDesktop) desktop = false;
                if (key == Key.Desktop && panel.AllowDesktop)
                {
                    desktop = !desktop;
                    panel = GameUI.Current(desktop);
                    key = Key.Repeat;
                }
                if (captured != es || panel.Items.Count == 0) Release();
                if (es && es.sendNavigationEvents && panel.Items.Count > 0)
                {
                    captured = es; es.sendNavigationEvents = false;
                }
                // Choices are built in one batch before the next frame. Do not
                // queue the whole batch while the conversation owns the cursor.
                Speech.Browsing = panel.Kind == "Chat" || panel.Kind == "Choices";
                Browse(panel, key);
            }
            catch (Exception ex)
            {
                Release(); Speech.Browsing = false;
                Speech.Fault(ex.GetType().Name);
                refreshAt = Time.unscaledTime + 1f;
            }
        }
        private static bool ReviewKey(Key key)
        {
            var review = Speech.History;
            if (!review.Active && key != Key.Review) return false;
            if (key == Key.None) return true;
            if (review.Active && (key == Key.Back || key == Key.Repeat || key == Key.Review))
            {
                review.Close(); Speech.Speak(Loc.T("review.exit")); return true;
            }
            if (key == Key.Help) Speech.Speak(Loc.T("review.help"));
            else
            {
                bool entering = !review.Active;
                string line = review.Read(key);
                Speech.Speak(entering ? Loc.T("review.prefix", line) : line);
            }
            return true;
        }
        private static string Help(Panel panel, Item item, bool list)
        {
            if (list) return Loc.T("help.list");
            string info = Loc.T("punct.heading", panel.Title);
            if (item != null)
            {
                if (!string.IsNullOrEmpty(item.Hint)) info += item.Hint;
                else
                {
                    info += Loc.T("help.steps");
                    if (item.Slider) info += Loc.T("help.slider");
                    else if (item.List) info += Loc.T("help.list_control");
                    else info += Loc.T(item.Press != null ? "help.press" : "help.readonly");
                }
            }
            if (panel.Back != null) info += Loc.T("help.back");
            if (panel.AllowDesktop) info += Loc.T("help.desktop");
            return info + Loc.T("help.global");
        }
        private void Speak(Panel p, string text, bool interrupt)
        {
            if (Speech.Speak(text, interrupt)) Speech.Report(p.Kind, focus.Index + 1, p.Items.Count, moved);
        }
        private void Browse(Panel p, Key key)
        {
            if (p.Kind == "Transformation") return;
            bool changed = focus.Sync(p.Scope, p.Ids);
            if (changed) listId = 0;
            Item item = focus.Index < 0 ? null : p.Items[focus.Index];
            if (item == null || !item.List || item.Id != listId) listId = 0;
            if (key == Key.Help) { Speak(p, Help(p, item, listId != 0), true); return; }
            if (listId != 0)
            {
                if (key == Key.None) return;
                int count = item.List.options.Count;
                option = Focus.Step(option, count, key, false);
                if (key == Key.Back || count == 0) { listId = 0; Speak(p, Loc.T("list.cancelled", item.Label), true); }
                else if (key == Key.Accept)
                {
                    listId = 0;
                    string choice = item.Option(option);
                    item.List.value = option;
                    Speak(p, Loc.T("list.selected", choice), true);
                }
                else Speak(p, Focus.Describe(item.Option(option)), true);
                return;
            }
            if (key == Key.Back && !changed)
            {
                if (p.Back == null) Speech.Speak(Loc.T("nav.no_back"));
                else { p.Back(); refreshAt = 0; }
                return;
            }
            if (item == null)
            {
                if (changed || key == Key.Repeat)
                {
                    string period = Loc.T("punct.period");
                    string intro = Loc.T("punct.heading", p.Title) + p.Prompt.Trim();
                    if (intro.Length > 0 && !intro.EndsWith(period)) intro += period;
                    Speak(p, intro, true);
                }
                else if (key != Key.None) Speech.Speak(Loc.T("punct.heading", p.Title) + (Speech.History.Last.Length > 0 ? Speech.History.Last : Loc.T("nav.waiting")));
                return;
            }
            if (!changed && (key == Key.Left || key == Key.Right) && item.Slider)
            {
                var s = item.Slider;
                float step = (s.maxValue - s.minValue) / 20f;
                if (s.wholeNumbers) step = Mathf.Max(1, Mathf.Round(step));
                s.value = Mathf.Clamp(s.value + (key == Key.Left ? -step : step), s.minValue, s.maxValue);
                Speak(p, item.Label, true); previousLabel = item.Label; return;
            }
            if (!changed && key == Key.Accept)
            {
                if (item.List && item.List.options.Count > 0)
                {
                    listId = item.Id; option = item.List.value;
                    Speak(p, Loc.T("list.expanded", item.Option(option)), true);
                }
                else if (item.Press != null)
                {
                    desktop = false;
                    item.Press(); refreshAt = 0;
                }
                else Speak(p, item.Slider ? Loc.T("nav.slider", item.Label) : item.Label, true);
                return;
            }
            bool direction = key >= Key.Previous && key <= Key.Last;
            if (direction)
            {
                int before = focus.Index;
                focus.Move(key, p.Ids);
                moved |= before != focus.Index;
                item = p.Items[focus.Index];
            }
            string label = item.Label;
            if (!changed && key == Key.None && label == previousLabel) return;
            previousLabel = label;
            string prompt = p.Prompt.Trim();
            if (changed && key != Key.Repeat && p.Kind == "Dialog") prompt = Speech.FreshDialog(prompt);
            string heading = changed || key == Key.Repeat
                ? Loc.T("punct.heading", p.Title) + prompt + (prompt.Length > 0 ? " " : "")
                : "";
            Speak(p, heading + Focus.Describe(label), key != Key.None);
        }
    }
}
