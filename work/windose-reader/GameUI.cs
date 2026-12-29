using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Obj = UnityEngine.Object;

namespace WindoseReader
{
    internal sealed class Item
    {
        internal int Id;
        internal string Name;
        internal Selectable Control;
        internal Action Press;
        internal string Hint;
        internal Slider Slider { get { return Control as Slider; } }
        internal TMP_Dropdown List { get { return Control as TMP_Dropdown; } }
        internal string Label
        {
            get
            {
                if (Slider) return Loc.T("item.slider", Name, Mathf.RoundToInt(Slider.normalizedValue * 100));
                if (List) return Loc.T("item.list", Name, Option(List.value));
                var toggle = Control as Toggle;
                if (toggle) return Loc.T(toggle.isOn ? "item.checked" : "item.unchecked", Name);
                return Name;
            }
        }
        internal string Option(int n)
        {
            if (n < 0 || n >= List.options.Count) return Loc.T("common.no_options");
            return Reader.Clean(List.options[n].text);
        }
    }

    internal sealed class Panel
    {
        internal readonly string Kind, Title, Scope;
        internal readonly List<Item> Items = new List<Item>();
        internal readonly List<int> Ids = new List<int>();
        internal string Prompt = "";
        internal bool AllowDesktop;
        internal Action Back;
        internal Panel(string kind, string title, Component owner)
        {
            Kind = kind; Title = title;
            Scope = kind + (owner ? owner.GetInstanceID().ToString() : "");
        }
        internal void Add(Item item)
        {
            if (Ids.Contains(item.Id)) return;
            Items.Add(item); Ids.Add(item.Id);
        }
        internal void Add(Selectable s, string name, bool back = false)
        {
            if (!GameUI.Available(s)) return;
            var button = s as Button;
            var toggle = s as Toggle;
            Action press = null;
            if (button)
            {
                // Some action tiles (e.g. Sleep choices) attach an ActionButton
                // command handler whose UniRx click subscription is not fired by
                // offline Button.onClick.Invoke. Use its own public OnCommand.
                Component actionButton = null;
                foreach (Component part in button.GetComponents<Component>())
                    if (part.GetType().Name == "ActionButton") { actionButton = part; break; }
                MethodInfo onCommand = actionButton == null ? null : actionButton.GetType().GetMethod("OnCommand", BindingFlags.Public | BindingFlags.Instance);
                if (onCommand != null)
                    press = delegate
                    {
                        if (GameUI.Available(button) && Convert.ToString(GameUI.Member(actionButton, "actionStatus")) == "Executable")
                            onCommand.Invoke(actionButton, null);
                    };
                else
                    press = delegate { if (GameUI.Available(button)) button.onClick.Invoke(); };
            }
            else if (toggle) press = delegate { if (GameUI.Available(toggle)) toggle.isOn = !toggle.isOn; };
            else if (!(s is Slider) && !(s is TMP_Dropdown)) return;
            if (string.IsNullOrEmpty(name)) name = GameUI.Text(s);
            if (string.IsNullOrEmpty(name)) name = Loc.T("item.unnamed_button", Items.Count + 1);
            Add(new Item { Id = s.GetInstanceID(), Name = name, Control = s, Press = press });
            if (back && button) Back = press;
        }
        internal void Field(Component owner, string field, string fallback, bool back = false)
        {
            var control = GameUI.Member(owner, field) as Selectable;
            if (!control) return;
            string label = GameUI.Text(control);
            Add(control, label.Length > 0 ? label : fallback, back);
        }
    }

    // Only the active screen owns focus. The bridge has no compile-time dependency
    // on Assembly-CSharp, so the patched assembly never needs a circular reference.
    internal static class GameUI
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly Dictionary<string, Type> types = new Dictionary<string, Type>();
        private static readonly Dictionary<string, Component> instances = new Dictionary<string, Component>();
        private static Type GameType(string name)
        {
            Type type;
            if (!types.TryGetValue(name, out type)) types[name] = type = Type.GetType("ngov3." + name + ", Assembly-CSharp");
            return type;
        }
        private static Component Find(string name)
        {
            Component result;
            if (instances.TryGetValue(name, out result) && result && result.gameObject.activeInHierarchy) return result;
            Type type = GameType(name);
            return instances[name] = type == null ? null : Obj.FindObjectOfType(type) as Component;
        }
        internal static object Member(object owner, string name)
        {
            if (owner == null || (owner is Obj && !(Obj)owner)) return null;
            Type type = owner.GetType();
            var field = type.GetField(name, Flags);
            if (field != null) return field.GetValue(owner);
            var property = type.GetProperty(name, Flags);
            return property == null ? null : property.GetValue(owner, null);
        }
        private static void Invoke(Component c, string method)
        {
            if (c) c.GetType().GetMethod(method, Flags).Invoke(c, null);
        }
        private static bool Visible(Component c)
        {
            if (!c || !c.gameObject.activeInHierarchy) return false;
            foreach (var group in c.GetComponentsInParent<CanvasGroup>())
            {
                if (!group.enabled) continue;
                if (group.alpha < .05f || !group.interactable) return false;
                if (group.ignoreParentGroups) break;
            }
            var canvas = c.GetComponentInParent<Canvas>();
            return !canvas || canvas.isActiveAndEnabled;
        }
        internal static bool Available(Selectable s)
        {
            return s && s.isActiveAndEnabled && s.IsInteractable() && Visible(s);
        }
        internal static string Text(Component root)
        {
            if (!root) return "";
            foreach (var t in root.GetComponentsInChildren<TMP_Text>())
            {
                if (!t.isActiveAndEnabled || t.alpha < .05f) continue;
                string label = Reader.Clean(t.text);
                if (label.Length > 0) return label;
            }
            var legacy = root.GetComponentInChildren<UnityEngine.UI.Text>();
            return legacy && legacy.enabled ? Reader.Clean(legacy.text) : "";
        }
        private static string Label(Component owner, string field)
        {
            return Text(Member(owner, field) as Component);
        }
        private static Panel Login(Component boot)
        {
            if (!boot) return null;
            if (Visible(Member(boot, "Caution") as Component))
            {
                var p = new Panel("Confirm", Loc.T("common.confirm"), boot);
                p.Prompt = Label(boot, "Caution_Header") + " " + Label(boot, "Caution_Nakami");
                p.Field(boot, "Ok", Loc.T("common.ok")); p.Field(boot, "Cancel", Loc.T("common.cancel"), true);
                return p;
            }
            if (Visible(Member(boot, "ChooseDay") as Component))
            {
                var p = new Panel("Dates", Loc.T("date.title"), boot);
                p.Add(Member(boot, "days") as TMP_Dropdown, Loc.T("date.field"));
                p.Field(boot, "StartButton", Loc.T("date.start")); p.Field(boot, "NewAccount", Loc.T("date.new_account"));
                p.Field(boot, "Back", Loc.T("common.back"), true);
                return p;
            }
            if (Visible(Member(boot, "ChooseUser") as Component))
            {
                var p = new Panel("Accounts", Loc.T("accounts.title"), boot);
                for (int i = 1; i <= 3; i++)
                {
                    var b = Member(boot, "Data" + i) as Button;
                    string text = Text(b);
                    p.Add(b, Loc.T("accounts.save_slot", i) + (text.Length == 0 ? "" : Loc.T("accounts.save_suffix", text)));
                }
                var settings = Member(boot, "openControlPanel") as Component;
                if (settings) p.Add(settings.GetComponentInChildren<Button>(), Loc.T("common.settings"));
                foreach (var shortcut in boot.gameObject.GetComponentsInChildren(GameType("Shortcut_boot"), false))
                    p.Add(Member(shortcut, "_shortcut") as Button,
                        Focus.ShortcutName(Text(shortcut), Convert.ToString(Member(shortcut, "appType"))));
                return p;
            }
            foreach (string step in new[] { "Bios", "Splash" })
            {
                var splash = Member(boot, step) as CanvasGroup;
                if (!splash || !splash.gameObject.activeInHierarchy || splash.alpha < .1f) continue;
                var p = new Panel(step, Loc.T("splash.title"), splash);
                string action = "onClick" + step;
                p.Add(new Item { Id = splash.GetInstanceID(), Name = Loc.T("common.continue"), Press = delegate { Invoke(boot, action); } });
                return p;
            }
            return null;
        }
        private static Panel Settings(Component view)
        {
            var p = new Panel("Settings", Loc.T("settings.title"), view);
            p.Add(Member(view, "_bgmValueSlider") as Slider, Loc.T("settings.bgm"));
            p.Add(Member(view, "_seValueSlider") as Slider, Loc.T("settings.sfx"));
            string[] fields = { "_jp", "_en", "_cn", "_ko", "_tw", "_vn", "_fr", "_it", "_ge", "_sp", "_ru",
                "_max", "_equal", "_windowed", "_vibrationOn", "_vibrationOff" };
            string[] names = { Loc.T("language.japanese"), Loc.T("language.english"), Loc.T("language.chinese_simplified"),
                Loc.T("language.korean"), Loc.T("language.chinese_traditional"), Loc.T("language.vietnamese"), Loc.T("language.french"),
                Loc.T("language.italian"), Loc.T("language.german"), Loc.T("language.spanish"), Loc.T("language.russian"),
                Loc.T("settings.fullscreen"), Loc.T("settings.native_size"), Loc.T("settings.windowed"),
                Loc.T("settings.vibration_on"), Loc.T("settings.vibration_off") };
            for (int i = 0; i < fields.Length; i++) p.Add(Member(view, fields[i]) as Toggle, names[i]);
            p.Field(view, "_submitButton", Loc.T("common.ok")); p.Field(view, "_dismissButton", Loc.T("common.cancel"), true);
            return p;
        }
        private static Panel Menu(Component menu)
        {
            var p = new Panel("Menu", Loc.T("menu.title"), menu);
            p.Field(menu, "_newGameButton", Loc.T("common.new_game")); p.Field(menu, "_loadGameButton", Loc.T("common.load"));
            p.Field(menu, "_myPictureButton", Loc.T("common.my_pictures")); p.Field(menu, "_controllPanelButton", Loc.T("common.settings"));
            p.Field(menu, "_controllerGuideButton", Loc.T("common.guide")); p.Field(menu, "_rebootButton", Loc.T("common.restart"));
            p.Field(menu, "_shutDownButton", Loc.T("common.shutdown"));
            p.Back = delegate { Invoke(menu, "OnHide"); };
            return p;
        }
        private static Panel Desktop()
        {
            var p = new Panel("Desktop", Loc.T("desktop.title"), null);
            p.Field(Find("StartButton"), "_startButton", Loc.T("desktop.start_menu"));
            foreach (Component icon in Obj.FindObjectsOfType(GameType("Shortcut")))
                p.Add(Member(icon, "_shortcut") as Button,
                    Focus.ShortcutName(Label(icon, "label"), Convert.ToString(Member(icon, "appType"))));
            foreach (Component task in Obj.FindObjectsOfType(GameType("TaskButton")))
                p.Add(Member(task, "button") as Button, Label(task, "_title"));
            p.AllowDesktop = true;
            return p;
        }
        private static Panel Pictures(GameObject root, Component controller)
        {
            var p = new Panel("Pictures", Loc.T("common.my_pictures"), controller);
            p.AllowDesktop = true;
            var chooseFolder = Member(controller, "chooseFolder") as GameObject;
            var pictureView = Member(controller, "pictureView") as GameObject;
            var folderType = GameType("PictureFolder");
            var contentType = GameType("MyPictureContentView");

            // PictureFolder.label is a sibling of PictureFolder.button, so the
            // generic selectable scan cannot see it through the button. Read the
            // real label from the owner instead of exposing "按钮 N".
            if (chooseFolder && chooseFolder.activeInHierarchy && folderType != null)
                foreach (Component folder in chooseFolder.GetComponentsInChildren(folderType, false))
                {
                    var button = Member(folder, "button") as Button;
                    string label = Reader.Clean(Convert.ToString(Member(folder, "labelStr")));
                    if (label.Length == 0) label = Text(Member(folder, "label") as Component);
                    p.Add(button, label);
                }

            // MyPictureContentView keeps the title beside the image button. Use
            // the content title first, then the displayed title/file name, so
            // image cells retain a useful name even when the button has no text.
            if (pictureView && pictureView.activeInHierarchy && contentType != null)
                foreach (Component cell in pictureView.GetComponentsInChildren(contentType, false))
                {
                    var button = Member(cell, "_picture") as Button;
                    var content = Member(cell, "_content");
                    string label = Reader.Clean(Convert.ToString(Member(content, "Title")));
                    if (label.Length == 0) label = Text(Member(cell, "_title") as Component);
                    if (label.Length == 0) label = Reader.Clean(Convert.ToString(Member(content, "FileName")));
                    p.Add(button, label);
                }

            p.Field(controller, "returnButton", Loc.T("common.back"), true);
            return p;
        }

        private static Panel Window(Component win, GameObject root)
        {
            Component pictureController = root.GetComponentInChildren(GameType("MyPictureController_Sprit"));
            if (pictureController) return Pictures(root, pictureController);
            Component poketter = root.GetComponentInChildren(GameType("PoketterView")) ??
                                 root.GetComponentInChildren(GameType("PoketterView2D"));
            if (poketter) return Poketter(root, poketter);
            var chooser = root.GetComponentInChildren(GameType("NetachipChooser"));
            if (chooser) return Topics(chooser);
            Component webcam = root.GetComponentInChildren(GameType("App_Webcam"));
            if (webcam) return Webcam(webcam);
            Component settings = root.GetComponentInChildren(GameType("ControllPanelView"));
            if (settings) return Settings(settings);
            foreach (string name in new[] { "adieuDialog", "HakkyoDialog", "RebootDialog", "ShutDownDialog", "TimePassDialog", "sayonalastDialog", "EndingDialog" })
            {
                var dialog = root.GetComponentInChildren(GameType(name));
                if (!dialog) continue;
                var modal = new Panel("Dialog", Loc.T("dialog.title"), dialog);
                modal.Prompt = Label(dialog, "_notionText");
                modal.Field(dialog, "_submitButton", Loc.T("common.ok")); modal.Field(dialog, "_dismissButton", Loc.T("common.cancel"), true);
                return modal;
            }
            var load = root.GetComponentInChildren(GameType("App_LoadDataComponent"));
            if (load)
            {
                var p = new Panel("Load", Loc.T("load.title"), load);
                foreach (var slot in load.gameObject.GetComponentsInChildren(GameType("DataPrefab"), false))
                    p.Add(Member(slot, "_button") as Button, Label(slot, "_label"));
                p.Field(load, "_NewGame", Loc.T("common.new_game"));
                return p;
            }
            var jine2D = root.GetComponentInChildren(GameType("JineView2D"));
            if (jine2D) return Jine(jine2D, true);
            var jine = root.GetComponentInChildren(GameType("JineView"));
            if (jine) return Jine(jine, false);
            var login = root.GetComponentInChildren(GameType("Login"));
            if (login) return LoginApp(login);
            string title = Focus.ShortcutName(Reader.Clean(Member(win, "Wname") as string), Convert.ToString(Member(win, "appType")));
            var normal = new Panel("Window", title.Length == 0 ? Loc.T("common.window") : title, root.transform);
            normal.AllowDesktop = true;
            foreach (var s in root.GetComponentsInChildren<Selectable>()) normal.Add(s, Text(s));
            return normal;
        }

        private static Panel Webcam(Component view)
        {
            var p = new Panel("Webcam", Loc.T("shortcut.webcam"), view);
            p.AllowDesktop = true;
            // App_Webcam uses the Amehead Button as its interaction target:
            // clicking it calls Nade() and increments the game's NadeCount.
            // Do not expose other unnamed image/raycast buttons on the view as
            // separate actions; they are not distinct player choices.
            Component head = Member(view, "AmeHead") as Component;
            if (!head) head = view.GetComponentInChildren(GameType("Amehead"), false);
            Button pet = head ? Member(head, "_button") as Button : null;
            if (!pet && head) pet = head.GetComponent<Button>();
            if (pet) p.Add(pet, Loc.T("webcam.pet"));
            return p;
        }

        private static Panel Topics(Component chooser)
        {
            var p = new Panel("Topics", Loc.T("topics.title"), chooser);
            TMP_Text guide = Member(chooser, "GuideText") as TMP_Text;
            if (guide && guide.isActiveAndEnabled && guide.alpha >= .05f) p.Prompt = Reader.Clean(guide.text);
            Component startButton = Member(chooser, "StartButton") as Component;
            Component backButton = Member(chooser, "backButton") as Component;
            var entries = Member(chooser, "SelectableObjects") as IEnumerable;
            if (entries == null) return p;
            foreach (object value in entries)
            {
                var go = value as GameObject;
                if (!go || !go.activeInHierarchy) continue;
                Component chip = go.GetComponent(GameType("NetaChipAlpha"));
                if (chip)
                {
                    if (!true.Equals(Member(chip, "IsChoosable"))) continue;
                    var button = Member(chip, "button") as Button;
                    string name = Reader.TopicLabel(TmpText(Member(chip, "genre")), TmpText(Member(chip, "label")));
                    if (button && name.Length > 0) p.Add(button, name);
                    continue;
                }
                var control = go.GetComponent<Button>();
                if (!control) continue;
                bool isBack = backButton && backButton.gameObject == go;
                string text = Text(control);
                if (startButton && startButton.gameObject == go)
                {
                    string startText = TmpText(Member(chooser, "StartButtonText"));
                    if (startText.Length > 0) text = startText;
                }
                if (text.Length > 0) p.Add(control, text, isBack);
            }
            return p;
        }

        private static string TmpText(object value)
        {
            var label = value as TMP_Text;
            return label ? Reader.Clean(label.text) : "";
        }

        private static int StatusNumber(object status, string field)
        {
            object observable = Member(status, field);
            object value = observable == null ? null : Member(observable, "Value");
            return value == null ? 0 : Convert.ToInt32(value);
        }

        internal static string StatusReport()
        {
            var statuses = Member(Find("StatusManager"), "statuses") as IList;
            if (statuses == null) return Loc.T("status.unavailable");
            int follower = 0, stress = 0, stressMax = 0, love = 0, loveMax = 0, yami = 0, yamiMax = 0;
            bool hasFollower = false, hasStress = false, hasLove = false, hasYami = false;
            foreach (object status in statuses)
            {
                string type = Convert.ToString(Member(status, "statusType"));
                if (type == "Follower") { follower = StatusNumber(status, "currentValue"); hasFollower = true; }
                else if (type == "Stress") { stress = StatusNumber(status, "currentValue"); stressMax = StatusNumber(status, "maxValue"); hasStress = true; }
                else if (type == "Love") { love = StatusNumber(status, "currentValue"); loveMax = StatusNumber(status, "maxValue"); hasLove = true; }
                else if (type == "Yami") { yami = StatusNumber(status, "currentValue"); yamiMax = StatusNumber(status, "maxValue"); hasYami = true; }
            }
            if (!hasFollower || !hasStress || !hasLove || !hasYami) return Loc.T("status.unavailable");
            string dayLabel = TmpText(Member(Find("DayView"), "_dayText"));
            return Reader.StatusSummary(dayLabel, follower, stress, stressMax, love, loveMax, yami, yamiMax);
        }

        internal static string LiveReport()
        {
            var live = Find("Live");
            if (!live) return Loc.T("live.unavailable");
            var progress = Member(live, "slider") as Slider;
            int percent = progress ? Mathf.RoundToInt(Mathf.Clamp01(progress.normalizedValue) * 100f) : -1;
            return Reader.LiveSummary(
                TmpText(Member(live, "haisinTitle")),
                TmpText(Member(live, "haisinDetail")),
                TmpText(Member(live, "_Speedlabel")),
                TmpText(Member(live, "CommentLabel")),
                TmpText(Member(live, "jimakuShowing")),
                percent);
        }

        internal static string LiveCaptionText()
        {
            var live = Find("Live");
            if (!live) return null;
            var text = Member(live, "jimakuShowing") as TMP_Text;
            return text ? text.text : null;
        }

        internal static bool BankPlaying(out bool dark, out float seconds)
        {
            dark = false;
            seconds = 0f;
            Component bank = Find("App_BankView");
            if (!bank || !bank.gameObject.activeInHierarchy) return false;
            object animator = Member(bank, "_anim");
            if (animator == null) return false;
            MethodInfo stateMethod = animator.GetType().GetMethod("GetCurrentAnimatorStateInfo", new Type[] { typeof(int) });
            if (stateMethod == null) return false;
            object state = stateMethod.Invoke(animator, new object[] { 0 });
            if (state == null) return false;
            Type stateType = state.GetType();
            MethodInfo isName = stateType.GetMethod("IsName", new Type[] { typeof(string) });
            if (isName == null) return false;
            string[] normal = { "BankAnimation", "BankAnimation_Eng", "BankAnimation_Chn", "BankAnimation_Kor" };
            string[] inverted = { "BankAnimation_B", "BankAnimation_Eng_B", "BankAnimation_Chn_B", "BankAnimation_Kor_B" };
            bool found = false;
            foreach (string name in normal)
                if (true.Equals(isName.Invoke(state, new object[] { name }))) { found = true; break; }
            if (!found) foreach (string name in inverted)
                if (true.Equals(isName.Invoke(state, new object[] { name }))) { found = true; dark = true; break; }
            if (!found) return false;
            FieldInfo length = stateType.GetField("m_Length", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo normalized = stateType.GetField("m_NormalizedTime", BindingFlags.NonPublic | BindingFlags.Instance);
            if (length == null || normalized == null) return false;
            seconds = (float)length.GetValue(state) * (float)normalized.GetValue(state);
            return seconds >= 0f;
        }

        private static Panel Poketter(GameObject root, Component view)
        {
            var p = new Panel("Feed", Loc.T("poketter.title"), view);
            p.AllowDesktop = true;
            var scroll = Member(view, "_scrollRect") as ScrollRect;
            bool listing = !scroll || scroll.gameObject.activeInHierarchy;
            if (listing)
            {
                // Both views populate these stable TMP fields in SetData/Static.
                // Cells are plain MonoBehaviours, not Selectables, so the generic
                // control scan cannot see them. A null Control makes each post a
                // read-only item: arrows walk the feed, Accept/R repeats it.
                foreach (string typeName in new[] { "PoketterCell", "PoketterCell2D" })
                {
                    Type cellType = GameType(typeName);
                    if (cellType == null) continue;
                    foreach (Component cell in root.GetComponentsInChildren(cellType, false))
                    {
                        string label = Reader.TweetLabel(
                            TmpText(Member(cell, "_userText")),
                            TmpText(Member(cell, "_bodyText")),
                            TmpText(Member(cell, "_dateText")));
                        if (label.Length > 0) p.Add(new Item { Id = cell.GetInstanceID(), Name = label });
                    }
                }
            }
            else
            {
                var header = Member(view, "_Header") as TMP_Text;
                var desc = Member(view, "_Desc") as TMP_Text;
                if (header && header.gameObject.activeInHierarchy) p.Prompt += Reader.Clean(header.text);
                if (desc && desc.gameObject.activeInHierarchy)
                {
                    if (p.Prompt.Length > 0) p.Prompt += " ";
                    p.Prompt += Reader.Clean(desc.text);
                }
            }
            var loading = Member(view, "_loading") as GameObject;
            if (listing && loading && loading.activeInHierarchy)
            {
                if (p.Prompt.Length > 0) p.Prompt += " ";
                p.Prompt += Loc.T("poketter.loading");
            }
            var newer = Member(view, "_newTweets") as Button;
            if (newer)
            {
                string label = TmpText(Member(view, "_newTweetsText"));
                p.Add(newer, label.Length > 0 ? label : Loc.T("poketter.load"));
            }
            return p;
        }

        private static readonly string[] PlayerStamps = { "OK", "Saikouka", "Pien", "Waritodoudemoii", "Gomen", "Bujisibou", "Love", "Sorena" };

        private static bool ActiveMember(Component view, string name)
        {
            object value = Member(view, name);
            GameObject go = value as GameObject;
            if (!go)
            {
                Component component = value as Component;
                if (component) go = component.gameObject;
            }
            return go && go.activeInHierarchy;
        }

        private static void AddJineMessage(Panel p, Component cell)
        {
            if (!cell || !cell.gameObject.activeInHierarchy) return;
            TMP_Text text = Member(cell, "honbun") as TMP_Text;
            object data = Member(cell, "nakami");
            string label = Reader.JineLine(
                Convert.ToString(Member(data, "JineUserType")),
                text ? text.text : "",
                Convert.ToString(Member(data, "StampType")));
            if (label.Length > 0) p.Add(new Item { Id = cell.GetInstanceID(), Name = label });
        }

        private static void AddJineHistory(Panel p, Component view, bool twoD)
        {
            IList cells = Member(view, "_jineCells") as IList;
            if (cells != null)
            {
                foreach (object entry in cells) AddJineMessage(p, entry as Component);
                return;
            }
            // JineView (3D) does not keep a list; main history lives under _jineWaku.
            RectTransform waku = Member(view, "_jineWaku") as RectTransform;
            Type cellType = GameType(twoD ? "JineCell2D" : "JineCell");
            if (!waku || cellType == null) return;
            foreach (Component cell in waku.gameObject.GetComponentsInChildren(cellType, false)) AddJineMessage(p, cell);
        }

        private static void AddJineStamps(Panel p, Component view, bool twoD)
        {
            if (!ActiveMember(view, "_piStamp")) return;
            GameObject stampRoot = Member(view, "_piStamp") as GameObject;
            Type stampType = GameType(twoD ? "JineStampView2D" : "JineStampView");
            Component stampView = stampRoot && stampType != null ? stampRoot.GetComponentInChildren(stampType) : null;
            IEnumerable buttons = stampView ? Member(stampView, "SelectableObjects") as IEnumerable : null;
            if (buttons == null) return;
            int index = 0;
            foreach (object entry in buttons)
            {
                Button button = entry as Button;
                if (!button)
                {
                    GameObject go = entry as GameObject;
                    if (go) button = go.GetComponent<Button>();
                }
                if (button)
                {
                    string semantic = index < PlayerStamps.Length ? Reader.StampName(PlayerStamps[index]) : "";
                    p.Add(button, semantic.Length > 0 ? semantic : Loc.T("jine.stamp_button", index + 1));
                }
                index++;
            }
        }

        private static void AddJineOptions(Panel p, Component view, bool twoD)
        {
            if (!ActiveMember(view, "_piOptions")) return;
            GameObject content = Member(view, "_piOptionContent") as GameObject;
            Type cellType = GameType(twoD ? "JineCell2D" : "JineCell");
            if (!content || cellType == null || !content.activeInHierarchy) return;
            Transform parent = content.transform;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.gameObject.activeInHierarchy) continue;
                Component cell = child.GetComponent(cellType);
                Button button = child.GetComponentInChildren<Button>(false);
                if (!button) continue;
                TMP_Text text = cell ? Member(cell, "honbun") as TMP_Text : null;
                string label = text ? Reader.Clean(text.text) : "";
                p.Add(button, label.Length > 0 ? label : Loc.T("jine.reply_button", i + 1));
            }
        }

        private static Panel Jine(Component view, bool twoD)
        {
            var p = new Panel("Chat", "JINE", view);
            p.AllowDesktop = true;
            AddJineHistory(p, view, twoD);
            if (ActiveMember(view, "_piOptions")) AddJineOptions(p, view, twoD);
            else if (ActiveMember(view, "_piFreeform"))
            {
                Button submit = Member(view, "_submit") as Button;
                if (submit) p.Add(submit, Loc.T("jine.send"));
            }
            else AddJineStamps(p, view, twoD);
            Button bottom = Member(view, "ToBottom") as Button;
            if (bottom && Available(bottom)) p.Add(bottom, Loc.T("jine.latest"));
            return p;
        }

        private static Panel LoginApp(Component view)
        {
            var p = new Panel("Login", Loc.T("login.title"), view);
            p.Prompt = Loc.T("login.prompt");
            p.AllowDesktop = true;
            TMP_InputField input = Member(view, "_input") as TMP_InputField;
            if (input && input.gameObject.activeInHierarchy)
            {
                var field = new Item
                {
                    Id = input.GetInstanceID(), Name = Reader.PasswordField(input.text),
                    Hint = Loc.T("login.hint")
                };
                field.Press = delegate
                {
                    if (!input) return;
                    input.Select();
                    input.ActivateInputField();
                    Speech.Speak(Loc.T("login.start_input"), true);
                };
                p.Add(field);
            }
            Button action = Member(view, "_login") as Button;
            if (action && action.gameObject.activeInHierarchy)
            {
                if (Available(action)) p.Add(action, Loc.T("login.submit"));
                else p.Add(new Item { Id = action.GetInstanceID(), Name = Loc.T("login.unavailable"), Control = action });
            }
            return p;
        }

        private static void AddNotifications(Panel p)
        {
            Component manager = Find("NotificationManager");
            RectTransform parent = Member(manager, "NotiferParent") as RectTransform;
            Type type = GameType("Notification");
            if (!parent || type == null) return;
            foreach (Component note in parent.gameObject.GetComponentsInChildren(type, false))
            {
                Button button = Member(note, "button") as Button;
                TMP_Text text = Member(note, "nakami") as TMP_Text;
                Delegate clicked = Member(note, "clickedAction") as Delegate;
                if (!button || clicked == null) continue;
                MethodInfo invoke = clicked.GetType().GetMethod("Invoke");
                if (invoke == null) continue;
                string label = text ? Reader.Clean(text.text) : "";
                if (label.Length == 0) label = Loc.T("generic.notification");
                Delegate handler = clicked;
                MethodInfo call = invoke;
                p.Add(new Item
                {
                    Id = button.GetInstanceID(),
                    Name = Loc.T("generic.notification_prefix", label),
                    Control = button,
                    Press = delegate { call.Invoke(handler, null); }
                });
            }
        }

        internal static Panel Current(bool desktop)
        {
            Panel p = EndingScreen();
            if (p == null) p = EndingCollection();
            if (p == null) p = ChipReward();
            if (p == null) p = TransformationPanel();
            if (p == null) p = CurrentCore(desktop);
            if (p.Kind != "Transformation") AddNotifications(p);
            return p;
        }

        private static Panel EndingCollection()
        {
            Component omake = Find("EndingOmake");
            if (!omake || !omake.gameObject.activeInHierarchy) return null;
            if (true.Equals(Member(omake, "ChoosingZip"))) return ChooseZip(omake);
            GameObject open = Member(omake, "_open") as GameObject;
            if (!open || !open.activeInHierarchy) return null;
            TMP_Text number = Member(omake, "_openNum") as TMP_Text;
            int archive = Convert.ToInt32(number ? number.text : "0");
            Component[] views = open.GetComponentsInChildren(GameType("MyPictureContentView"), false);
            var p = new Panel("EndingCollectionOpen", Loc.T("collection.title"), omake);
            p.Prompt = Loc.T("collection.summary", archive, views.Length);
            foreach (Component view in views)
            {
                string label = Text(view);
                if (label.Length > 0) p.Add(new Item { Id = view.GetInstanceID(), Name = label });
            }
            AddCollectionContinue(p, omake, true);
            return p;
        }

        private static Panel ChooseZip(Component omake)
        {
            var p = new Panel("EndingCollection", Loc.T("collection.title"), omake);
            var entries = Member(omake, "SelectableObjects") as IEnumerable;
            if (entries != null) foreach (object entry in entries)
            {
                var go = entry as GameObject;
                if (!go) continue;
                Component zip = go.GetComponent(GameType("EndingZip"));
                if (!zip) continue;
                int number = Convert.ToInt32(Member(zip, "zipNumber"));
                bool opened = true.Equals(Member(zip, "isEmpty"));
                string label = Loc.T(opened ? "collection.opened" : "collection.available", number);
                Button button = Member(zip, "button") as Button;
                if (button && Available(button)) p.Add(button, label);
                else p.Add(new Item { Id = go.GetInstanceID(), Name = label });
            }
            AddCollectionContinue(p, omake, false);
            return p;
        }

        private static void AddCollectionContinue(Panel p, Component omake, bool back)
        {
            Button proceed = Member(omake, "_continue") as Button;
            if (!proceed || !Available(proceed)) return;
            string text = Text(proceed);
            p.Add(proceed, text.Length > 0 ? text : Loc.T("common.continue"), back);
        }

        private static Panel TransformationPanel()
        {
            Component bank = Find("App_BankView");
            if (!bank || !bank.gameObject.activeInHierarchy) return null;
            return new Panel("Transformation", "", bank);
        }

        private static Panel EndingScreen()
        {
            Component ending = Find("EndingManager");
            if (!ending) return null;
            TMP_Text summary = Member(ending, "_summary") as TMP_Text;
            string title = summary ? Reader.Clean(summary.text) : "";
            var p = new Panel("Ending", title.Length > 0 ? title : Loc.T("ending.fallback"), ending);
            p.Prompt = "GAME OVER";
            foreach (TMP_Text label in ending.gameObject.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!label.isActiveAndEnabled || label.alpha < .05f) continue;
                string value = Reader.Clean(label.text);
                if (value.Length == 0 || value == title || value == "GAME OVER") continue;
                p.Add(new Item { Id = label.GetInstanceID(), Name = value.Replace("\r", " ").Replace("\n", " ") });
            }
            Button proceed = ending.GetComponent<Button>();
            if (proceed) p.Add(proceed, Loc.T("ending.continue"));
            return p;
        }

        private static Panel ChipReward()
        {
            Component cover = Find("ChipGetCover");
            if (!cover) return null;
            object getting = Member(cover, "isGetting");
            if (getting == null || !true.Equals(Member(getting, "Value"))) return null;
            TMP_Text title = Member(cover, "_windowTitleLabel") as TMP_Text;
            TMP_Text message = Member(cover, "_getLabel") as TMP_Text;
            TMP_Text buttonText = Member(cover, "_buttonLabel") as TMP_Text;
            Button next = Member(cover, "_next") as Button;
            var p = new Panel("Reward", title ? Reader.Clean(title.text) : Loc.T("reward.title"), cover);
            if (message) p.Prompt = Reader.Clean(message.text);
            if (next) p.Add(next, buttonText && Reader.Clean(buttonText.text).Length > 0 ? Reader.Clean(buttonText.text) : Loc.T("common.ok"));
            return p;
        }

        private static Panel CurrentCore(bool desktop)
        {
            var guide = Find("ControllerGuide");
            if (guide && true.Equals(Member(guide, "IsShowing")))
            {
                var p = new Panel("Guide", Loc.T("guide.title"), guide);
                p.Field(guide, "_desktopTabButton", Loc.T("guide.desktop")); p.Field(guide, "_liveTabButton", Loc.T("guide.live"));
                p.Field(guide, "_loginTabButton", Loc.T("guide.login")); p.Field(guide, "_closeButton", Loc.T("common.close"), true);
                return p;
            }
            var menu = Find("StartMenuView");
            if (menu && true.Equals(Member(menu, "IsShowIng"))) return Menu(menu);
            var windows = Member(Find("WindowManager"), "WindowList") as IList;
            // WindowManager appends new windows and moves Touched(w) to the end;
            // ActivateFirst() activates WindowList.Last(). Inspect newest first.
            if (windows != null) for (int i = windows.Count - 1; i >= 0; i--)
            {
                var win = windows[i] as Component;
                if (!win || !win.gameObject.activeInHierarchy) continue;
                string state = Convert.ToString(Member(win, "windowState"));
                if (state == "closed" || state == "minimized") continue;
                var root = Member(win, "nakamiApp") as GameObject;
                if (!root || !root.activeInHierarchy) continue;
                var p = Window(win, root);
                if (p.AllowDesktop && desktop) return Desktop();
                if (p.Kind != "Choices" && p.Back == null) p.Add(Member(win, "_close") as Button, Loc.T("window.close"), true);
                return p;
            }
            var login = Login(Find("Boot"));
            if (login != null) return login;
            if (menu || Find("StartButton")) return Desktop();
            return new Panel("Waiting", Loc.T("common.loading"), null);
        }
    }
}
