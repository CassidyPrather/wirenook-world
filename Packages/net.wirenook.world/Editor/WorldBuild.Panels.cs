using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.Udon;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The panels: one in each room, in the right pier of a gate that goes nowhere if there is one.
    /// Each is shut in a way that suits its room and opened with something from the contact list, and
    /// behind it is a screen to type a URL on, for that gate to go to. See docs/GATES.md.
    /// </summary>
    public static partial class WorldBuild
    {
        private const float PanelWide = 0.86f, PanelHigh = 0.66f;

        private static void Panels(WorldKit kit, Islands islands)
        {
            for (int i = 0; i < _rooms.Length; i++)
            {
                int first = islands.gatesFrom[i], last = islands.gatesFrom[i + 1] - 1;
                int gate = Enumerable.Range(first, last - first + 1).Where(g => islands.other[g] < 0).DefaultIfEmpty(last).First();
                Panel(kit, islands, gate, StyleOf(_rooms[i]));
            }
        }

        private static void Panel(WorldKit kit, Islands islands, int gate, Style style)
        {
            GameObject panel = kit.Node(islands.gates[gate].gameObject, "Panel", new Vector3(2.2f, 1.05f, -0.9f));
            var frame = new Shape();
            const float w = PanelWide * 0.5f, h = PanelHigh * 0.5f, bar = 0.07f, proud = 0.15f;
            foreach (int side in new[] { -1, 1 })
            {
                frame.Box(new Vector3(side * (w - bar * 0.5f), 0f, -proud * 0.5f), new Vector3(bar, PanelHigh, proud), style.Trim);
                frame.Box(new Vector3(0f, side * (h - bar * 0.5f), -proud * 0.5f), new Vector3(PanelWide - bar * 2f, bar, proud), style.Trim);
                foreach (int up in new[] { -1, 1 }) frame.Prism(6, new Vector3(side * (w - 0.035f), up * (h - 0.035f) - 0.012f, -proud - 0.006f), 0.016f, 0.016f, 0.024f, "grey-dark");
            }
            // The works behind it: wires, a board, a lamp that is on.
            frame.Box(new Vector3(0f, 0f, -0.012f), new Vector3(PanelWide - bar * 2f, PanelHigh - bar * 2f, 0.024f), "night-0");
            frame.Box(new Vector3(0f, 0.14f, -0.035f), new Vector3(0.66f, 0.2f, 0.022f), "night-4");
            for (int i = 0; i < 7; i++) frame.Box(new Vector3(-0.26f + i * 0.065f, 0.14f + 0.05f * Mathf.Sin(i * 2.3f), -0.05f), new Vector3(0.04f, 0.05f, 0.012f), i % 3 == 0 ? "brass" : "night-1");
            for (int i = 0; i < 4; i++) Pipe(frame, new Vector3(-0.35f, -0.17f - i * 0.022f, -0.04f), new Vector3(0.35f, -0.17f - i * 0.022f + (i % 2 == 0 ? 0.01f : -0.01f), -0.04f), 0.009f, Supplies[i].colour);
            frame.Prism(6, new Vector3(0.25f, 0.13f, -0.055f), 0.02f, 0.02f, 0.03f, "glow-green", 1f);
            kit.Drawn(panel, "Frame", frame.Save("panel-" + style.Name), kit.PropMaterial(), Vector3.zero);

            GameObject cover = kit.Node(panel, "Cover"), left = kit.Node(panel, "What Is Left");
            SkillCheck open = Lock(kit, panel, cover, left, style);
            GameObject screen = Screen(kit, panel, islands, gate, open);
            Shows(kit, kit.Node(panel, "Switch"), open, new[] { left, screen }, new[] { cover });
            Voice(kit, open.gameObject, open);
        }

        /// <summary>The check that opens a panel of that style, with its cover and what stays when the cover is gone.</summary>
        private static SkillCheck Lock(WorldKit kit, GameObject panel, GameObject cover, GameObject left, Style style)
        {
            CheckSpec Opens(float seconds, params string[] tags)
            {
                var spec = new CheckSpec { AdvanceRate = 1f / seconds, IdleRate = -0.4f / seconds, Latch = true, ResetAfter = 240f };
                if (tags.Length > 0) spec.Need(TagGroup.AnyOf(tags));
                spec.CompleteTags = Tags(SkillTags.GameMaster, SkillTags.Technician);
                spec.ResetTags = Tags(SkillTags.GameMaster);
                return spec;
            }

            GameObject spot = kit.Node(panel, "Lock", new Vector3(0f, 0f, -0.2f));
            Shape shut = new Shape(), after = new Shape();
            var plate = new Vector3(PanelWide - 0.14f, PanelHigh - 0.14f, 0.03f);
            var face = new Vector3(0f, 0f, -0.115f);
            string skin = null;
            SkillCheck check;
            switch (style.Name)
            {
                case "marble":
                {
                    // Stone. It has to be brittle before it can be broken.
                    SkillCheck frozen = kit.Check(kit.Node(panel, "Chill", new Vector3(0f, 0f, -0.2f)),
                        Keyed(new CheckSpec { AdvanceRate = 0.6f, IdleRate = -0.2f, Latch = true, ResetAfter = 40f }.Need(TagGroup.AnyOf(SkillTags.Cold, SkillTags.Freezer))), 0.35f);
                    var spec = Opens(0.1f, SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.Weapon).Need(TagGroup.AnyOf("@0"));
                    spec.Signal(SignalSpec.WhenComplete("@0"));
                    check = kit.Check(spot, spec, 0.35f, frozen);
                    skin = kit.Surface("marble-lilac");
                    var frost = new Shape();
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 2.4f, r = 0.07f + 0.016f * i;
                        frost.At(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.75f, -0.152f), new Vector3(0f, 0f, i * 37f));
                        frost.Box(Vector3.zero, new Vector3(0.11f, 0.012f, 0.012f), "ice", 0.5f);
                        frost.Box(Vector3.zero, new Vector3(0.012f, 0.07f, 0.012f), "ice", 0.5f);
                    }
                    frost.Home();
                    GameObject rime = kit.Drawn(cover, "Frost", frost.Save("panel-frost"), kit.PropMaterial(), Vector3.zero);
                    Shows(kit, kit.Node(panel, "Chill Switch"), frozen, new[] { rime }, null);
                    for (int i = 0; i < 6; i++)
                        after.Box(new Vector3(-0.3f + i * 0.12f, (i % 2 == 0 ? -1f : 1f) * 0.23f, -0.11f), new Vector3(0.1f, 0.05f + 0.03f * (i % 3), 0.03f), "lilac-2", 0f, 0.3f);
                    break;
                }
                case "library":
                    // Wood, and a candle on a bracket that somebody has let go out.
                    check = kit.Check(spot, Opens(1.2f, SkillTags.Fire, SkillTags.Hot), 0.35f);
                    shut.Box(face, plate, "wood");
                    foreach (float x in new[] { -0.18f, 0.18f }) shut.Box(face + new Vector3(x, 0f, -0.018f), new Vector3(0.28f, 0.4f, 0.014f), "wood-dark");
                    foreach (Shape each in new[] { shut, after })
                    {
                        each.Box(new Vector3(0f, -0.14f, -0.2f), new Vector3(0.14f, 0.02f, 0.14f), "brass");
                        each.Box(new Vector3(0f, -0.14f, -0.15f), new Vector3(0.03f, 0.03f, 0.1f), "brass");
                        each.Prism(8, new Vector3(0f, -0.13f, -0.2f), 0.035f, 0.032f, 0.16f, "cream");
                        each.Prism(4, new Vector3(0f, 0.03f, -0.2f), 0.005f, 0.005f, 0.02f, "soot");
                    }
                    after.Prism(5, new Vector3(0f, 0.045f, -0.2f), 0.02f, 0f, 0.07f, "glow-warm", 1f);
                    break;
                case "porch":
                    // Chimes. They only want to be moved.
                    check = kit.Check(spot, Opens(0.8f, SkillTags.Wind), 0.4f);
                    shut.Box(face, plate, "paper");
                    for (int i = 0; i < 6; i++) shut.Box(face + new Vector3(0f, -0.2f + i * 0.08f, -0.018f), new Vector3(0.68f, 0.03f, 0.014f), "ice");
                    for (int i = 0; i < 5; i++)
                    {
                        foreach (Shape each in new[] { shut, after })
                        {
                            each.Box(new Vector3(-0.2f + i * 0.1f, 0.29f, -0.22f), new Vector3(0.004f, 0.14f, 0.004f), "ink");
                            each.Prism(6, new Vector3(-0.2f + i * 0.1f, -0.02f - i * 0.03f, -0.22f), 0.016f, 0.016f, 0.24f + i * 0.03f, "tin");
                        }
                    }
                    shut.Box(new Vector3(0f, 0.37f, -0.18f), new Vector3(0.5f, 0.03f, 0.14f), "wood");
                    after.Box(new Vector3(0f, 0.37f, -0.18f), new Vector3(0.5f, 0.03f, 0.14f), "wood");
                    break;
                case "seized":
                    // Taped shut, as evidence.
                    check = kit.Check(spot, Opens(0.3f, SkillTags.DamageSharp, SkillTags.Weapon), 0.35f);
                    shut.Box(face, plate, "soot");
                    foreach (int way in new[] { -1, 1 })
                    {
                        shut.At(new Vector3(0f, 0f, -0.18f - (way > 0 ? 0.024f : 0f)), new Vector3(0f, 0f, way * 33f));
                        shut.Box(Vector3.zero, new Vector3(0.98f, 0.09f, 0.006f), "banana");
                        for (int i = 0; i < 7; i++) shut.Box(new Vector3(-0.42f + i * 0.14f, 0f, -0.004f), new Vector3(0.05f, 0.09f, 0.006f), "ink");
                        shut.Home();
                        after.At(new Vector3(way * 0.4f, 0.25f, -0.185f), new Vector3(0f, 0f, way * 80f));
                        after.Box(Vector3.zero, new Vector3(0.24f, 0.09f, 0.006f), "banana");
                        after.Home();
                    }
                    break;
                case "cohost":
                    // It has a mouth. It is shut because it is hungry.
                    check = kit.Check(spot, Opens(0.8f, SkillTags.Consumable, SkillTags.ConsumableFood, SkillTags.ConsumableDrink), 0.35f);
                    shut.Box(face, plate, "cohost-cherry");
                    foreach (float x in new[] { -0.16f, 0.16f })
                    {
                        shut.Box(face + new Vector3(x, 0.12f, -0.02f), new Vector3(0.09f, 0.12f, 0.02f), "cohost-white");
                        shut.Box(face + new Vector3(x, 0.1f, -0.034f), new Vector3(0.04f, 0.06f, 0.02f), "cohost-plum");
                    }
                    shut.Box(face + new Vector3(0f, -0.09f, -0.02f), new Vector3(0.42f, 0.13f, 0.02f), "cohost-plum");
                    for (int i = 0; i < 5; i++) shut.Box(face + new Vector3(-0.16f + i * 0.08f, i % 2 == 0 ? -0.06f : -0.12f, -0.034f), new Vector3(0.05f, 0.06f, 0.02f), "cohost-white");
                    for (int i = 0; i < 5; i++) after.Box(new Vector3(-0.28f + i * 0.14f, 0.24f, -0.12f), new Vector3(0.08f, 0.07f, 0.03f), "cohost-white", 0f, 0.5f);
                    break;
                case "velvet":
                    // A keyhole, with no key. Whoever painted this door would paint one.
                    check = kit.Check(spot, Opens(1.5f, SkillTags.Brush, SkillTags.Dye), 0.35f);
                    shut.Box(face, plate, "cohost-cherry");
                    shut.Box(face + Vector3.back * 0.018f, new Vector3(0.6f, 0.4f, 0.012f), "brass");
                    shut.Box(face + Vector3.back * 0.028f, new Vector3(0.56f, 0.36f, 0.012f), "cohost-plum");
                    shut.Box(face + new Vector3(0f, 0.04f, -0.04f), new Vector3(0.1f, 0.1f, 0.014f), "brass");
                    shut.Box(face + new Vector3(0f, -0.05f, -0.04f), new Vector3(0.05f, 0.12f, 0.014f), "brass");
                    for (int i = 0; i < 5; i++) after.Box(new Vector3(-0.3f + i * 0.15f, -0.25f, -0.156f), new Vector3(0.1f, 0.03f + 0.02f * (i % 2), 0.01f), i % 2 == 0 ? "glow-magenta" : "mint", 0.4f);
                    break;
                case "utopiya":
                    // It would like to see a face.
                    check = kit.Check(spot, Opens(2f, SkillTags.Head), 0.5f);
                    shut.Box(face, plate, "utopiya-black");
                    shut.Box(face + Vector3.back * 0.02f, new Vector3(0.5f, 0.02f, 0.02f), "glow-red", 1f);
                    foreach (int way in new[] { -1, 1 })
                    {
                        foreach (int up in new[] { -1, 1 })
                        {
                            shut.Box(face + new Vector3(way * 0.25f, up * 0.16f, -0.02f), new Vector3(0.1f, 0.015f, 0.02f), "utopiya-block");
                            shut.Box(face + new Vector3(way * 0.295f, up * 0.125f, -0.02f), new Vector3(0.015f, 0.08f, 0.02f), "utopiya-block");
                        }
                    }
                    break;
                default: // works
                    // An electronic lock, rated for indoor use.
                    check = kit.Check(spot, Opens(0.7f, SkillTags.Water, SkillTags.Wet), 0.35f);
                    skin = kit.Surface("plate");
                    shut.Box(face + new Vector3(0f, 0f, -0.035f), new Vector3(0.26f, 0.38f, 0.05f), "grey-dark");
                    shut.Box(face + new Vector3(0f, 0.13f, -0.063f), new Vector3(0.2f, 0.06f, 0.01f), "glow-red", 0.8f);
                    for (int i = 0; i < 9; i++) shut.Box(face + new Vector3(-0.07f + i % 3 * 0.07f, 0.05f - i / 3 * 0.07f, -0.065f), new Vector3(0.05f, 0.05f, 0.012f), "grey-light");
                    after.Box(new Vector3(0.33f, 0.02f, -0.16f), new Vector3(0.1f, 0.3f, 0.03f), "soot");
                    after.Box(new Vector3(0.33f, 0.12f, -0.178f), new Vector3(0.06f, 0.04f, 0.01f), "glow-green", 1f);
                    break;
            }

            if (skin != null) kit.Box(cover, "Plate", skin, face, plate, default, false);
            if (style.Name != "marble") kit.Drawn(cover, "Cover", shut.Save("panel-shut-" + style.Name), kit.PropMaterial(), Vector3.zero);
            if (style.Name != "utopiya") kit.Drawn(left, "Pieces", after.Save("panel-open-" + style.Name), kit.PropMaterial(), Vector3.zero);
            return check;
        }

        /// <summary>The screen behind a panel: a line to type a URL on, and the behaviour that hands it to the gate.</summary>
        private static GameObject Screen(WorldKit kit, GameObject panel, Islands islands, int gate, SkillCheck open)
        {
            const float unit = 0.001f;
            GameObject screen = kit.Node(panel, "Screen", new Vector3(0f, -0.03f, -0.075f), default, Vector3.one * unit);
            var canvas = kit.Get<Canvas>(screen);
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)screen.transform;
            rect.sizeDelta = new Vector2(680f, 110f);
            rect.localPosition = new Vector3(0f, -0.03f, -0.075f);
            kit.Get<GraphicRaycaster>(screen);
            kit.Get<VRCUiShape>(screen);
            var touch = kit.Get<BoxCollider>(screen);
            touch.isTrigger = true;
            touch.size = new Vector3(680f, 110f, 10f);

            GameObject line = kit.Node(screen, "Entry");
            var back = kit.Get<Image>(line);
            back.color = WorldArt.Colour("night-1");
            Fill((RectTransform)line.transform, 0f);
            Text Line(string name, string text, string colour)
            {
                var words = kit.Get<Text>(kit.Node(line, name));
                Fill((RectTransform)words.transform, 14f);
                words.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                words.fontSize = 44;
                words.text = text;
                words.color = WorldArt.Colour(colour);
                words.alignment = TextAnchor.MiddleLeft;
                words.horizontalOverflow = HorizontalWrapMode.Overflow;
                words.supportRichText = false;
                words.raycastTarget = false;
                return words;
            }

            var entry = kit.Get<InputField>(line);
            entry.targetGraphic = back;
            entry.placeholder = Line("Placeholder", "https://wirenook.net/", "lilac-3");
            entry.textComponent = Line("Typed", "", "glow-cyan");
            entry.lineType = InputField.LineType.SingleLine;
            entry.characterLimit = 120;
            entry.text = "";
            var console = kit.Udon<Console>(panel);
            console.islands = islands;
            console.gate = gate;
            console.opened = open;
            console.entry = entry;
            kit.Done(console);

            // The field tells the behaviour by the one method VRChat lets a UI event call.
            UdonBehaviour udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(console);
            entry.onEndEdit = new InputField.EndEditEvent();
            UnityEventTools.AddStringPersistentListener(entry.onEndEdit, udon.SendCustomEvent, nameof(Console.Submit));
            UnityEditor.EditorUtility.SetDirty(entry);
            return screen;
        }

        private static void Fill(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * margin;
            rect.offsetMax = Vector2.one * -margin;
            rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0f);
        }
    }
}
