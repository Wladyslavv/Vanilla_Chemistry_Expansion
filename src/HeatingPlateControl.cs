// Heating plate (and still) temperature controls:
//   - Adds a MachinerySlider at the bottom of the target-temperature panel so the target temperature (26-160 C) can
//     be dragged directly once 2+ chem modules unlock temperature regulation, snapping by the configured step size.
//   - Adds right-click > Configure (modeled on Hose.cs) to choose the step size from 1 to 5 C for both the +/- buttons
//     and the slider (saved on the machine in VCE_PLATE_STEP_INT, carried over when joining/detaching a condenser).
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

public static class HeatingPlateControl
{
    public const string PLATE_ID = "heating_plate";
    public const string STEP_TAG = "VCE_PLATE_STEP_INT";
    public const int STEP_DEFAULT = 5;
    public const int STEP_MIN = 1;
    public const int STEP_MAX = 5;
    public const int MIN_TEMP = 26;
    public const int LOW_MAX_TEMP = MachineHeatingPlate.LOW_TEMP;
    public const int HIGH_MAX_TEMP = MachineHeatingPlate.HIGH_TEMP;
    private const int SLIDER_WIDTH = 128;

    private const string WINDOW_ID = "vce_heating_plate";
    private const string STEP_LABEL_ID = "step";
    private const string STEP_SLIDER_ID = "step_slider";
    private const float WINDOW_WIDTH = 380f;
    private const float WINDOW_HEIGHT = 130f;

    private class PlateUi
    {
        public MachineryButton ButtonMinus;
        public MachineryButton ButtonPlus;
        public MachineryText TempControl;
        public MachinerySlider Slider;
        public int LastStep = -1;
    }

    private static readonly ConditionalWeakTable<GameItem, PlateUi> plates =
        new ConditionalWeakTable<GameItem, PlateUi>();

    private static GameItem openPlate;

    public static void Enable()
    {
        ModHook.OnCreateTooltipLate += OnCreateTooltip;
        try
        {
            ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Heating plate: upgraded plate test kit", GiveTestKit, false);
        }
        catch (Exception e)
        {
            Log.Error("heating plate debug registration failed", e);
        }
    }

    public static void Disable()
    {
        ModHook.OnCreateTooltipLate -= OnCreateTooltip;
        CloseWindow();
    }

    public static bool IsPlateOrStill(GameItem item)
    {
        return item != null && (item.identifier == PLATE_ID || Condenser.IsStill(item));
    }

    public static int Step(GameItem plate)
    {
        if (plate == null || !plate.IsTag(STEP_TAG))
        {
            return STEP_DEFAULT;
        }
        return Math.Max(STEP_MIN, Math.Min(STEP_MAX, plate.GetTagReadonly(STEP_TAG).GetInt()));
    }

    public static void SetStep(GameItem plate, int step)
    {
        if (plate == null)
        {
            return;
        }
        int clamped = Math.Max(STEP_MIN, Math.Min(STEP_MAX, step));
        plate.ModifyTag(STEP_TAG, delegate(TagState state) { state.Enable().SetInt(clamped); }, false);
        Sync(plate);
    }

    public static int TargetTemp(GameItem plate)
    {
        if (plate == null || !plate.IsTag(MachineHeatingPlate.CURRENT_TARGET_TEMP))
        {
            return LOW_MAX_TEMP;
        }
        return plate.GetTagReadonly(MachineHeatingPlate.CURRENT_TARGET_TEMP).GetInt();
    }

    // ---- attaching the slider & right-click Configure to every heating plate / still -------------------------------

    internal static void Attach(GameItem plate)
    {
        if (plate == null || plate.contentWindow == null)
        {
            return;
        }
        MachineryPanelRow row = plate.contentWindow.childElement as MachineryPanelRow;
        MachineryPanel targetPanel = row != null ? row.GetPanel("target") : null;
        MachineryStack buttonRow = targetPanel != null ? targetPanel.content as MachineryStack : null;
        if (buttonRow == null || buttonRow.elements == null || buttonRow.elements.Count < 3)
        {
            Log.Info("heating plate: target panel layout was not as expected; slider left out");
            return;
        }
        MachineryButton buttonMinus = buttonRow.elements[0] as MachineryButton;
        MachineryText tempControl = buttonRow.elements[1] as MachineryText;
        MachineryButton buttonPlus = buttonRow.elements[2] as MachineryButton;
        if (buttonMinus == null || tempControl == null || buttonPlus == null)
        {
            return;
        }

        MachinerySlider slider = new MachinerySlider(TargetTemp(plate), SLIDER_WIDTH)
            .SetRange(MIN_TEMP, HIGH_MAX_TEMP, 0f)
            .SetFillWidth(true);
        slider.SetDisabled(MachineBlender.GetUpgradeCount(plate) < 2);

        targetPanel.Detach(buttonRow);
        MachineryStack stack = new MachineryStack(true, 6);
        stack.Add(buttonRow);
        stack.Add(slider);
        targetPanel.SetContent(stack);
        plate.contentWindow.Validate();

        PlateUi ui = new PlateUi
        {
            ButtonMinus = buttonMinus,
            ButtonPlus = buttonPlus,
            TempControl = tempControl,
            Slider = slider
        };
        plates.Remove(plate);
        plates.Add(plate, ui);

        buttonMinus.SetCallback(delegate { AdjustByStep(plate, -1); });
        buttonPlus.SetCallback(delegate { AdjustByStep(plate, 1); });
        slider.onChanged = delegate(float value) { OnSliderChanged(plate, value); };

        GameGridInventory moduleGrid = MachineHelper.GetBodyStorage(plate, 0) as GameGridInventory;
        if (moduleGrid != null)
        {
            moduleGrid.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                moduleGrid.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)delegate { Sync(plate); });
            moduleGrid.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                moduleGrid.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)delegate { Sync(plate); });
        }

        Action<GameItem, GameInventory, SlotMarker> tick = plate.onOneSecondItemFunc;
        plate.onOneSecondItemFunc = delegate(GameItem self, GameInventory inventory, SlotMarker marker)
        {
            if (tick != null)
            {
                tick(self, inventory, marker);
            }
            if (UiGuard.Shown(self))
            {
                Sync(self);
            }
        };

        UiGuard.Register(plate, delegate { Sync(plate); });

        // Right-click > Configure opens the step configuration window (like Hose.cs).
        plate.EnableTag(GeneralHelper.CONFIGURE_TAG, true);
        plate.onConfigureSlotItemFunc = delegate(GameItem self, GameInventory inventory, SlotMarker marker)
        {
            OpenWindow(self);
        };
        plate.onSlotAddItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(plate.onSlotAddItemFunc,
            (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem self, GameInventory inventory, SlotMarker marker)
            {
                self.EnableTag(GeneralHelper.CONFIGURE_TAG, true);
            });
        plate.onLoaded = (Action<GameItem>)Delegate.Combine(plate.onLoaded,
            (Action<GameItem>)delegate(GameItem self)
            {
                self.EnableTag(GeneralHelper.CONFIGURE_TAG, true);
                Sync(self);
            });
    }

    private static void AdjustByStep(GameItem plate, int sign)
    {
        try
        {
            if (plate == null || MachineBlender.GetUpgradeCount(plate) < 2)
            {
                return;
            }
            int maxTemp = MachineBlender.GetUpgradeCount(plate) == 0 ? LOW_MAX_TEMP : HIGH_MAX_TEMP;
            int step = Step(plate);
            int next = Math.Max(MIN_TEMP, Math.Min(maxTemp, TargetTemp(plate) + sign * step));
            ApplyTargetTemp(plate, next);
        }
        catch (Exception e)
        {
            Log.Error("heating plate button step failed", e);
        }
    }

    private static void OnSliderChanged(GameItem plate, float value)
    {
        try
        {
            if (plate == null)
            {
                return;
            }
            if (MachineBlender.GetUpgradeCount(plate) < 2)
            {
                Sync(plate);
                return;
            }
            int maxTemp = MachineBlender.GetUpgradeCount(plate) == 0 ? LOW_MAX_TEMP : HIGH_MAX_TEMP;
            int next = SnapTemp(value, Step(plate), maxTemp);
            if (TargetTemp(plate) != next)
            {
                plate.ModifyTag(MachineHeatingPlate.CURRENT_TARGET_TEMP,
                    delegate(TagState state) { state.Enable().SetInt(next); }, false);
            }
            Sync(plate);
        }
        catch (Exception e)
        {
            Log.Error("heating plate slider change failed", e);
        }
    }

    private static int SnapTemp(float raw, int step, int maxTemp)
    {
        if (raw <= MIN_TEMP + 0.5f)
        {
            return MIN_TEMP;
        }
        if (raw >= maxTemp - 0.5f)
        {
            return maxTemp;
        }
        if (step <= 1)
        {
            return Math.Max(MIN_TEMP, Math.Min(maxTemp, (int)Math.Round(raw, MidpointRounding.AwayFromZero)));
        }
        int snapped = (int)Math.Round(raw / step, MidpointRounding.AwayFromZero) * step;
        return Math.Max(MIN_TEMP, Math.Min(maxTemp, snapped));
    }

    private static void ApplyTargetTemp(GameItem plate, int next)
    {
        plate.ModifyTag(MachineHeatingPlate.CURRENT_TARGET_TEMP,
            delegate(TagState state) { state.Enable().SetInt(next); }, false);
        Sync(plate);
    }

    public static void Sync(GameItem plate)
    {
        PlateUi ui;
        if (plate == null || !plates.TryGetValue(plate, out ui))
        {
            return;
        }
        if (!UiGuard.Shown(plate) || !Alive(ui.Slider) || !Alive(ui.ButtonMinus) || !Alive(ui.ButtonPlus))
        {
            return;
        }
        try
        {
            int upgrades = MachineBlender.GetUpgradeCount(plate);
            bool disabled = upgrades < 2;
            if (ui.Slider.isDisabled != disabled)
            {
                ui.Slider.SetDisabled(disabled);
            }
            int target = TargetTemp(plate);
            if (!Mathf.Approximately(ui.Slider.value, target))
            {
                ui.Slider.SetInt(target, false);
            }
            UiGuard.SetText(ui.TempControl, MetaHelper.FormatTemperature(target));

            int step = Step(plate);
            if (ui.LastStep != step)
            {
                string minusText = FormatStepButton("mech_heating_plate_btn_minus", "-", step);
                string plusText = FormatStepButton("mech_heating_plate_btn_plus", "+", step);
                if (ui.ButtonMinus.text != minusText)
                {
                    ui.ButtonMinus.SetText(minusText);
                }
                if (ui.ButtonPlus.text != plusText)
                {
                    ui.ButtonPlus.SetText(plusText);
                }
                ui.LastStep = step;
            }
        }
        catch (Exception e)
        {
            UiGuard.Fail(plate, "heating plate UI sync failed", e);
        }
    }

    private static string FormatStepButton(string locKey, string prefix, int step)
    {
        try
        {
            string template = LocHelper.GetLocalizedMechanic(locKey);
            if (!string.IsNullOrEmpty(template) && template.IndexOf('5') >= 0)
            {
                return template.Replace("5", step.ToString());
            }
        }
        catch
        {
        }
        return prefix + step;
    }

    private static bool Alive(MachinerySlider slider)
    {
        try
        {
            return slider != null && slider.handler != null && slider.handler.rectTransform != null;
        }
        catch
        {
            return false;
        }
    }

    private static bool Alive(MachineryButton button)
    {
        try
        {
            return button != null && button.handler != null && button.handler.rectTransform != null;
        }
        catch
        {
            return false;
        }
    }

    // ---- tooltip ---------------------------------------------------------------------------------------------------

    private static string StepText(GameItem plate)
    {
        return Text.Get("plate_step", Step(plate));
    }

    public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
    {
        if (builder == null || !IsPlateOrStill(item))
        {
            return;
        }
        builder.AddLine(StepText(item), true, RenderHandler.ColorPalette.LightCyan);
    }

    // ---- right-click > Configure window (modeled on Hose.OpenWindow) -----------------------------------------------

    private static CustomUIWindow Window()
    {
        CustomUIWindow window = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(WINDOW_ID) : null;
        return window != null && window.IsAlive ? window : null;
    }

    public static void CloseIfOpen(GameItem plate)
    {
        if (plate != null && openPlate == plate)
        {
            CloseWindow();
        }
    }

    private static void CloseWindow()
    {
        try
        {
            CustomUIWindow window = Window();
            if (window != null)
            {
                window.Close();
            }
        }
        catch
        {
        }
        openPlate = null;
    }

    public static void OpenWindow(GameItem plate)
    {
        try
        {
            if (CustomUIManager.Instance == null || plate == null)
            {
                return;
            }
            CustomUIWindow old = Window();
            if (old != null && openPlate == plate)
            {
                old.Close();
                return;
            }
            Vector2? position = null;
            if (old != null)
            {
                position = old.Rect.anchoredPosition;
                old.Close();
            }
            openPlate = plate;
            string title = plate.GetDisplayName(true);
            CustomUIBuilder builder = CustomUIManager.Instance
                .CreateWindow(WINDOW_ID, title, "paper", null, CustomUIManager.Style.Machinery)
                .SetSize(WINDOW_WIDTH, WINDOW_HEIGHT)
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .OnClose(delegate
                {
                    if (openPlate != null && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.TryPlayOne(openPlate.soundContainerClose);
                    }
                    openPlate = null;
                });

            builder.AddLabel(StepText(plate), STEP_LABEL_ID);
            builder.AddSlider(STEP_MIN, STEP_MAX, Step(plate), delegate(float value)
            {
                if (plate == null)
                {
                    return;
                }
                SetStep(plate, (int)Math.Round(value));
                UpdateWindowLabel(plate);
            }, true, STEP_SLIDER_ID);

            builder.BeginRow(6f, TextAnchor.MiddleCenter);
            for (int s = STEP_MIN; s <= STEP_MAX; s++)
            {
                int chosen = s;
                builder.AddButton(Text.Get("plate_step_btn", chosen), delegate
                {
                    if (plate == null)
                    {
                        return;
                    }
                    SetStep(plate, chosen);
                    UpdateWindowLabel(plate);
                    CustomUIWindow win = Window();
                    CustomUIElement sliderEl = win != null ? win.Get(STEP_SLIDER_ID) : null;
                    if (sliderEl != null)
                    {
                        sliderEl.SetFloat(chosen, false);
                    }
                }, null);
            }
            builder.End();

            if (position.HasValue)
            {
                builder.SetPosition(position.Value);
            }
            else
            {
                builder.Center();
            }
            CustomUIWindow shown = builder.Show();
            FitHeight(shown);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TryPlayOne(plate.soundContainerOpen);
            }
        }
        catch (Exception e)
        {
            Log.Error("opening the heating plate configure window failed", e);
        }
    }

    private static void UpdateWindowLabel(GameItem plate)
    {
        CustomUIWindow window = Window();
        CustomUIElement label = window != null ? window.Get(STEP_LABEL_ID) : null;
        if (label != null)
        {
            label.SetText(StepText(plate));
        }
    }

    private static void FitHeight(CustomUIWindow window)
    {
        if (window == null || window.Rect == null || window.frame == null || window.frame.contentRoot == null)
        {
            return;
        }
        RectTransform content = window.frame.contentRoot;
        float height = window.Rect.rect.height;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        float chrome = height - content.rect.height;
        float wanted = Mathf.Ceil(LayoutUtility.GetPreferredHeight(content) + chrome);
        if (Mathf.Approximately(wanted, height))
        {
            return;
        }
        window.SetSize(WINDOW_WIDTH, wanted);
        Vector2 position = window.Rect.anchoredPosition;
        position.y += (1f - window.Rect.pivot.y) * (height - wanted);
        window.Rect.anchoredPosition = position;
    }

    // ---- debug kit -------------------------------------------------------------------------------------------------

    public static void GiveTestKit()
    {
        try
        {
            GameItem plate = DirectoryMaster.Item(PLATE_ID, true);
            if (plate != null)
            {
                GameGridInventory modules = MachineHelper.GetBodyStorage(plate, 0) as GameGridInventory;
                if (modules != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        GameItem mod = DirectoryMaster.Item("chem_module", true);
                        if (mod != null)
                        {
                            GraphUtils.TryAcceptAll(modules, mod);
                        }
                    }
                }
                GraphUtils.EmporiumTryAdd(plate);
            }
            GameItem water = DirectoryMaster.Item("bottled_water", true);
            if (water != null)
            {
                GraphUtils.EmporiumTryAdd(water);
            }
        }
        catch (Exception e)
        {
            Log.Error("heating plate test kit failed", e);
        }
    }
}

[HarmonyPatch(typeof(MachineHeatingPlate), "HeatingPlate")]
public static class HeatingPlateControlPatch
{
    [HarmonyPriority(Priority.High)]
    private static void Postfix(GameItem __result)
    {
        try
        {
            HeatingPlateControl.Attach(__result);
        }
        catch (Exception e)
        {
            Log.Error("heating plate control patch failed", e);
        }
    }
}
