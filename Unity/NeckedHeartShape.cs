using System;
using UnityEngine;

namespace HeartBalloon
{
    /// <summary>
    /// Necked Heart. Builds three local-space poses for the stock Heart
    /// solver. The caller owns the mesh, volume normalization and simulation.
    /// </summary>
    public static class NeckedHeartShape
    {
        public const float StartFill = .72f;
        public const float FinishFrom = .86f;
        public const float EndFill = .95f;
        const float FullRoundness = .24f;
        const float Shoulder = .245f;

        static void ValidateHeart(Vector3[] rest, Vector3[] sphereDirections)
        {
            if (rest == null) throw new ArgumentNullException(nameof(rest));
            if (sphereDirections == null) throw new ArgumentNullException(nameof(sphereDirections));
            if (rest.Length == 0 || rest.Length != sphereDirections.Length)
                throw new ArgumentException("Provide one direction for each Heart vertex.");
        }

        /// <summary>
        /// Make a separate rest pose from the original Heart vertices, normalized
        /// to their enclosed volume. Use the original inputs for BuildPoses too.
        /// </summary>
        public static Vector3[] BuildStarter(Vector3[] rest, Vector3[] sphereDirections,
                                             int[] triangles, float restVolume)
        {
            ValidateHeart(rest, sphereDirections);
            if (triangles == null) throw new ArgumentNullException(nameof(triangles));
            if (triangles.Length % 3 != 0) throw new ArgumentException("Incomplete triangle.");
            if (!(restVolume > 0) || float.IsInfinity(restVolume))
                throw new ArgumentOutOfRangeException(nameof(restVolume));
            float bottom = rest[0].y, top = bottom;
            foreach (var p in rest) {
                bottom = Mathf.Min(bottom, p.y);
                top = Mathf.Max(top, p.y);
            }
            float height = top - bottom;
            var starter = (Vector3[])rest.Clone();
            var center = Vector3.zero;
            for (int i = 0; i < starter.Length; ++i) {
                var d = sphereDirections[i];
                float u = Mathf.Acos(Mathf.Clamp(-d.y, -1, 1)) / Mathf.PI;
                if (u < .18f) {
                    // In body heights: round the hose end, then continue
                    // along the same tangent and flare into the lower slopes.
                    var join = new Vector2(.082f, -.021f);
                    var section = u < .09f
                        ? Cubic(new Vector2(0, -.125f), new Vector2(.077f, -.125f),
                                new Vector2(.066f, -.083f), join, u / .09f)
                        : Cubic(join, new Vector2(.098f, .041f), new Vector2(.154f, .061f),
                                new Vector2(.221f, .104f), (u - .09f) / .09f);
                    var outward = new Vector3(d.x, 0, d.z).normalized;
                    var neck = outward * (height * section.x) + Vector3.up * (bottom + height * section.y);
                    float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.09f, .18f, u));
                    starter[i] = Vector3.Lerp(neck, rest[i], blend);
                }
                center += starter[i];
            }

            // Keep the stock air volume, pump timing and hose attachment.
            center /= starter.Length;
            for (int i = 0; i < starter.Length; ++i) starter[i] -= center;
            float sixVolume = 0;
            for (int i = 0; i < triangles.Length; i += 3)
                sixVolume += Vector3.Dot(starter[triangles[i]],
                    Vector3.Cross(starter[triangles[i + 1]], starter[triangles[i + 2]]));
            if (!(Mathf.Abs(sixVolume) > 0) || float.IsInfinity(sixVolume))
                throw new ArgumentException("The Heart mesh must enclose a nonzero volume.");
            float scale = Mathf.Pow(6 * restVolume / Mathf.Abs(sixVolume), 1f / 3f);
            for (int i = 0; i < starter.Length; ++i) starter[i] *= scale;
            return starter;
        }

        /// <summary>
        /// Call once per shape change, before uploading the solver buffers.
        /// Inputs use the original Heart's orientation and vertex order.
        /// Each direction is the corresponding unit vector on the source sphere.
        /// Both output arrays are new and can be cached for subsequent frames.
        /// </summary>
        public static void BuildPoses(Vector3[] rest, Vector3[] sphereDirections, float sphereRadius,
                                      out Vector3[] tapered, out Vector3[] finished)
        {
            ValidateHeart(rest, sphereDirections);
            if (!(sphereRadius > 0) || float.IsInfinity(sphereRadius))
                throw new ArgumentOutOfRangeException(nameof(sphereRadius));

            tapered = new Vector3[rest.Length];
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            for (int i = 0; i < tapered.Length; ++i) {
                tapered[i] = Vector3.Lerp(rest[i], sphereDirections[i] * sphereRadius, FullRoundness);
                bottom = Mathf.Min(bottom, tapered[i].y);
                top = Mathf.Max(top, tapered[i].y);
            }
            float height = top - bottom;
            if (!(height > 0) || float.IsInfinity(height))
                throw new ArgumentException("Heart vertices must span a nonzero height.");

            finished = (Vector3[])tapered.Clone();
            // The stock Heart is turned 45 degrees around its vertical axis.
            var toHeart = Quaternion.Euler(0, -45, 0);
            var depthAxis = Quaternion.Inverse(toHeart) * Vector3.forward;
            for (int i = 0; i < tapered.Length; ++i) {
                Vector3 d = sphereDirections[i];
                if (d.y > .7f) {
                    float x = Mathf.Abs((toHeart * tapered[i]).x) / height;
                    float center = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.03f, .245f, x));
                    float crown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.7f, 1, d.y));
                    finished[i].y += height * .028f * center * crown;
                }
                var outward = new Vector3(d.x, 0, d.z).normalized;
                if (d.y < 0) {
                    float u = Mathf.Acos(Mathf.Clamp(-d.y, 0, 1)) / Mathf.PI;
                    float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Shoulder, .5f, u));
                    tapered[i] = Vector3.Lerp(NeckPoint(u, false, outward, height, bottom), tapered[i], blend);
                    finished[i] = Vector3.Lerp(NeckPoint(u, true, outward, height, bottom), finished[i], blend);
                }
                finished[i] = RoundBody(finished[i], outward, depthAxis, top, height);
                finished[i].y += FrontLift(toHeart * finished[i], top, height);
            }
        }

        // Adjust depth only, blending the elliptical profile into the lobes and neck.
        static Vector3 RoundBody(Vector3 point, Vector3 outward, Vector3 depthAxis, float top, float height)
        {
            float h = (top - point.y) / height;
            if (h >= 1) return point;
            float original = Vector3.Dot(point, depthAxis);
            float y = (h - .55f) / .55f;
            float radius = .438f * height * Mathf.Sqrt(Mathf.Max(0, 1 - y*y));
            float depth = Mathf.SmoothStep(1.095f * original, radius * Vector3.Dot(outward, depthAxis),
                                           Mathf.InverseLerp(.11f, .46f, h));
            float weight = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.74f, 1, h));
            return point + depthAxis * ((depth - original) * weight);
        }

        // Negative Z in the heart frame is the front. The finished surface
        // rises about 25 cm below the dip at 95% fill for a 130 m³ maximum.
        static float FrontLift(Vector3 point, float top, float height)
        {
            float h = (top - point.y) / height;
            if (point.z >= 0 || h <= .022f) return 0;
            float x = point.x / (.31f * height);
            float y = Mathf.Max(0, h - .245f) / .242f;
            float falloff = 1 - x*x - y*y;
            if (falloff <= 0) return 0;
            float t = Mathf.Clamp01(-point.z / (.326f * height));
            float front = t*t*t * (4 - 3*t);
            float crown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.022f, .098f, h));
            return .044f * height * front * falloff*falloff*falloff * crown;
        }

        // Cubic controls are (radius, height above the base) in body heights.
        // Start tangent to the tip, then flare smoothly into the lower body.
        static Vector3 NeckPoint(float u, bool finished, Vector3 outward, float height, float bottom)
        {
            float endCap = finished ? .10f : .08f;
            var rim = finished ? new Vector2(.148f, -.41f) : new Vector2(.12f, -.405f);
            var root = new Vector2(.235f, 0);
            Vector2 section;
            if (u < endCap) {
                float t = u / endCap;
                section = finished
                    ? Cubic(new Vector2(0, -.55f), new Vector2(.076f, -.55f), new Vector2(.123f, -.55f), rim, t)
                    : Cubic(new Vector2(0, -.50f), new Vector2(.089f, -.50f), new Vector2(.104f, -.473f), rim, t);
            } else if (u < Shoulder) {
                float t = (u - endCap) / (Shoulder - endCap);
                section = finished
                    ? Cubic(rim, new Vector2(.173f, -.27f), new Vector2(.152f, -.073f), root, t)
                    : Cubic(rim, new Vector2(.153f, -.265f), new Vector2(.148f, -.078f), root, t);
            } else {
                section = root + new Vector2(1.7f, 1.49f) * (u - Shoulder);
            }
            return outward * (height * section.x) + Vector3.up * (bottom + height * section.y);
        }

        static Vector2 Cubic(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float s = 1 - t;
            return a * (s*s*s) + b * (3*s*s*t) + c * (3*s*t*t) + d * (t*t*t);
        }

        /// <summary>Sequential lerp factors, in solver order. They do not sum to one.</summary>
        public readonly struct Weights
        {
            public readonly float Finished, Tapered, Sphere;

            internal Weights(float finished, float tapered, float sphere)
            {
                Finished = finished;
                Tapered = tapered;
                Sphere = sphere;
            }

            /// <summary>Reference evaluation before the normal solver volume and contact passes.</summary>
            public Vector3 Evaluate(Vector3 rest, Vector3 finished, Vector3 tapered, Vector3 spherePoint)
            {
                var point = Vector3.Lerp(rest, finished, Finished);
                point = Vector3.Lerp(point, tapered, Tapered);
                return Vector3.Lerp(point, spherePoint, Sphere);
            }
        }

        /// <summary>
        /// Compute once per solver update. Pass the game's original roundness
        /// for this frame and the smoothed target volume, including rest volume.
        /// </summary>
        public static Weights GetWeights(float targetVolume, float restVolume,
                                         float maximumVolume, float roundness)
        {
            float fill = Mathf.InverseLerp(restVolume, maximumVolume, targetVolume);
            float growth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(StartFill, EndFill, fill));
            float finish = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FinishFrom, EndFill, fill));
            float finalWeight = growth * finish;
            float restWeight = (1 - growth) * (1 - FullRoundness);
            float sphereBlend = Mathf.Min(roundness, FullRoundness) * (1 - growth);
            return new Weights(finalWeight / (restWeight + finalWeight),
                               growth * (1 - finish) / (1 - sphereBlend), sphereBlend);
        }
    }
}
