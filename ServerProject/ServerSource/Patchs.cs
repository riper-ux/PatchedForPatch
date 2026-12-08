using Barotrauma.Items.Components;
using HarmonyLib;
using PatchedForPatch;

[HarmonyPatch(typeof(RangedWeapon), "Use")] 
public static class Patch_RangedWeapon_Use
{
    [HarmonyPrefix]
    public static bool Prefix(RangedWeapon  __instance, float deltaTime, Character character)
    {
        if (__instance.Item.Prefab.Identifier == "ek_laserrifle")
        {
            if (__instance.ReloadTimer <= 0f)
            {
                if (PatchedForPatch.Plugin._itemValues.ContainsKey(__instance.Item.ID) == false)
                {
                    PatchedForPatch.Plugin._itemValues[__instance.Item.ID] = 0f;
                    LuaCsLogger.Log($"Added Item: {__instance.Item.ID}");
                }

                PatchedForPatch.Plugin._itemValues[__instance.Item.ID] += 0.06f;
                if (PatchedForPatch.Plugin._itemValues[__instance.Item.ID] > 1.5f && character != null)
                {
                    character.CharacterHealth.ApplyAffliction(character.AnimController.GetLimb(LimbType.LeftArm),
                        new Affliction(AfflictionPrefab.Burn, 1f * PatchedForPatch.Plugin._itemValues[__instance.Item.ID]));
                    character.CharacterHealth.ApplyAffliction(character.AnimController.GetLimb(LimbType.RightArm),
                        new Affliction(AfflictionPrefab.Burn, 1f * PatchedForPatch.Plugin._itemValues[__instance.Item.ID]));
                    LuaCsLogger.Log($"Burned: {__instance.Item.ID}");
                    if (PatchedForPatch.Plugin._itemValues[__instance.Item.ID] > 3f && character != null)
                    {
                        var strengh = __instance.Item.GetComponent<ItemContainer>().Inventory.GetItemAt(0).Condition / 100;
                        character.CharacterHealth.ApplyAffliction(character.AnimController.GetLimb(LimbType.Torso), new Affliction(AfflictionPrefab.Stun, 20f * strengh));
                        var exp = new Explosion(300.0f * strengh, strengh, 30f * strengh, 0f, 0f);
                        exp.shockwave = true;
                        exp.smoke = true;
                        exp.sparks = true;
                        exp.Explode(__instance.Item.WorldPosition, __instance.Item.GetComponent<ItemContainer>().Inventory.GetItemAt(0));
                        __instance.Item.GetComponent<ItemContainer>().Inventory.GetItemAt(0).Remove();
                    }
                }
            }
        }

        return true;
    }
}

[HarmonyPatch(typeof(GameMode), "Update")] 
public static class Patch_GameMode_Update
{
    private static int _frameCounter = 0;
    [HarmonyPostfix]
    public static void Postfix()
    {
        foreach (var varid in PatchedForPatch.Plugin._itemValues)
        {
            if (varid.Value > 0)
            {
                var id = varid.Key;
                var heat = varid.Value;
                var itm = Entity.FindEntityByID(id) as Item;
                if (itm == null) continue;
                if (itm.inWater)
                { 
                    PatchedForPatch.Plugin._itemValues[id] -= ((1f / 3600f) * Math.Clamp(heat, 1f, 2f)) * 2;
                }
                else
                { 
                    PatchedForPatch.Plugin._itemValues[id] -= ((1f / 3600f) * Math.Clamp(heat, 1f, 2f));
                }
            }
        }

        var itms = Item.ItemList;
        var toRemove = new List<Item>();
        foreach (var itm in itms)
        {
            if (itm.Prefab.Identifier != "lk_nucmobilebattery") continue;
            var fuel = itm.GetComponent<ItemContainer>().Inventory.GetItemAt(0);
            if (itm.Condition != 0)
            {
                if (fuel == null || fuel.Condition == 0f)
                {
                    itm.SetCondition(itm.Condition - 0.5f/60f, true);
                    continue;
                }
                var gain = (1f / 60f);
                if (itm.Condition != itm.MaxCondition)
                {
                    var ga = Math.Clamp((itm.MaxCondition - itm.Condition), 0f, gain);
                    fuel.SetCondition(fuel.Condition - (ga / 50f), true);
                    itm.SetCondition(itm.Condition + ga, true);
                }
                else
                {
                    fuel.SetCondition(fuel.Condition - (gain / 1000f), true);
                }

                var step = 8f / 60f;
                if (itm.ParentInventory != null && itm.ParentInventory is CharacterInventory)
                {
                    var chrinv = itm.ParentInventory as CharacterInventory;
                    var array = chrinv.AllItems.ToList();
                    for (int i = 0; i < array.Count; i++)
                    {
                        var item = array[i];
                        if (item.GetComponent<ItemContainer>() != null)
                        {
                            foreach (var it in item.GetComponent<ItemContainer>().Inventory.AllItems)
                            {
                                array.Add(it);
                            }
                        }
                        if (item.Tags.Contains("mobilebattery") == false || item.Condition >= item.MaxCondition) continue;
                        var gan = Math.Clamp((item.MaxCondition - item.Condition), 0f, step);
                        item.SetCondition(item.Condition + gan, true);
                        itm.SetCondition(itm.Condition - gan, true);
                    }
                }
            }
            else
            {
                var strengh = fuel?.Condition ?? 0f;
                var exp = new Explosion(10f * strengh, 0.1f * strengh, 1f * strengh, 0.5f * strengh, 0f); 
                exp.shockwave = true; 
                exp.smoke = true; 
                exp.sparks = true; 
                exp.Explode(itm.WorldPosition, itm); 
                toRemove.Add(fuel);
                toRemove.Add(itm);
            }
        }
        foreach (var item in toRemove)
        {
            Entity.Spawner.AddEntityToRemoveQueue(item);
        }
    }
}