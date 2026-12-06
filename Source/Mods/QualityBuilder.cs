using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using Verse;

namespace Multiplayer.Compat;

/// <summary>Quality Builder by Hatti, and pkp24's continuation under the same package ID, which runs on 1.7</summary>
/// <see href="https://steamcommunity.com/sharedfiles/filedetails/?id=754637870"/>
/// <see href="https://steamcommunity.com/sharedfiles/filedetails/?id=3512466087"/>
/// <see href="https://github.com/pkp24/QualityBuilder"/>
[MpCompatFor("hatti.qualitybuilder")]
internal class QualityBuilder
{
    private static AccessTools.FieldRef<object, List<object>> _menuSelectionField;
    private static FieldInfo _designatorQualityField;

    // The loader passes the mod's content pack; this patch has no use for it.
    public QualityBuilder(ModContentPack _)
    {
        var builderCompType = AccessTools.TypeByName("QualityBuilder.CompQualityBuilder");
        var toggleCommandType = AccessTools.TypeByName("QualityBuilder.CompQualityBuilder+ToggleCommand");
        var designatorType = AccessTools.TypeByName("QualityBuilder._Designator_SkilledBuilder");

        // The gizmo's on/off toggle.
        MP.RegisterSyncMethod(builderCompType, "ToggleSkilled");

        // The quality picked in the gizmo's right-click menu, for every selected building.
        var menuMethod = QualityLambda(toggleCommandType);
        if (AccessTools.Field(menuMethod.DeclaringType, "selected") != null)
        {
            // The continuation captures the selection when the menu opens.
            _menuSelectionField = AccessTools.FieldRefAccess<List<object>>(menuMethod.DeclaringType, "selected");
            MP.RegisterSyncWorker<object>(SyncMenuSelection, menuMethod.DeclaringType, shouldConstruct: true);
            MP.RegisterSyncMethod(menuMethod);
        }
        else
        {
            // The original reads the selection when the option is chosen.
            MP.RegisterSyncWorker<object>(SyncTypes, menuMethod.DeclaringType);
            MP.RegisterSyncMethod(menuMethod).SetContext(SyncContext.MapSelected);
        }

        // The quality picked in the designator's right-click menu.
        _designatorQualityField = AccessTools.Field(designatorType, "curQualityCat");
        if (_designatorQualityField is { IsStatic: false })
        {
            // The continuation keeps it on the designator, and Multiplayer builds a new designator for each synced
            // designation: send it with the designation.
            MP.RegisterSyncWorker<Designator>(SyncSkilledDesignator, designatorType, shouldConstruct: true);
        }
        else
        {
            // The original keeps it in a static field, which every peer sets.
            var designatorMethod = QualityLambda(designatorType);
            MP.RegisterSyncWorker<object>(SyncTypes, designatorMethod.DeclaringType);
            MP.RegisterSyncMethod(designatorMethod);
        }
    }

    /// <summary>The lambda of a RightClickFloatMenuOptions getter that sets the picked quality.</summary>
    private static MethodInfo QualityLambda(Type type)
    {
        var argTypes = new[] { typeof(QualityCategory) };
        var method = type.GetNestedTypes(AccessTools.all).Prepend(type)
            .Select(t => MpMethodUtil.GetFirstMethodBySignature(t, argTypes))
            .FirstOrDefault(m => m != null && m.Name.Contains("RightClickFloatMenuOptions"));
        return method ?? throw new MissingMethodException($"No quality option lambda in {type.FullName}");
    }

    private static void SyncTypes(SyncWorker sync, ref object c)
    {
        if (sync.isWriting)
        {
            sync.Write(c.GetType());
        }
        else
        {
            c = Activator.CreateInstance(sync.Read<Type>());
        }
    }

    private static void SyncMenuSelection(SyncWorker sync, ref object closure)
    {
        if (sync.isWriting)
        {
            sync.Write(_menuSelectionField(closure).OfType<Thing>().ToList());
        }
        else
        {
            _menuSelectionField(closure) = [.. sync.Read<List<Thing>>()];
        }
    }

    private static void SyncSkilledDesignator(SyncWorker sync, ref Designator designator)
    {
        if (sync.isWriting)
        {
            var quality = (QualityCategory?)_designatorQualityField.GetValue(designator);
            sync.Write(quality.HasValue);
            if (quality.HasValue)
            {
                sync.Write(quality.Value);
            }
        }
        else if (sync.Read<bool>())
        {
            _designatorQualityField.SetValue(designator, (QualityCategory?)sync.Read<QualityCategory>());
        }
    }
}