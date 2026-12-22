// Window text of the mod's machines that refresh every second (separatory funnel, still, HPLC): refresh only while the
// window is shown, never touch UI that is gone, and refresh at once when the window opens.
// Vanilla machines mostly set their window text on open or on a click; ours did it every second whether the window was
// open or not. With UI mods that build machine windows lazily or tear them down (seen with several performance mods
// in one player's log), the text's RectTransform could be destroyed and MachineryText.SetText threw a
// NullReferenceException every second until the game closed. Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace VanillaChemExt
{
    public static class UiGuard
    {
        private class Entry
        {
            public Action Refresh;
            public bool ErrorLogged;
        }

        private static readonly ConditionalWeakTable<GameItem, Entry> entries =
            new ConditionalWeakTable<GameItem, Entry>();

        // The item's window refresh, called when its window opens (and by the machine's own tick while it is shown).
        public static void Register(GameItem item, Action refresh)
        {
            if (item == null || refresh == null)
            {
                return;
            }

            Entry entry;
            if (entries.TryGetValue(item, out entry))
            {
                entry.Refresh = (Action)Delegate.Combine(entry.Refresh, refresh);
                return;
            }

            entries.Add(item, new Entry { Refresh = refresh });
        }

        // The item's window exists, is still alive (not destroyed by anything) and is shown.
        public static bool Shown(GameItem item)
        {
            try
            {
                PixelWindow window = item != null ? item.contentWindow : null;
                if (window == null || window.handler == null || window.handler.gameObject == null)
                {
                    return false;
                }

                return window.handler.gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
        }

        // A text element whose Unity objects are still there, so SetText can lay it out.
        public static bool Alive(MachineryText text)
        {
            try
            {
                return text != null && text.handler != null && text.handler.rectTransform != null;
            }
            catch
            {
                return false;
            }
        }

        public static void SetText(MachineryText text, string value)
        {
            if (Alive(text))
            {
                text.SetText(value);
            }
        }

        // Log a refresh failure once per item, not every second.
        public static void Fail(GameItem item, string what, Exception e)
        {
            Entry entry;
            if (item != null && entries.TryGetValue(item, out entry))
            {
                if (entry.ErrorLogged)
                {
                    return;
                }

                entry.ErrorLogged = true;
            }

            Log.Error(what + " (logged once for this item)", e);
        }

        public static void OnOpened(GameItem item)
        {
            Entry entry;
            if (item == null || !entries.TryGetValue(item, out entry) || entry.Refresh == null)
            {
                return;
            }

            try
            {
                entry.Refresh();
            }
            catch (Exception e)
            {
                Fail(item, "window refresh on open failed", e);
            }
        }
    }

// Double-click (or right-click > Open) on an item opens its window here: refresh ours right away.
    [HarmonyPatch(typeof(ItemMouseDoubleClickHandler), "OpenContentAction")]
    public static class UiGuardOpenPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem newItem)
        {
            UiGuard.OnOpened(newItem);
        }
    }
}