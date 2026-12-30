// Compare the Unity helper against the mod's actual solver data and blend hooks.
using System;
using System.Linq;
using HarmonyLib;
using HeartBalloon;
using Unity.Collections;
using UnityEngine;

static class CompareSource
{
    static T Field<T>(BalloonBodyPhysics body, string name) =>
        (T)AccessTools.Field(typeof(BalloonBodyPhysics), name).GetValue(body);

    public static string Verify(BalloonBodyPhysics body)
    {
        var stock = CheckHeart.StockRest;
        var dirs = Field<Vector3[]>(body, "sphereDirections");
        var radius = Field<float>(body, "customShapeSphereRadius");
        float start = Field<float>(body, "restVolume");
        float max = body.Definition.maximumVolume;
        var triangles = Field<int[]>(body, "triangles");
        var baseCopy = (Vector3[])stock.Clone();
        var dirCopy = (Vector3[])dirs.Clone();
        var rest = NeckedHeartShape.BuildStarter(stock, dirs, triangles, start);
        NeckedHeartShape.BuildPoses(stock, dirs, radius, out var tapered, out var finished);
        if (!stock.SequenceEqual(baseCopy) || !dirs.SequenceEqual(dirCopy))
            throw new Exception("The Unity helper modified the input arrays");
        if (!rest.SequenceEqual(Field<Vector3[]>(body, "rest")) ||
            !rest.SequenceEqual(Field<NativeArray<Vector3>>(body, "solverRest").ToArray()) ||
            !tapered.SequenceEqual(Field<Vector3[]>(body, "inflatedShape")) ||
            !finished.SequenceEqual(Field<Vector3[]>(body, "normalLateRest")))
            throw new Exception("Unity and plugin poses differ");

        float starterVolume = 0;
        for (int i = 0; i < triangles.Length; i += 3)
            starterVolume += Vector3.Dot(rest[triangles[i]],
                Vector3.Cross(rest[triangles[i + 1]], rest[triangles[i + 2]])) / 6;
        if (Mathf.Abs(Mathf.Abs(starterVolume) - start) > start * .00001f)
            throw new Exception("Starter does not enclose the stock volume");

        int tip = Field<int>(body, "nozzleVertex");
        float previous = 0;
        for (int step = 720; step <= 950; ++step) {
            float volumeAtStep = Mathf.Lerp(start, max, step / 1000f);
            var w = NeckedHeartShape.GetWeights(volumeAtStep, start, max, .24f);
            float y = w.Evaluate(rest[tip], finished[tip], tapered[tip], dirs[tip] * radius).y;
            if (step > 720 && (y >= previous || previous - y > .007f * radius))
                throw new Exception($"Abrupt or reversed growth at {step / 10f}%");
            previous = y;
        }

        var plugin = AccessTools.TypeByName("HeartBalloon.NeckedHeart");
        var finish = AccessTools.Method(plugin, "FinishNeck");
        var inflate = AccessTools.Method(plugin, "Inflate");
        int cases = 0;
        for (int percent = 0; percent <= 300; ++percent) {
            float volume = Mathf.LerpUnclamped(start, max, percent / 100f);
            foreach (float roundness in new[] { 0f, .12f, .24f, .7f, 1f }) {
                object[] a = { body, volume, start, 0f };
                object[] b = { body, volume, start, roundness, 0f };
                finish.Invoke(null, a);
                inflate.Invoke(null, b);
                var w = NeckedHeartShape.GetWeights(volume, start, max, roundness);
                if (w.Finished != (float)a[3] || w.Tapered != (float)b[3] || w.Sphere != (float)b[4])
                    throw new Exception($"Blend differs at {percent}% and roundness {roundness}");
                for (int i = 0; i < rest.Length; ++i) {
                    var sphere = dirs[i] * radius;
                    var point = w.Evaluate(rest[i], finished[i], tapered[i], sphere);
                    if (!(point.sqrMagnitude < 1000f) ||
                        (percent <= 72 && point != Vector3.Lerp(rest[i], sphere, Mathf.Min(roundness, .24f))) ||
                        (percent >= 95 && point != finished[i]))
                        throw new Exception($"Invalid target at {percent}% for vertex {i}");
                }
                ++cases;
            }
        }
        return $"Unity helper matches all three {rest.Length}-vertex poses and all {cases} blend cases.";
    }
}
