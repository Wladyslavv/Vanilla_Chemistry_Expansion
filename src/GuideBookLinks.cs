// Handbook hyperlinks: names of this mod's liquids and items in the handbook's text link to the section that makes or
// introduces them. Clicking one flips there and shows a Back tab in the bottom right corner, which returns to the page
// the link was on. Following another link moves Back to that link's page; flipping or a bookmark drops it.
//
// The links are TextMeshPro <link> tags written into the built pages' text, after layout (they don't change the text's
// width, so the line estimates still hold). The paper UI has no click events for text, so while the book is open a
// coroutine watches the mouse and asks TMP which link is under it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VanillaChemExt
{
    public static partial class GuideBook
    {
        private const string LINK_ID_PREFIX = "vce:";
        private const string LINK_TAG = "<link=\"" + LINK_ID_PREFIX;
        private const string LINK_INK = "#2B5A8A";
        private const string BACK_ID = "vce_back";
        private const string BACK_TEXT_ID = "vce_back_text";
        private const float BACK_X = 236f;
        private const float BACK_Y = 377f;
        private const float BACK_WIDTH = 50f;
        private const float BACK_HEIGHT = 14f;
        private const float CLICK_SLOP_PIXELS = 8f;

        // Where each term links: a chapter (its NameKey) and the n-th [[section:]] of one of its lines, or the chapter's
        // first page when no line is given. Patterns cover every language at once (each only matches its own script);
        // the Latin ones are matched as whole words, ignoring case, so Russian needs its inflected forms spelled out.
        private sealed class LinkTarget
        {
            internal readonly string Chapter;
            internal readonly string LineKey;
            internal readonly int Section;
            internal readonly string[] Patterns;
            internal readonly List<Regex> Regexes = new List<Regex>();
            internal bool Blocker;
            internal int Page = -1;
            internal int ChapterIndex = -1;
            internal int Serial = -1;

            internal LinkTarget(string chapter, string lineKey, int section, params string[] patterns)
            {
                Chapter = chapter;
                LineKey = lineKey;
                Section = section;
                Patterns = patterns;
            }
        }

        private static LinkTarget[] LinkTable()
        {
            const string MAKING = "making_notes_name";
            const string ORE = "ore_notes_name";
            const string CRACKINE = "crackine_notes_name";
            const string LANTERN = "lantern_notes_name";
            const string NUCLEAR = "nc_notes_name";
            const string ELECTROLYSIS = "electrolysis_notes_name";
            const string EXPLOSIVES = "explosives_notes_name";
            const string MEAT = "artificial_meat_notes_name";
            return new LinkTarget[]
            {
                new LinkTarget(MAKING, "making_2", 0, "乙酸乙酯", "ethyl acetate", @"этилацетат\w*", "acétate d['’]éthyle"),
                new LinkTarget(MAKING, "making_1", 0, "乙酸", "acetic acid", @"уксусн\w* кислот\w*", "acide acétique"),
                new LinkTarget(HPLC_CHAPTER, "hplc_guide_methanol", 0, "甲醇", "methanol", @"метанол\w*", "méthanol"),
                new LinkTarget(CRACKINE, "crackine_2", 0, "生物碱", "alkaloids?", @"алкалоид\w*", "alcaloïdes?"),
                new LinkTarget(CRACKINE, "crackine_2", 0, "盐酸快克粉|快克粉", "crackine hydrochloride powder",
                    @"порош\w* гидрохлорида крэкина", "poudre de chlorhydrate de crackine"),
                new LinkTarget(CRACKINE, "crackine_7", 0, "快克因", "crackine", @"крэкин\w*"),
                new LinkTarget(ORE, "ore_notes_base_1", 0, "方解石", "calcite", @"кальцит\w*"),
                new LinkTarget(ORE, "ore_notes_base_2", 0, "生石灰", "quicklime", @"негаш\w* извест\w*", "chaux vive"),
                new LinkTarget(ORE, "ore_notes_acid_1", 0, "石英砂", "quartz sand", @"кварцев\w* пес\w*",
                    "sable de quartz"),
                new LinkTarget(ORE, "ore_notes_acid_2", 0, "水玻璃", "water glass", @"жидк\w* стекл\w*", "verre soluble"),
                new LinkTarget(LANTERN, "lantern_2", 0, "辣椒素", "capsaicin", @"капсаицин\w*", "capsaïcine"),
                new LinkTarget(LANTERN, "lantern_5", 0, "空心灯", "hollow['’]s lanterns?", @"фонар\w* халоу",
                    "lanternes? de hollow"),
                new LinkTarget(LANTERN, "lantern_6", 0, "失能剂", "incapacitants?", @"средств\w* подавления"),
                new LinkTarget("formula_name", null, 0, "梦魔菌毒素", "dream toxin", @"токсин\w* сновидений",
                    "toxine onirique"),
                new LinkTarget(NUCLEAR, "nc_notes_1", 0, "裂变产物", "fission products?", @"продукт\w* деления",
                    "produits? de fission"),
                new LinkTarget(NUCLEAR, "nc_notes_6", 0, "钚", "plutonium", @"плутони\w*"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_7", 0, "食盐", "salt", "сол(?:ь|и|ью|ей)", "sel"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_7", 0, "盐矿石", "rock salt ores?", @"руд\w* каменной соли",
                    "minerais? de sel gemme"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_8", 0, "电解机", "electrolyzers?", @"электролиз[её]р\w*",
                    "électrolyseurs?"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_7", 0, "空气罐", "(?:empty )?gas canisters?",
                    @"газов\w* баллон\w*",
                    "bouteilles? de gaz"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_2", 0, "氢气罐", "hydrogen canisters?",
                    @"баллон\w* с водородом",
                    "bouteilles? d['’]hydrogène"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_2", 0, "氯气罐", "chlorine canisters?", @"баллон\w* с хлором",
                    "bouteilles? de chlore"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_3", 0, "氢氯混合气罐|混合气罐", "mixed gas canisters?",
                    "hydrogen-chlorine canisters?", @"баллон\w* со смешанным газом", "bouteilles? de gaz mélangé"),
                new LinkTarget(ELECTROLYSIS, "electrolysis_4", 0, "氯化氢罐", "hydrogen chloride canisters?",
                    @"баллон\w* с хлороводородом", "bouteilles? de chlorure d['’]hydrogène"),
                new LinkTarget(EXPLOSIVES, "explosives_1", 0, "一氧化氮罐", "nitric oxide canisters?",
                    @"баллон\w* с оксидом азота", "bouteilles? de monoxyde d['’]azote"),
                new LinkTarget(EXPLOSIVES, "explosives_2", 0, "硝酸", "nitric acid", @"азотн\w* кислот\w*",
                    "acide nitrique"),
                new LinkTarget(EXPLOSIVES, "explosives_5", 0, "甲苯", "toluene", @"толуол\w*", "toluène"),
                new LinkTarget(EXPLOSIVES, "explosives_6", 0, "三硝基甲苯", "trinitrotoluene", @"тринитротолуол\w*",
                    "trinitrotoluène"),
                new LinkTarget(EXPLOSIVES, "explosives_10", 0, "炸药", "dynamite", @"динамит\w*"),
                new LinkTarget(EXPLOSIVES, "explosives_11", 0, "硝酸纤维素", "nitrocellulose", @"нитроцеллюлоз\w*"),
                new LinkTarget(EXPLOSIVES, "explosives_12", 0, "子弹复装机", "reloading press(?:es)?",
                    @"пресс\w* для снаряжения патронов", "presses? de rechargement"),
                new LinkTarget("beer_notes_name", "beer_6", 0, "桶装啤酒", "beer kegs?", @"пивн\w* кег\w*",
                    "fûts? de bière"),
                new LinkTarget(MEAT, "meat_notes_6", 1, "人造肉", "cultured meat", @"культивированн\w* мяс\w*",
                    "viandes? cultivées?"),
                new LinkTarget(MEAT, "meat_notes_4", 0, "冻存管", "cryovials?", @"криопробирк\w*", "cryotubes?"),
                new LinkTarget(MEAT, "meat_notes_4", 0, "细胞悬液", "cell suspension", @"клеточн\w* суспензи\w*",
                    "suspension cellulaire"),
                new LinkTarget(HPLC_CHAPTER, null, 0, "高效液相色谱仪|色谱仪", "HPLC", @"ВЭЖХ-хроматограф\w*|хроматограф\w*",
                    "CLHP"),
            };
        }

        // Longer names that contain a linked one but are something else (钚化学电池 is not plutonium): matched, never linked.
        private static readonly string[] LinkBlockerKeys =
        {
            "pu_battery_name", "ampoule_name", "liquid_pu_extract", "liquid_pu_dissolved", "gas_canister_meoh_name",
        };

        private static List<LinkTarget> linkTargets = new List<LinkTarget>();

        // Each chapter's lines as laid out, by its NameKey: links find their section in them.
        private static readonly Dictionary<string, List<string>> chapterLines = new Dictionary<string, List<string>>();

        // The first page after the bookmarked chapters (appendices have no tab).
        private static int appendixStart = int.MaxValue;

        // The HPLC's machine manual (the note in its manual slot) as the handbook's last chapter. Its last item is how to
        // make methanol; it gets a section of its own so methanol can link to it.
        private const string HPLC_CHAPTER = "hplc_manual_name";

        private static void AddHplcManual(PaperBookData book, string bookTitle, List<Bookmark> chapters)
        {
            string manual = Localized("hplc_manual_flavor");
            if (string.IsNullOrEmpty(manual) || manual == "hplc_manual_flavor")
            {
                return;
            }

            List<string> items = new List<string>(
                manual.Replace("\\n", "\n").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'));
            List<string> lines = new List<string>();
            if (items.Count >= 2)
            {
                lines.Add(Localized("hplc_guide_use"));
                lines.Add(string.Join("\n", items.GetRange(0, items.Count - 1).ToArray()));
                lines.Add(Localized("hplc_guide_methanol"));
                lines.Add(items[items.Count - 1]);
            }
            else
            {
                lines.Add(manual);
            }

            chapters.Add(new Bookmark(HPLC_CHAPTER, book.pages.Count));
            chapterLines[HPLC_CHAPTER] = lines;
            AddNote(book, bookTitle, Localized(HPLC_CHAPTER), lines);
        }

        private static void AddLinks(PaperBookData book, List<Bookmark> marks)
        {
            try
            {
                List<LinkTarget> targets = new List<LinkTarget>(LinkTable());
                foreach (string key in LinkBlockerKeys)
                {
                    string name = Localized(key);
                    if (!string.IsNullOrEmpty(name) && name != key && name.IndexOf('{') < 0)
                    {
                        LinkTarget blocker = new LinkTarget(null, null, 0, Regex.Escape(name));
                        blocker.Blocker = true;
                        targets.Add(blocker);
                    }
                }

                foreach (LinkTarget target in targets)
                {
                    foreach (string pattern in target.Patterns)
                    {
                        target.Regexes.Add(LinkRegex(pattern));
                    }
                }

                int[] chapterOf = ChapterOfPages(book, marks);
                Dictionary<PaperElementData, int> serials = new Dictionary<PaperElementData, int>();
                Dictionary<string, int[]> headings = IndexHeadings(book, chapterOf, serials);
                int resolved = 0;
                foreach (LinkTarget target in targets)
                {
                    if (!target.Blocker && ResolveLink(target, marks, headings))
                    {
                        resolved++;
                    }
                }

                linkTargets = targets;

                int linked = 0;
                int serial = -1;
                for (int page = 0; page < book.pages.Count; page++)
                {
                    if (page == 0 || chapterOf[page] != chapterOf[page - 1])
                    {
                        serial = -1;
                    }

                    foreach (PaperElementData element in book.pages[page].elements)
                    {
                        int headingSerial;
                        if (serials.TryGetValue(element, out headingSerial))
                        {
                            serial = headingSerial;
                        }
                        else if (IsLinkable(element))
                        {
                            element.text = Linkify(element.text, page, chapterOf[page], serial, ref linked);
                        }
                    }
                }

                if (book.chrome != null)
                {
                    PaperElementData back = new PaperElementData();
                    back.type = "button";
                    back.id = BACK_ID;
                    back.action = BACK_ID;
                    back.sprite = SECTION_SPRITE;
                    back.text = string.Empty;
                    back.x = BACK_X;
                    back.y = BACK_Y;
                    back.w = BACK_WIDTH;
                    back.h = BACK_HEIGHT;
                    book.chrome.Add(back);
                    book.chrome.Add(TextElement(BACK_TEXT_ID, Localized("guide_back"), "caption", 9.5f, SECTION_INK,
                        BACK_X + 2f, BACK_Y + 2f, BACK_WIDTH - 4f, BACK_HEIGHT - 4f, false, "center", "middle"));
                }

                Log.Info("handbook links: " + resolved + " targets, " + linked + " links");
            }
            catch (Exception e)
            {
                Log.Error("handbook links failed", e);
                linkTargets = new List<LinkTarget>();
            }
        }

        private static Regex LinkRegex(string pattern)
        {
            bool latin = true;
            foreach (char c in pattern)
            {
                if (c >= '⺀')
                {
                    latin = false;
                    break;
                }
            }

            // CJK has no word boundaries; Latin and Cyrillic names must not match inside a longer word (sel in selon).
            return latin
                ? new Regex(@"(?<![\p{L}\p{N}])(?:" + pattern + @")(?![\p{L}\p{N}])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                : new Regex(pattern, RegexOptions.CultureInvariant);
        }

        // The chapter (index into marks) each page belongs to: the last one starting at or before it.
        private static int[] ChapterOfPages(PaperBookData book, List<Bookmark> marks)
        {
            int[] chapterOf = new int[book.pages.Count];
            for (int page = 0; page < chapterOf.Length; page++)
            {
                int chapter = 0;
                for (int index = 0; index < marks.Count; index++)
                {
                    if (marks[index].Page <= page && marks[index].Page >= marks[chapter].Page)
                    {
                        chapter = index;
                    }
                }

                chapterOf[page] = chapter;
            }

            return chapterOf;
        }

        private static bool IsHeading(PaperElementData element)
        {
            if (element == null || element.type != "text" || element.id == null
                || element.id.Length <= 8 || !element.id.StartsWith("section_", StringComparison.Ordinal))
            {
                return false;
            }

            for (int index = 8; index < element.id.Length; index++)
            {
                if (element.id[index] < '0' || element.id[index] > '9')
                {
                    return false;
                }
            }

            return true;
        }

        // Every section heading on the built pages, keyed by chapter, title and how many same-titled headings come before
        // it in the chapter (the ore notes have two 第1步：原料准备); the value is its page and a serial number.
        private static Dictionary<string, int[]> IndexHeadings(
            PaperBookData book, int[] chapterOf, Dictionary<PaperElementData, int> serials)
        {
            Dictionary<string, int[]> headings = new Dictionary<string, int[]>();
            Dictionary<string, int> seen = new Dictionary<string, int>();
            for (int page = 0; page < book.pages.Count; page++)
            {
                foreach (PaperElementData element in book.pages[page].elements)
                {
                    if (!IsHeading(element))
                    {
                        continue;
                    }

                    string title = chapterOf[page] + "\n" + element.text;
                    int count;
                    seen.TryGetValue(title, out count);
                    seen[title] = count + 1;
                    int serial = serials.Count;
                    serials[element] = serial;
                    headings[title + "\n" + count] = new int[] { page, serial };
                }
            }

            return headings;
        }

        private static bool ResolveLink(LinkTarget target, List<Bookmark> marks, Dictionary<string, int[]> headings)
        {
            for (int index = 0; index < marks.Count; index++)
            {
                if (marks[index].Key == target.Chapter)
                {
                    target.ChapterIndex = index;
                    break;
                }
            }

            List<string> lines;
            if (target.ChapterIndex < 0 || !chapterLines.TryGetValue(target.Chapter, out lines))
            {
                Log.Info("handbook link to " + target.Chapter + " has no chapter");
                return false;
            }

            if (target.LineKey == null)
            {
                target.Page = marks[target.ChapterIndex].Page;
                return true;
            }

            // The section's title, and how many sections of the same title come before it in the chapter.
            string value = Localized(target.LineKey);
            Dictionary<string, int> before = new Dictionary<string, int>();
            string title = null;
            bool lineFound = false;
            foreach (string line in lines)
            {
                bool isTarget = !lineFound && line == value;
                lineFound |= isTarget;
                int section = 0;
                foreach (string physical in line.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string heading = SectionMarkerText(physical.Trim());
                    if (heading == null)
                    {
                        continue;
                    }

                    if (isTarget && section == target.Section)
                    {
                        title = heading;
                        break;
                    }

                    section++;
                    int count;
                    before.TryGetValue(heading, out count);
                    before[heading] = count + 1;
                }

                if (title != null)
                {
                    break;
                }
            }

            int occurrence;
            int[] found;
            if (title == null)
            {
                Log.Info("handbook link: no section " + target.Section + " in " + target.LineKey);
                return false;
            }

            before.TryGetValue(title, out occurrence);
            if (!headings.TryGetValue(target.ChapterIndex + "\n" + title + "\n" + occurrence, out found))
            {
                Log.Info("handbook link: section \"" + title + "\" of " + target.LineKey + " is not on any page");
                return false;
            }

            target.Page = found[0];
            target.Serial = found[1];
            return true;
        }

        // Body text, labels, float text and table cells; not titles, headings or text on a dark fill.
        private static bool IsLinkable(PaperElementData element)
        {
            if (element == null || element.type != "text" || string.IsNullOrEmpty(element.text) || element.id == null)
            {
                return false;
            }

            string id = element.id;
            bool body = id.StartsWith("section_body_", StringComparison.Ordinal)
                        || id.StartsWith("section_label_", StringComparison.Ordinal)
                        || (id.StartsWith("section_float_", StringComparison.Ordinal) &&
                            id.EndsWith("_text", StringComparison.Ordinal))
                        || (id.StartsWith("section_table_", StringComparison.Ordinal) &&
                            id.EndsWith("_text", StringComparison.Ordinal));
            return body && !IsLightInk(element.color);
        }

        private static bool IsLightInk(string color)
        {
            Color parsed;
            if (string.IsNullOrEmpty(color) || !ColorUtility.TryParseHtmlString(color, out parsed))
            {
                return false;
            }

            return 0.299f * parsed.r + 0.587f * parsed.g + 0.114f * parsed.b > 0.6f;
        }

        private sealed class LinkMatch
        {
            internal int Index;
            internal int Length;
            internal int Target;
        }

        private static string Linkify(string text, int page, int chapter, int serial, ref int linked)
        {
            bool[] inTag = TagMask(text);
            List<LinkMatch> matches = new List<LinkMatch>();
            for (int target = 0; target < linkTargets.Count; target++)
            {
                foreach (Regex regex in linkTargets[target].Regexes)
                {
                    for (Match match = regex.Match(text); match.Success; match = match.NextMatch())
                    {
                        if (match.Length > 0 && !Overlaps(inTag, match.Index, match.Length))
                        {
                            LinkMatch found = new LinkMatch();
                            found.Index = match.Index;
                            found.Length = match.Length;
                            found.Target = target;
                            matches.Add(found);
                        }
                    }
                }
            }

            if (matches.Count == 0)
            {
                return text;
            }

            // Earliest first, and of those the longest: 乙酸乙酯 over 乙酸, 三硝基甲苯 over the 甲苯 inside it.
            matches.Sort(delegate(LinkMatch a, LinkMatch b)
            {
                return a.Index != b.Index ? a.Index.CompareTo(b.Index) : b.Length.CompareTo(a.Length);
            });
            StringBuilder result = new StringBuilder(text.Length + matches.Count * 48);
            int position = 0;
            foreach (LinkMatch match in matches)
            {
                if (match.Index < position)
                {
                    continue;
                }

                result.Append(text, position, match.Index - position);
                string term = text.Substring(match.Index, match.Length);
                LinkTarget target = linkTargets[match.Target];
                bool allowed = !target.Blocker
                               && target.Page >= 0
                               && target.Page != page
                               && !(target.Serial >= 0 && target.Serial == serial)
                               && !(target.LineKey == null && target.ChapterIndex == chapter);
                if (allowed)
                {
                    result.Append(LINK_TAG).Append(match.Target.ToString(CultureInfo.InvariantCulture))
                        .Append("\"><color=")
                        .Append(LINK_INK).Append("><u>").Append(term).Append("</u></color></link>");
                    linked++;
                }
                else
                {
                    result.Append(term);
                }

                position = match.Index + match.Length;
            }

            result.Append(text, position, text.Length - position);
            return result.ToString();
        }

        // Characters inside rich text tags (<b>, <color=...>, <pos=...>). A '<' without a closing '>' soon after is text.
        private static bool[] TagMask(string text)
        {
            bool[] mask = new bool[text.Length];
            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] != '<')
                {
                    continue;
                }

                int end = -1;
                for (int scan = index + 1; scan < text.Length && scan <= index + 64; scan++)
                {
                    char c = text[scan];
                    if (c == '>')
                    {
                        end = scan;
                        break;
                    }

                    if (c == '<' || c == '\n')
                    {
                        break;
                    }
                }

                if (end < 0)
                {
                    continue;
                }

                for (int scan = index; scan <= end; scan++)
                {
                    mask[scan] = true;
                }

                index = end;
            }

            return mask;
        }

        private static bool Overlaps(bool[] mask, int start, int length)
        {
            for (int index = start; index < start + length; index++)
            {
                if (mask[index])
                {
                    return true;
                }
            }

            return false;
        }

        // ---- In the open book ----

        private static PaperUI linkPaper;
        private static int linkWatchGeneration;
        private static bool linkWatching;
        private static int linkWatchFrame;
        private static int backPage = -1;
        private static bool linkJumping;
        private static int pressedLink = -1;
        private static Vector3 pressedAt;

        // Each opening (PaperUI drops actions and page handlers between openings).
        private static void BindLinks(PaperUI paper)
        {
            try
            {
                backPage = -1;
                pressedLink = -1;
                paper.OnAction(BACK_ID, delegate { GoBack(paper); });
                paper.PageShown -= OnLinkPageShown;
                paper.PageShown += OnLinkPageShown;
                CustomUIElement back = paper.Get(BACK_ID);
                Color fill;
                if (back != null && back.image != null && ColorUtility.TryParseHtmlString(SECTION_FILL, out fill))
                {
                    back.image.color = fill;
                }

                ShowBack(paper, false);
                StartWatching(paper);
            }
            catch (Exception e)
            {
                Log.Error("handbook links failed", e);
            }
        }

        // The close button only hides the book, and showing it again skips the registry's OnOpened (so BindLinks), but
        // Show() always shows the current page: OnLinkPageShown restarts the watch from there.
        private static void StartWatching(PaperUI paper)
        {
            linkPaper = paper;
            pressedLink = -1;
            if (linkTargets.Count == 0)
            {
                return;
            }

            // Through ModHelper, not on a vanilla MonoBehaviour: the game stops a mod's own coroutines when it switches the
            // mod off, and its mod scan refuses coroutines started on another object ("threads").
            linkWatching = true;
            linkWatchFrame = Time.frameCount;
            if (ModHelper.StartCoroutine(DreamToxinMod.MOD_ID, WatchLinks(++linkWatchGeneration)) == null)
            {
                linkWatching = false;
            }
        }

        // Runs while the book is shown, and stops when it is hidden or closed; a newer one replaces it.
        private static IEnumerator WatchLinks(int generation)
        {
            while (generation == linkWatchGeneration
                   && linkPaper != null && linkPaper.IsAlive && linkPaper.IsVisible)
            {
                linkWatchFrame = Time.frameCount;
                if (!WatchStep())
                {
                    break;
                }

                yield return null;
            }

            if (generation == linkWatchGeneration)
            {
                linkWatching = false;
            }
        }

        private static bool WatchStep()
        {
            try
            {
                WatchLinkClicks(linkPaper);
                return true;
            }
            catch (Exception e)
            {
                Log.Error("handbook link click failed", e);
                return false;
            }
        }

        // Not watching this book any more: hidden and shown again, or the coroutine's host went away under it.
        private static bool WatchStopped(PaperUI paper)
        {
            return !linkWatching || linkPaper != paper || Time.frameCount - linkWatchFrame > 2;
        }

        // A click: pressed and released on the same link without dragging the book.
        private static void WatchLinkClicks(PaperUI paper)
        {
            if (Input.GetMouseButtonDown(0))
            {
                pressedAt = Input.mousePosition;
                pressedLink = LinkAt(paper, pressedAt);
            }

            if (Input.GetMouseButtonUp(0))
            {
                int link = pressedLink;
                pressedLink = -1;
                Vector3 at = Input.mousePosition;
                if (link >= 0
                    && (at - pressedAt).sqrMagnitude <= CLICK_SLOP_PIXELS * CLICK_SLOP_PIXELS
                    && LinkAt(paper, at) == link)
                {
                    FollowLink(paper, link);
                }
            }
        }

        private static int LinkAt(PaperUI paper, Vector3 position)
        {
            EventSystem events = EventSystem.current;
            if (events == null || paper.Root == null)
            {
                return -1;
            }

            // Only when the book is what the pointer is over (not a window in front of it, nor one of its buttons).
            PointerEventData pointer = new PointerEventData(events);
            pointer.position = position;
            List<RaycastResult> hits = new List<RaycastResult>();
            events.RaycastAll(pointer, hits);
            if (hits.Count == 0 || hits[0].gameObject == null
                                || !hits[0].gameObject.transform.IsChildOf(paper.Root.transform)
                                || hits[0].gameObject.GetComponentInParent<Selectable>() != null)
            {
                return -1;
            }

            foreach (PaperUI.Binding binding in paper.VisibleBindings())
            {
                if (binding.text == null || binding.go == null || !binding.go.activeInHierarchy
                    || binding.data == null || binding.data.text == null
                    || binding.data.text.IndexOf(LINK_TAG, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                int index = TMP_TextUtilities.FindIntersectingLink(binding.text, position,
                    CanvasCamera(binding.text.canvas));
                if (index < 0 || binding.text.textInfo == null || index >= binding.text.textInfo.linkCount)
                {
                    continue;
                }

                string id = binding.text.textInfo.linkInfo[index].GetLinkID();
                int target;
                if (id != null && id.StartsWith(LINK_ID_PREFIX, StringComparison.Ordinal)
                               && int.TryParse(id.Substring(LINK_ID_PREFIX.Length), NumberStyles.None,
                                   CultureInfo.InvariantCulture, out target)
                               && target < linkTargets.Count)
                {
                    return target;
                }
            }

            return -1;
        }

        private static Camera CanvasCamera(Canvas canvas)
        {
            if (canvas == null)
            {
                return null;
            }

            Canvas root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        private static void FollowLink(PaperUI paper, int link)
        {
            int page = linkTargets[link].Page;
            int from = paper.CurrentPage;
            if (page < 0 || page == from)
            {
                return;
            }

            linkJumping = true;
            try
            {
                paper.FlipTo(page);
            }
            finally
            {
                linkJumping = false;
            }

            if (paper.CurrentPage == page)
            {
                backPage = from;
                ShowBack(paper, true);
            }
        }

        private static void GoBack(PaperUI paper)
        {
            int page = backPage;
            backPage = -1;
            ShowBack(paper, false);
            if (page >= 0)
            {
                paper.FlipTo(page);
            }
        }

        // Any page change that isn't a link (flipping, a bookmark, Back itself, the book shown again) forgets the way back.
        private static void OnLinkPageShown(PaperUI paper, int page)
        {
            if (paper == null)
            {
                return;
            }

            if (paper.IsVisible && WatchStopped(paper))
            {
                StartWatching(paper);
            }

            if (linkJumping)
            {
                return;
            }

            backPage = -1;
            ShowBack(paper, false);
        }

        private static void ShowBack(PaperUI paper, bool visible)
        {
            paper.SetVisible(BACK_ID, visible);
            paper.SetVisible(BACK_TEXT_ID, visible);
        }
    }
}