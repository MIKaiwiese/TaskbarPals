using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

static class AdvForms
{
    public static Form Window(string title, int w, int h)
    {
        var f = new Form { Text = title, StartPosition = FormStartPosition.CenterScreen, TopMost = true, Font = SystemFonts.MessageBoxFont, MinimizeBox = false, MaximizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog, ShowIcon = false };
        f.AutoScaleDimensions = new SizeF(96, 96); f.AutoScaleMode = AutoScaleMode.Dpi; f.ClientSize = new Size(w, h);
        f.Shown += (s, e) => f.Activate();
        return f;
    }

    public static ListView List(params object[] columns)      // Titel, Breite, Titel, Breite ...
    {
        var l = new ListView { View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, SmallImageList = new ImageList { ImageSize = new Size(26, 26), ColorDepth = ColorDepth.Depth32Bit } };
        for (int i = 0; i < columns.Length; i += 2) l.Columns.Add((string)columns[i], (int)columns[i + 1]);
        return l;
    }
    public static ListViewItem Row(ListView l, Image img, params string[] cells)
    {
        var r = new ListViewItem(cells);
        if (img != null) { l.SmallImageList.Images.Add(img); r.ImageIndex = l.SmallImageList.Images.Count - 1; }
        l.Items.Add(r); return r;
    }

    // Auswahl von Gruppe und Auftrag. false = abgebrochen
    public static bool Choose(List<Pet> pets, ref bool manual, out List<Pet> team, out QuestDef quest)
    {
        team = null; quest = null;
        using (var f = Window("Auf ins Abenteuer", 620, 560))
        {
            var info = new Label { Left = 12, Top = 10, Width = 596, Height = 20, Text = "Wähle 1 bis 4 erwachsene Tiere:" };
            var list = List("Name", 220, "Art", 150, "Stufe", 70, "Entschärfen", 120); list.CheckBoxes = true; list.SetBounds(12, 32, 596, 180);
            foreach (var p in pets.OrderByDescending(x => x.Level)) Row(list, App.Portrait(p.Look, p.Shown), p.Name, p.Kind.Title, p.Level.ToString(), p.Defuse == 0 ? "–" : "Stufe " + p.Defuse).Tag = p;
            var quests = List("Abenteuer", 210, "Dauer", 100, "ab Stufe", 60, "Belohnung", 200); quests.MultiSelect = false; quests.HideSelection = false; quests.SmallImageList = null; quests.SetBounds(12, 222, 596, 210);
            int top = pets.Max(p => p.Level);
            foreach (var q in QuestDef.All.OrderBy(q => q.MinLevel).ThenBy(q => q.Minutes == 0 ? 9999 : q.Minutes))
            {
                var r = Row(quests, null, q.Title, q.Minutes == 0 ? "bis Heimruf" : q.Minutes < 120 ? q.Minutes + " Minuten" : q.Minutes / 60 + " Stunden", q.MinLevel.ToString(), q.Gain); r.Tag = q;
                if (q.MinLevel > top) r.ForeColor = Color.Gray;
            }
            Func<QuestDef> picked = () => quests.SelectedItems.Count == 0 ? null : (QuestDef)quests.SelectedItems[0].Tag;
            var text = new Label { Left = 12, Top = 440, Width = 596, Height = 54 };
            var self = new CheckBox { Left = 12, Top = 494, Width = 596, Height = 24, Checked = manual, Text = "Kämpfe selbst steuern (rundenbasiert, du wählst die Attacken)" };
            var go = new Button { Text = "Los geht's!", DialogResult = DialogResult.OK, Left = 412, Top = 522, Width = 96, Height = 28, Enabled = false };
            var no = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Left = 514, Top = 522, Width = 94, Height = 28 };
            Action check = () =>
            {
                var q = picked(); if (q == null) { go.Enabled = false; text.Text = "Wähle ein Abenteuer aus."; return; }
                int n = list.CheckedItems.Count, best = n == 0 ? 0 : list.CheckedItems.Cast<ListViewItem>().Max(r => ((Pet)r.Tag).Level);
                go.Enabled = n > 0 && best >= q.MinLevel;
                text.Text = q.Text + "\n" + (q.MinLevel > 1 ? "Mindestens ein Tier braucht Stufe " + q.MinLevel + ". " : "") + "Ausgewählt: " + n + " von 4.";
            };
            list.ItemCheck += (s, e) => { if (e.NewValue == CheckState.Checked && list.CheckedItems.Count >= 4) e.NewValue = CheckState.Unchecked; };
            list.ItemChecked += (s, e) => check();
            quests.SelectedIndexChanged += (s, e) => check();
            f.Controls.AddRange(new Control[] { info, list, quests, text, self, go, no }); f.AcceptButton = go; f.CancelButton = no;
            quests.Items[0].Selected = true; check();
            if (Preview != null) { Preview(f); return false; }
            if (f.ShowDialog() != DialogResult.OK) return false;
            manual = self.Checked;
            team = list.CheckedItems.Cast<ListViewItem>().Select(r => (Pet)r.Tag).Take(4).ToList();
            quest = picked();
            return team.Count > 0 && quest != null;
        }
    }
    public static Action<Form> Preview = null;        // nur fuer Tests: Fenster abbilden statt anzeigen

    static Form book;
    public static void Book(IEnumerable<Pet> home, List<Adventure> advs, Func<Pet, string> gangOf)
    {
        if (book != null) book.Close();
        var f = book = Window("Abenteuerbuch", 760, 480);
        f.FormClosed += (s, e) => { if (book == f) book = null; f.Dispose(); };
        var tabs = new TabControl { Dock = DockStyle.Fill };
        Action<string, Control> page = (title, c) => { var t = new TabPage(title); c.Dock = DockStyle.Fill; t.Controls.Add(c); tabs.TabPages.Add(t); };

        var team = List("Name", 150, "Art", 100, "Stufe", 50, "Erfahrung", 90, "Entschärfen", 85, "Gang", 110, "Wo", 145);
        var away = advs.SelectMany(a => a.Party).ToList();
        foreach (var p in away.Concat(home.Where(x => x.Alive)).OrderByDescending(x => x.Level))
            Row(team, App.Portrait(p.Look, p.Shown), p.Name, p.Kind.Title, p.Level.ToString(), (int)p.Xp + " / " + (int)Adventure.Need(p.Level), p.Defuse == 0 ? "–" : "Stufe " + p.Defuse, gangOf(p), away.Contains(p) ? advs.First(a => a.Party.Contains(p)).Quest.Title : p.Home > 0 ? "im Haus" : "zu Hause");
        page("Tiere", team);

        var food = List("Essen", 170, "Vorrat", 60, "Fundort", 120, "Wirkung zu Hause", 220);
        foreach (var d in FoodDef.All)
        {
            bool known = Bag.Foods.ContainsKey(d.Id); string place = d.Biome < 0 ? d.Rare < 2 ? "überall" : "überall, sehr selten" : Adventure.BiomeNames[d.Biome];
            var r = Row(food, known ? AdvView.Icon(d.Art, 0) : null, known ? d.Title : "???", known ? Bag.Count(Bag.Foods, d.Id).ToString() : "–", place, known ? "Satt +" + d.Fill + ", Freude +" + d.Joy + ", EP +" + d.Xp : "noch nicht entdeckt");
            if (!known) r.ForeColor = Color.Gray;
        }
        page("Essen (" + FoodDef.All.Count(d => Bag.Foods.ContainsKey(d.Id)) + " von " + FoodDef.All.Count + ")", food);

        var items = List("Schatz", 190, "Anzahl", 60, "Seltenheit", 100, "Wirkung je Stück (bis 5)", 220);
        foreach (var d in ItemDef.All)
        {
            int n = Bag.Count(Bag.Items, d.Id);
            var r = Row(items, n > 0 ? AdvView.Icon(AdvView.Gem, ItemDef.Colors[d.Rare]) : null, n > 0 ? d.Title : "???", n > 0 ? n.ToString() : "–", ItemDef.Ranks[d.Rare], n > 0 ? d.Effect : "noch nicht gefunden");
            if (n == 0) r.ForeColor = Color.Gray;
        }
        page("Schätze (" + ItemDef.All.Count(d => Bag.Count(Bag.Items, d.Id) > 0) + " von " + ItemDef.All.Count + ")", items);

        var gear = List("Ausrüstung", 170, "Platz", 70, "Seltenheit", 90, "Anzahl", 55, "Wirkung", 130, "Getragen von", 110);
        var all = away.Concat(home).ToList();
        foreach (var d in GearDef.All)
        {
            int n = Bag.Count(Bag.Gear, d.Id); var test = new string[4]; test[d.Slot] = d.Id;
            var r = Row(gear, n > 0 ? App.Portrait(Species.Find("cat"), test) : null, n > 0 ? d.Title : "???", GearDef.Slots[d.Slot], ItemDef.Ranks[d.Rare], n > 0 ? n.ToString() : "–",
                n > 0 ? d.Effect : "noch nicht gefunden", string.Join(", ", all.Where(p => p.Gear.Contains(d.Id)).Select(p => p.Name)));
            if (n == 0) r.ForeColor = Color.Gray;
        }
        page("Ausrüstung (" + GearDef.All.Count(d => Bag.Count(Bag.Gear, d.Id) > 0) + " von " + GearDef.All.Count + ")", gear);

        var log = new ListBox { IntegralHeight = false, HorizontalScrollbar = true };
        foreach (var l in Enumerable.Reverse(Adventure.Log)) log.Items.Add(l);
        if (log.Items.Count == 0) log.Items.Add("Noch keine Abenteuer erlebt.");
        page("Tagebuch", log);
        f.Controls.Add(tabs); f.Show();
    }
}
