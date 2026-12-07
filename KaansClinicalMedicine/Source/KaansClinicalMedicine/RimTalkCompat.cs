using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace KaansClinicalMedicine
{
    public static class RimTalkCompat
    {
        private const string ModId = "kaan.clinicalmedicine";
        private static bool registered;

        public static void TryRegister()
        {
            if (registered) return;
            try
            {
                Type apiType = AccessTools.TypeByName("RimTalk.API.RimTalkPromptAPI");
                if (apiType == null) return;

                MethodInfo regMethod = AccessTools.Method(
                    apiType, "RegisterPawnVariable",
                    new[] { typeof(string), typeof(string), typeof(Func<Pawn, string>), typeof(string), typeof(int) });
                if (regMethod != null)
                {
                    regMethod.Invoke(null, new object[]
                    {
                        ModId, "bloodtype",
                        (Func<Pawn, string>)(p =>
                        {
                            CompClinicalPatient cp = p?.GetComp<CompClinicalPatient>();
                            return cp != null ? BloodTypeUtility.GetLabel(cp.BloodType) : string.Empty;
                        }),
                        "Pawn ABO/Rh blood type (Kaan's Clinical Medicine)",
                        74
                    });
                }

                Type catPawnType = AccessTools.TypeByName("RimTalk.API.ContextCategories+Pawn");
                Type catStructType = AccessTools.TypeByName("RimTalk.API.ContextCategory");
                Type injectPosType = AccessTools.TypeByName("RimTalk.API.ContextHookRegistry+InjectPosition");
                if (catPawnType != null && catStructType != null && injectPosType != null)
                {
                    FieldInfo anchorField = AccessTools.Field(catPawnType, "Health") ?? AccessTools.Field(catPawnType, "Race");
                    MethodInfo injectMethod = AccessTools.Method(
                        apiType, "InjectPawnSection",
                        new[] { typeof(string), typeof(string), catStructType, injectPosType, typeof(Func<Pawn, string>), typeof(int) });
                    if (anchorField != null && injectMethod != null)
                    {
                        object anchorVal = anchorField.GetValue(null);
                        object afterVal = Enum.Parse(injectPosType, "After");
                        injectMethod.Invoke(null, new object[]
                        {
                            ModId, "clinical_status", anchorVal, afterVal,
                            (Func<Pawn, string>)BuildContextSection, 66
                        });
                    }
                }

                registered = true;
                Log.Message("[Kaan's Clinical Medicine] RimTalk detected — enabled {{pawn.bloodtype}} and clinical health awareness.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Kaan's Clinical Medicine] Optional RimTalk integration skipped: {ex.Message}");
            }
        }

        private static string BuildContextSection(Pawn pawn)
        {
            if (!(ClinicalMedicineMod.Settings?.enableRimTalkIntegration ?? true)) return null;
            if (pawn == null || !pawn.RaceProps.Humanlike) return null;
            CompClinicalPatient cp = pawn.GetComp<CompClinicalPatient>();
            if (cp == null) return null;

            var parts = new List<string> { $"Blood Type {BloodTypeUtility.GetLabel(cp.BloodType)}" };
            if (cp.TimesRevived > 0) parts.Add($"Survived Code Blue x{cp.TimesRevived}");
            if (pawn.health?.hediffSet != null)
            {
                foreach (Hediff h in pawn.health.hediffSet.hediffs)
                {
                    if (h.def.defName.StartsWith("CM_") && h.def.isBad)
                        parts.Add(h.LabelCap);
                }
            }
            return "Clinical: " + string.Join(", ", parts);
        }
    }
}
