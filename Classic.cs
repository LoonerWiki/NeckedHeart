using BepInEx;
using HarmonyLib;
using Unity.Collections;
using UnityEngine;

namespace HeartBalloon
{
    [BepInPlugin(Id, Label, "1.1.8")]
    public sealed partial class NeckedHeart
    {
        const string Id = "local.balloonpump.neckedheart";
        const string Label = "Necked Heart";
        const string IconPath = "UI/Balloons/necked-heart";
        const string Shortcut = "-neckedHeart";

        static void PatchShape(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(BalloonBodyPhysics), "InitialiseSolverMirrors"),
                          prefix: Hook(nameof(PrepareShape)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(BalloonBodyPhysics), "FilledShapeGrowth"),
                          postfix: Hook(nameof(FinishNeck)));
        }

        static void PrepareShape(BalloonBodyPhysics __instance, ref Vector3[] ___rest, Vector3[] ___sphereDirections,
                                 int[] ___triangles, float ___restVolume, NativeArray<Vector3> ___solverRest,
                                 Vector3[] ___customShapeTarget,
                                 float ___customShapeSphereRadius, ref Vector3[] ___inflatedShape,
                                 ref Vector3[] ___normalLateRest)
        {
            if (!Owns(__instance.Definition)) return;
            // Compute the full neck from the original input so the short
            // extension disappears with the rest weight as inflation advances.
            NeckedHeartShape.BuildPoses(___rest, ___sphereDirections, ___customShapeSphereRadius,
                                        out ___inflatedShape, out ___normalLateRest);
            ___rest = NeckedHeartShape.BuildStarter(___rest, ___sphereDirections, ___triangles, ___restVolume);
            ___solverRest.CopyFrom(___rest);
            ___rest.CopyTo(___customShapeTarget, 0);
        }

        // The 1.1.5 weights hold the finished pose above 95%. The game's
        // existing volume normalization scales it even above the dial limit.
        static void FinishNeck(BalloonBodyPhysics __instance, float ___targetVolume, float ___restVolume,
                               ref float __result)
        {
            if (Owns(__instance.Definition))
                __result = NeckedHeartShape.GetWeights(___targetVolume, ___restVolume, variant.maximumVolume, 0).Finished;
        }

        static void Inflate(BalloonBodyPhysics __instance, float ___targetVolume, float ___restVolume,
                            ref float roundness, ref float sphereBlend)
        {
            if (!Owns(__instance.Definition)) return;
            var w = NeckedHeartShape.GetWeights(___targetVolume, ___restVolume, variant.maximumVolume, roundness);
            roundness = w.Tapered;
            sphereBlend = w.Sphere;
        }

        static void SmoothSurface(BalloonBodyPhysics __instance)
        {
            if (Owns(__instance.Definition) && !variant.HasCharacter) buildRenderDetails(__instance);
        }
    }
}
