// Uranium ore (docs/NUCLEAR_DEVICE_DESIGN.md section 1.1): 3x2 ore (art/uranium/vce_uranium_ore.png),
// sold by Primo Durruti / Revolutionary Radical for 250 credits each. Crushes in a blender into 500 mL:
// 4.0%-5.5% U-235, 2.0%-4.0% physical contaminant, remainder U-238. Written for C# 5 (see DreamToxinMod.cs).
using System;

public static class UraniumOre
{
    public const string ITEM_ID = "vce_uranium_ore";
    public const string SPRITE = "vce_uranium_ore";
    public const long VALUE = 250L;
    public const double TOTAL_ML = 500.0;

    private static readonly System.Random rng = new System.Random();

    public static void AddItems(ModItemDirectory directory)
    {
        directory.Add(ITEM_ID, Create);
    }

    public static GameItem Create()
    {
        GameItem item = ItemDirectory.CreateEmptyItem(ITEM_ID);
        try
        {
            item.name = Text.Get("uranium_ore_name");
            item.shortDescription = Text.Get("uranium_ore_desc");
            item.unitValue = VALUE;
            item.EnableTag("ORE_TAG", false);
            item.SetGameItemType("MATERIAL");
            item.SetGameItemType("BASIC_MATERIAL");
            AudioHelper.InitSolidMetal(item);
            ApplyContents(item);
            BeerSprites.Apply(item, SPRITE);
            ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
        }
        catch (Exception e)
        {
            Log.Error("create " + ITEM_ID + " failed", e);
        }
        return item;
    }

    public static void ApplyContents(GameItem item)
    {
        double u235Share = 0.04 + rng.NextDouble() * 0.015;      // 4.0% - 5.5%
        double contamShare = 0.02 + rng.NextDouble() * 0.02;     // 2.0% - 4.0%
        double u235Ml = Math.Round(TOTAL_ML * u235Share, 1);
        double contamMl = Math.Round(TOTAL_ML * contamShare, 1);
        double u238Ml = Math.Max(0.0, TOTAL_ML - u235Ml - contamMl);

        ChemicalHelper.InitChemItem(item, true, false);
        ChemicalHelper.SetChemContentML(item, IsotopeSeparator.U235, u235Ml);
        ChemicalHelper.SetChemContentML(item, IsotopeSeparator.U238, u238Ml);
        ChemicalHelper.SetChemContentML(item, "physical_contaminant", contamMl);
    }
}
