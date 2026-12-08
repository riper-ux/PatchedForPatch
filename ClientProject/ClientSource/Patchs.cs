using Barotrauma.Items.Components;
using Barotrauma.Particles;
using Barotrauma.Sounds;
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
                    //LuaCsLogger.Log($"Added Item: {__instance.Item.ID}");
                }
                PatchedForPatch.Plugin._itemValues[__instance.Item.ID] += 0.06f;
                if (PatchedForPatch.Plugin._itemValues[__instance.Item.ID] > 1.5f && character != null)
                {
                    character.CharacterHealth.ApplyAffliction(character.AnimController.GetLimb(LimbType.LeftArm), new Affliction(AfflictionPrefab.Burn, 1f * PatchedForPatch.Plugin._itemValues[__instance.Item.ID]));
                    character.CharacterHealth.ApplyAffliction(character.AnimController.GetLimb(LimbType.RightArm), new Affliction(AfflictionPrefab.Burn, 1f * PatchedForPatch.Plugin._itemValues[__instance.Item.ID]));
                    //LuaCsLogger.Log($"Burned: {__instance.Item.ID}");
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
    private static Dictionary<ushort, int> _beepCounters = new Dictionary<ushort, int>();
    
    [HarmonyPostfix]
    public static void Postfix()
    {
        var keysToRemove = new List<ushort>();
        
        foreach (var kvp in PatchedForPatch.Plugin._itemValues)
        {
            ushort id = kvp.Key;
            float heat = kvp.Value;
            
            if (heat <= 0f)
            {
                keysToRemove.Add(id);
                continue;
            }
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
            heat = PatchedForPatch.Plugin._itemValues[id];
            
            if (heat >= 1f)
            {
                if (!_beepCounters.ContainsKey(id))
                {
                    _beepCounters[id] = 0;
                }
                
                _beepCounters[id]++;
                
                // 60 тиков -> 1 сек, 30 тиков -> 0.5 сек
                float clampedHeat = Microsoft.Xna.Framework.MathHelper.Clamp(heat, 1f, 2f);
                int interval = (int)(60f / MathF.Pow(2f, (clampedHeat - 1f) / 0.5f));
                
                if (_beepCounters[id] >= interval)
                {
                    _beepCounters[id] = 0;
                    if (PatchedForPatch.Plugin.mySound != null)
                    {
                        PatchedForPatch.Plugin.mySound.Play(1,500,itm.WorldPosition);
                        LuaCsLogger.Log($"Beep.ogg: {id}");
                    }
                    else
                    {
                        LuaCsLogger.Log($"Beep Error: {id}");
                    }
                }

                var rnd = new Random();
                float randomX = (float)(rnd.NextDouble() * 4 - 2);
                GameMain.ParticleManager.CreateParticle("steam", itm.WorldPosition,new Vector2(randomX,2));
            }
        }
        
        foreach (var key in keysToRemove)
        {
            PatchedForPatch.Plugin._itemValues.Remove(key);
            _beepCounters.Remove(key);
        }
    }
}
