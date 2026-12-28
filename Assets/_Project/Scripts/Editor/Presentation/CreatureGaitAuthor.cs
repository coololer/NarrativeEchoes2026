using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    internal static partial class CreatureRigAuthor
    {
        private static readonly Vector3[] LunarTailArc =
        {
            new Vector3(.13f, .235f, -.366f), new Vector3(.37f, .201f, -.438f),
            new Vector3(.63f, .265f, -.526f), new Vector3(.79f, .439f, -.585f),
            new Vector3(.735f, .686f, -.662f),
        };

        private static string LunarTailName(int segment, int side) => $"Tail{segment + 1:00}_{(side < 0 ? "L" : "R")}";

        private static Vector3 QuadrupedJoint(string id, bool front, int segment, float side)
        {
            if (id == "mon_dewfin_baby")
            {
                if (front) return segment switch
                {
                    0 => new Vector3(side * .46f, .15f, .400f),
                    1 => new Vector3(side * .47f, .080f, .390f),
                    _ => new Vector3(side * .51f, .030f, .491f),
                };
                return segment switch
                {
                    0 => new Vector3(side * .425f, .148f, -.287f),
                    1 => new Vector3(side * .430f, .071f, -.422f),
                    _ => new Vector3(side * .457f, .027f, -.321f),
                };
            }
            bool royal = id == "mon_emberkit_ult";
            float bias = royal ? -.021f : -.089f;
            if (royal)
            {
                if (front) return segment switch
                {
                    0 => new Vector3(side * .161f + bias, .315f, .442f),
                    1 => new Vector3(side * .179f + bias, .155f, .386f),
                    _ => new Vector3(side * .223f + bias, .044f, .488f),
                };
                return segment switch
                {
                    0 => new Vector3(side * .228f + bias, .312f, -.069f),
                    1 => new Vector3(side * .251f + bias, .145f, -.226f),
                    _ => new Vector3(side * .272f + bias, .041f, -.108f),
                };
            }
            if (front) return segment switch
            {
                0 => new Vector3(side * .332f + bias, .349f, .453f),
                1 => new Vector3(side * .321f + bias, .174f, .470f),
                _ => new Vector3(side * .336f + bias, .046f, .556f),
            };
            return segment switch
            {
                0 => new Vector3(side * .386f + bias, .337f, -.025f),
                1 => new Vector3(side * .380f + bias, .142f, -.207f),
                _ => new Vector3(side * .399f + bias, .040f, -.112f),
            };
        }

        private static void PaintLunarTail(Vector3 p, float mass, Action<string, float> put)
        {
            if (mass <= 0) return;
            int side = p.x < 0 ? -1 : 1;
            p.x = Mathf.Abs(p.x);
            float split = BlendRegion(.072f, .26f, p.x);
            put("Tail", mass * (1 - split));
            if (split <= 0) return;
            float progress = 0;
            float closest = float.PositiveInfinity;
            for (int segment = 0; segment < LunarTailArc.Length - 1; segment++)
            {
                // Project through the feather thickness onto each branch's drawn centerline.
                Vector3 delta = LunarTailArc[segment + 1] - LunarTailArc[segment];
                Vector3 sample = p - LunarTailArc[segment];
                delta.z *= .48f;
                sample.z *= .48f;
                float fraction = Mathf.Clamp01(Vector3.Dot(sample, delta) / delta.sqrMagnitude);
                float distance = (sample - delta * fraction).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                progress = segment + fraction;
            }
            int first = Mathf.Min(LunarTailArc.Length - 2, Mathf.FloorToInt(progress));
            float fractionToNext = Mathf.SmoothStep(0, 1, progress - first);
            put(LunarTailName(first, side), mass * split * (1 - fractionToNext));
            put(LunarTailName(first + 1, side), mass * split * fractionToNext);
        }

        private static Vector3 LunarTailRotation(string joint, string action, float phase)
        {
            bool locomotion = action == "Walk" || action == "Run";
            float angle = phase * Mathf.PI * 2;
            float amplitude = action switch
            {
                "Idle" => .78f, "Walk" => 1.0f, "Run" => 1.22f, "Attack" => .96f,
                "Cast" => 1.26f, "Hit" => .85f, "Faint" => .42f, "Celebrate" => .86f,
                _ => .38f,
            };
            float envelope = locomotion || action == "Idle" ? 1 : Mathf.Sin(phase * Mathf.PI);
            if (joint == "Tail")
                return new Vector3(2.8f * Mathf.Sin(angle-.34f), 5.8f * Mathf.Sin(angle), 1.5f * Mathf.Cos(angle)) * amplitude * envelope;
            int segment = joint[5] - '1';
            float side = joint.EndsWith("_L", StringComparison.Ordinal) ? -1 : 1;
            float lag = segment * .47f + side * .24f;
            float bend = Mathf.Sin(angle - lag);
            float curl = Mathf.Cos(angle - lag * .73f + .61f);
            float reach = segment / (LunarTailArc.Length - 1f);
            return new Vector3((1.7f + 3.35f * reach) * bend, (1.45f + 2.1f * reach) * curl,
                side * (2.2f + 3.9f * reach) * bend) * amplitude * envelope;
        }

        private static void BakeQuadrupedFootfalls(AnimationClip clip, Transform root, List<Joint> joints, float height,
            bool run, float duration, string id)
        {
            const int samples = 37;
            var byName = joints.ToDictionary(joint => joint.name, joint => joint.transform);
            var limbs = new[]
            {
                new[] { byName["Leg_L"], byName["Shin_L"], byName["Foot_L"] },
                new[] { byName["Arm_L"], byName["Forearm_L"], byName["Hand_L"] },
                new[] { byName["Leg_R"], byName["Shin_R"], byName["Foot_R"] },
                new[] { byName["Arm_R"], byName["Forearm_R"], byName["Hand_R"] },
            };
            var feet = limbs.Select(limb => root.InverseTransformPoint(limb[2].position)).ToArray();
            var animated = limbs.SelectMany(limb => limb).ToArray();
            var rotation = new Quaternion[animated.Length, samples];
            var floor = new Keyframe[samples];
            var skeleton = byName["Skeleton"];
            var restPosition = joints.Select(joint => joint.transform.localPosition).ToArray();
            var restRotation = joints.Select(joint => joint.transform.localRotation).ToArray();
            float[] phases = run ? new[] { .50f, 0, 0, .50f } : new[] { 0, .25f, .50f, .75f };
            float duty = run ? .51f : .62f;
            bool shortPaws = id == "mon_dewfin_baby";
            float stride = height * (shortPaws ? (run ? .154f : .131f) :
                (run ? .229f : .184f) * (id == "mon_emberkit_ult" ? 1 : 1.10f));
            float lift = height * (shortPaws ? (run ? .070f : .052f) : (run ? .085f : .069f));
            try
            {
                for (int sample = 0; sample < samples; sample++)
                {
                    float cycle = sample / (samples - 1f);
                    float time = cycle * duration;
                    clip.SampleAnimation(root.gameObject, time);
                    Vector3 torso = skeleton.localPosition;
                    torso.y = height * ((shortPaws ? -.022f : run ? -.040f : -.033f) + .006f * Mathf.Cos(cycle * Mathf.PI * 4));
                    skeleton.localPosition = torso;
                    floor[sample] = new Keyframe(time, torso.y);
                    for (int index = 0; index < limbs.Length; index++)
                    {
                        float phase = Mathf.Repeat(cycle - phases[index] + 1, 1);
                        float swing = Mathf.InverseLerp(duty, 1, phase);
                        float forward = phase < duty ? Mathf.Lerp(.5f, -.5f, phase / duty) : Mathf.SmoothStep(-.5f, .5f, swing);
                        float raised = Mathf.Sin(swing * Mathf.PI);
                        Vector3 target = feet[index] + new Vector3(0, lift * raised * raised, stride * forward);
                        FitPaw(limbs[index], root.TransformPoint(target), root.rotation, -10 * Mathf.Sin(swing * Mathf.PI * 2) * raised);
                        for (int segment = 0; segment < 3; segment++)
                            rotation[index * 3 + segment, sample] = limbs[index][segment].localRotation;
                    }
                }
                for (int bone = 0; bone < animated.Length; bone++)
                {
                    string path = AnimationUtility.CalculateTransformPath(animated[bone], root);
                    for (int axis = 0; axis < 4; axis++)
                    {
                        int component = axis;
                        clip.SetCurve(path, typeof(Transform), "localRotation." + "xyzw"[axis],
                            new AnimationCurve(Enumerable.Range(0, samples).Select(i =>
                                new Keyframe(i * duration / (samples - 1f), rotation[bone, i == samples - 1 ? 0 : i][component])).ToArray()));
                    }
                }
                clip.SetCurve(AnimationUtility.CalculateTransformPath(skeleton, root), typeof(Transform), "localPosition.y", new AnimationCurve(floor));
                clip.EnsureQuaternionContinuity();
            }
            finally
            {
                for (int i = 0; i < joints.Count; i++)
                    joints[i].transform.SetLocalPositionAndRotation(restPosition[i], restRotation[i]);
            }
        }

        private static void FitPaw(Transform[] limb, Vector3 target, Quaternion bodyFrame, float footPitch)
        {
            Transform hip = limb[0], hinge = limb[1], paw = limb[2];
            hip.localRotation = hinge.localRotation = paw.localRotation = Quaternion.identity;
            Vector3 toward = target - hip.position;
            Vector3 axis = toward.normalized;
            float upper = hinge.localPosition.magnitude, lower = paw.localPosition.magnitude;
            float reach = Mathf.Clamp(toward.magnitude, Mathf.Abs(upper - lower) + .001f, (upper + lower) * .993f);
            float lean = (reach * reach + upper * upper - lower * lower) / (2 * reach);
            Vector3 pole = Vector3.ProjectOnPlane(bodyFrame * Vector3.back, axis).normalized;
            Vector3 bend = hip.position + axis * lean + pole * Mathf.Sqrt(Mathf.Max(0, upper * upper - lean * lean));
            Vector3 touch = hip.position + axis * reach;
            hip.rotation = Quaternion.FromToRotation(hinge.position - hip.position, bend - hip.position) * hip.rotation;
            hinge.rotation = Quaternion.FromToRotation(paw.position - hinge.position, touch - hinge.position) * hinge.rotation;
            paw.rotation = bodyFrame * Quaternion.Euler(footPitch, 0, 0);
        }
    }
}
