using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    internal static partial class CreatureRigAuthor
    {
        private static void FitMonsterJoints(List<Joint> joints, BodyPlan plan, string id)
        {
            Vector3 anatomy = id switch
            {
                // Central torso and neck positions in the imported shape, independent of its tail or wings.
                "mon_lumina_baby" => new Vector3(.05f, .12f, .55f),
                "mon_lumina" => new Vector3(0, .51f, .54f),
                "mon_lumina_ult" => new Vector3(0, .45f, .65f),
                "mon_emberkit_baby" => new Vector3(.07f, .18f, .52f),
                "mon_emberkit" => new Vector3(0, .23f, .57f),
                "mon_emberkit_ult" => new Vector3(0, .45f, .60f),
                "mon_dewfin_baby" => new Vector3(0, .10f, .51f),
                "mon_dewfin" => new Vector3(0, .56f, .56f),
                "mon_dewfin_ult" => new Vector3(0, .19f, .66f),
                "mon_mossling_baby" => new Vector3(0, .09f, .51f),
                "mon_mossling" => new Vector3(.07f, .13f, .51f),
                "mon_mossling_ult" => new Vector3(0, .10f, .66f),
                "mon_vespera_baby" => new Vector3(0, .13f, .51f),
                "mon_vespera" => new Vector3(0, .14f, .50f),
                _ => new Vector3(0, .12f, .57f),
            };
            bool winged = id == "mon_vespera_ult";
            bool tall = id == "mon_mossling_ult";
            bool fanTail = id == "mon_lumina_ult" || id == "mon_emberkit_ult";
            bool elongatedTail = id == "mon_lumina" || id == "mon_dewfin";
            bool runner = plan == BodyPlan.Fox;
            bool fourPaws = HasFourPaws(plan, id);
            foreach (Joint joint in joints)
            {
                string name = joint.name;
                float side = name.EndsWith("_L", StringComparison.Ordinal) ? -1 : 1;
                Vector3 p = joint.point;
                if (name == "Skeleton")
                    continue;
                if (name == "Body")
                    p = new Vector3(0, runner ? .37f : tall ? .39f : .30f, -.035f);
                else if (name == "Chest")
                    p = new Vector3(0, anatomy.z - .115f, runner ? .10f : .005f);
                else if (name == "Head")
                    p = new Vector3(0, anatomy.z, runner ? .26f : .092f);
                else if (name.StartsWith("Crest", StringComparison.Ordinal))
                    p = new Vector3(side * (fanTail || winged ? .233f : plan == BodyPlan.Serpent ? .365f : .41f),
                        plan == BodyPlan.Serpent ? .74f : anatomy.z + .166f, plan == BodyPlan.Serpent ? -.14f : .015f);
                else if (name.StartsWith("Leg", StringComparison.Ordinal) || name.StartsWith("Shin", StringComparison.Ordinal) ||
                    name.StartsWith("Foot", StringComparison.Ordinal))
                {
                    if (fourPaws)
                    {
                        int part = name.StartsWith("Leg", StringComparison.Ordinal) ? 0 : name.StartsWith("Shin", StringComparison.Ordinal) ? 1 : 2;
                        joint.point = QuadrupedJoint(id, false, part, side);
                        continue;
                    }
                    float knee = tall ? .174f : .087f;
                    float ankle = tall ? .067f : .028f;
                    float hip = tall ? .33f : .205f;
                    p.x = side * (fanTail ? .133f : winged ? .157f : .34f);
                    p.y = name.StartsWith("Leg", StringComparison.Ordinal) ? hip :
                        name.StartsWith("Shin", StringComparison.Ordinal) ? knee : ankle;
                    p.z = (ankle - p.y) * .20f + .025f;
                }
                else if (name.StartsWith("Arm", StringComparison.Ordinal) || name.StartsWith("Forearm", StringComparison.Ordinal) ||
                    name.StartsWith("Hand", StringComparison.Ordinal))
                {
                    int segment = name.StartsWith("Arm", StringComparison.Ordinal) ? 0 :
                        name.StartsWith("Forearm", StringComparison.Ordinal) ? 1 : 2;
                    if (winged)
                        p = new Vector3(side * (.24f + segment * .29f), .52f + segment * .12f, -.14f);
                    else if (fourPaws)
                    {
                        joint.point = QuadrupedJoint(id, true, segment, side);
                        continue;
                    }
                    else
                        p = new Vector3(side * ((fanTail ? .205f : .50f) + segment * (fanTail ? .072f : .13f)),
                            (tall ? .54f : fanTail ? .48f : .414f) - segment * .066f, .062f);
                }
                else if (name.StartsWith("Tail", StringComparison.Ordinal))
                {
                    if (id == "mon_lumina_ult") continue;
                    bool tip = name == "TailTip";
                    if (plan == BodyPlan.Serpent)
                        p = new Vector3(tip ? -.47f : -.08f, tip ? .14f : .19f, -.16f);
                    else if (elongatedTail || fanTail || runner)
                        p = new Vector3(0, tip ? .37f : .245f, tip ? -.54f : -.23f);
                    else
                        p = new Vector3(tip ? -.66f : -.21f, tip ? .346f : .217f, tip ? -.53f : -.35f);
                    joint.point = p;
                    continue;
                }
                joint.point = p + new Vector3(anatomy.x, 0, anatomy.y);
            }
        }

        private static BoneWeight[] BindMonster(Vector3[] vertices, int[] triangles, Vector3 extent,
            List<Joint> joints, BodyPlan plan, string id)
        {
            var indices = joints.Select((j, i) => (j.name, i)).ToDictionary(item => item.name, item => item.i);
            var positions = new List<Vector3>();
            var weld = new Dictionary<Vector3Int, int>();
            var vertexGroup = new int[vertices.Length];
            float spacing = Mathf.Max(extent.y * .00010f, .00001f);
            for (int vertex = 0; vertex < vertices.Length; vertex++)
            {
                Vector3 p = vertices[vertex];
                var key = Vector3Int.RoundToInt(p / spacing);
                if (!weld.TryGetValue(key, out int group))
                {
                    group = positions.Count;
                    weld.Add(key, group);
                    positions.Add(p);
                }
                vertexGroup[vertex] = group;
            }
            var neighbors = new HashSet<int>[positions.Count];
            for (int i = 0; i < neighbors.Length; i++)
                neighbors[i] = new HashSet<int>();
            for (int triangle = 0; triangle < triangles.Length; triangle += 3)
            for (int edge = 0; edge < 3; edge++)
            {
                int a = vertexGroup[triangles[triangle + edge]];
                int b = vertexGroup[triangles[triangle + (edge + 1) % 3]];
                if (a == b) continue;
                neighbors[a].Add(b);
                neighbors[b].Add(a);
            }

            var skin = new float[positions.Count, joints.Count];
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 p = positions[i];
                PaintMonsterWeights(skin, i, new Vector3(p.x / extent.x, p.y / extent.y, p.z / extent.z),
                    joints, indices, plan, id);
            }
            // Blend only along connected surface edges. Duplicate positions keep the same weight
            // across material and texture seams, including the paws and the edges of feather fans.
            var next = new float[positions.Count, joints.Count];
            int smoothPasses = HasFourPaws(plan, id) ? 4 : 3;
            for (int step = 0; step < smoothPasses; step++)
            {
                for (int vertex = 0; vertex < positions.Count; vertex++)
                {
                    float total = 0;
                    foreach (int neighbor in neighbors[vertex])
                        total += 1 / Mathf.Max((positions[vertex] - positions[neighbor]).magnitude, spacing * 4);
                    for (int bone = 1; bone < joints.Count; bone++)
                    {
                        float blended = 0;
                        foreach (int neighbor in neighbors[vertex])
                            blended += skin[neighbor, bone] / Mathf.Max((positions[vertex] - positions[neighbor]).magnitude, spacing * 4);
                        float authored = skin[vertex, bone];
                        next[vertex, bone] = total > 0 ? Mathf.Lerp(authored, blended / total, .37f) : authored;
                    }
                }
                (skin, next) = (next, skin);
            }
            var weights = new BoneWeight[positions.Count];
            var order = new int[4];
            for (int vertex = 0; vertex < weights.Length; vertex++)
            {
                Array.Clear(order, 0, order.Length);
                for (int bone = 1; bone < joints.Count; bone++)
                for (int slot = 0; slot < order.Length; slot++)
                {
                    if (skin[vertex, bone] <= skin[vertex, order[slot]]) continue;
                    for (int copy = order.Length - 1; copy > slot; copy--)
                        order[copy] = order[copy - 1];
                    order[slot] = bone;
                    break;
                }
                float total = order.Sum(bone => skin[vertex, bone]);
                weights[vertex] = new BoneWeight
                {
                    boneIndex0 = order[0], weight0 = skin[vertex, order[0]] / total,
                    boneIndex1 = order[1], weight1 = skin[vertex, order[1]] / total,
                    boneIndex2 = order[2], weight2 = skin[vertex, order[2]] / total,
                    boneIndex3 = order[3], weight3 = skin[vertex, order[3]] / total,
                };
            }
            return vertexGroup.Select(group => weights[group]).ToArray();
        }

        private static float BlendRegion(float lower, float upper, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lower, upper, value));

        private static void PaintMonsterWeights(float[,] skin, int vertex, Vector3 p, List<Joint> joints,
            Dictionary<string, int> indices, BodyPlan plan, string id)
        {
            Vector3 body = joints[indices["Body"]].point;
            Vector3 head = joints[indices["Head"]].point;
            float width = Mathf.Abs(p.x - body.x);
            float right = BlendRegion(-.095f, .095f, p.x - body.x);
            bool winged = id == "mon_vespera_ult";
            bool fanTail = id == "mon_lumina_ult" || id == "mon_emberkit_ult";
            bool tall = id == "mon_mossling_ult";
            bool runner = plan == BodyPlan.Fox;
            bool shortPaws = id == "mon_dewfin_baby";
            bool serpent = plan == BodyPlan.Serpent;
            void Put(string label, float weight)
            {
                if (weight > 0 && indices.TryGetValue(label, out int bone))
                    skin[vertex, bone] += weight;
            }
            void Pair(string name, float mass)
            {
                Put(name + "_L", mass * (1 - right));
                Put(name + "_R", mass * right);
            }
            float tail = 0;
            if (indices.ContainsKey("Tail"))
            {
                if (serpent)
                    tail = Mathf.Max(1 - BlendRegion(.13f, .28f, p.y),
                        BlendRegion(.48f, .86f, -p.x) * (1 - BlendRegion(.44f, .57f, p.y)));
                else if (fanTail)
                {
                    tail = Mathf.Max(1 - BlendRegion(-.12f, .20f, p.z),
                        BlendRegion(.40f, .78f, width) * (1 - BlendRegion(.25f, .52f, p.z))) *
                        BlendRegion(.13f, .28f, p.y);
                    // The lowest outer feathers hang at paw height, well behind the hips.
                    float lowerFeathers = (1 - BlendRegion(-.82f, -.28f, p.z)) *
                        BlendRegion(.48f, .76f, width) * BlendRegion(.040f, .14f, p.y);
                    tail = Mathf.Max(tail, lowerFeathers);
                }
                else if (id == "mon_lumina" || id == "mon_dewfin")
                    tail = (1 - BlendRegion(-.025f, .31f, p.z)) * (1 - BlendRegion(.79f, .88f, p.y));
                else if (runner)
                    tail = (1 - BlendRegion(-.35f, -.12f, p.z)) * BlendRegion(.22f, .41f, p.y);
                else if (!shortPaws)
                    tail = BlendRegion(.33f, .75f, -p.x) * (1 - BlendRegion(-.33f, .11f, p.z)) *
                        (1 - BlendRegion(.51f, .65f, p.y)) * BlendRegion(.08f, .22f, p.y);
                if (id == "mon_lumina_ult") PaintLunarTail(p, tail, Put);
                else
                {
                    float tip = serpent ? BlendRegion(.18f, .64f, -p.x) : 1 - BlendRegion(-.69f, -.24f, p.z);
                    Put("Tail", tail * (1 - tip));
                    Put("TailTip", tail * tip);
                }
            }
            float residual = 1 - tail;
            float leg = serpent ? 0 : (1 - BlendRegion(tall ? .15f : runner ? .158f : .075f,
                tall ? .31f : runner ? .36f : .186f, p.y)) * residual;
            if (plan == BodyPlan.Owl)
                leg *= BlendRegion(body.z - .50f, body.z - .22f, p.z);
            if (id == "mon_emberkit_ult")
            {
                // The loose belly fur between the hind legs follows the torso as the paws alternate.
                leg *= BlendRegion(.049f, .148f, width);
            }
            if (shortPaws)
            {
                float frontPad = BlendRegion(.095f, .31f, p.z);
                float rearPad = (1 - BlendRegion(-.267f, -.043f, p.z)) * BlendRegion(-.76f, -.55f, p.z);
                // The short paws are separated by a soft belly that should follow the torso.
                leg = (1 - BlendRegion(.052f, .176f, p.y)) * BlendRegion(.12f, .31f, width) *
                    Mathf.Max(frontPad, rearPad) * residual;
            }
            residual -= leg;
            float fore = shortPaws ? BlendRegion(-.085f,.21f,p.z) : runner ? BlendRegion(.14f,.32f,p.z) : 0;
            float foot = 1 - BlendRegion(tall ? .049f : .026f, tall ? .112f : runner ? .106f : .065f, p.y);
            float shin = (1 - foot) * (1 - BlendRegion(tall ? .12f : runner ? .060f : .072f,
                tall ? .235f : runner ? .245f : .134f, p.y));
            if (shortPaws)
            {
                foot = 1 - BlendRegion(.021f,.057f,p.y);
                shin = (1 - foot) * (1 - BlendRegion(.055f,.105f,p.y));
            }
            Pair("Leg", leg * (1 - fore) * (1 - foot - shin));
            Pair("Shin", leg * (1 - fore) * shin);
            Pair("Foot", leg * (1 - fore) * foot);
            Pair("Arm", leg * fore * (1 - foot - shin));
            Pair("Forearm", leg * fore * shin);
            Pair("Hand", leg * fore * foot);

            float arm = 0;
            if (!runner && !shortPaws)
            {
                if (winged)
                {
                    // Each wing extends below the shoulder. Only the feathers near the
                    // breast need the vertical mask that separates the wing from the torso.
                    float outerWing = BlendRegion(.53f, .85f, width);
                    float wingHeight = BlendRegion(.26f, .54f, p.y);
                    arm = BlendRegion(.22f, .59f, width) * Mathf.Lerp(wingHeight, 1, outerWing * .4f);
                }
                else if (plan == BodyPlan.Owl)
                    arm = BlendRegion(.45f, .87f, width) * BlendRegion(.13f, .25f, p.y) *
                        (1 - BlendRegion(.42f, .62f, p.y));
                else if (fanTail)
                    arm = BlendRegion(.21f, .47f, width) * BlendRegion(.19f, .29f, p.y) *
                        (1 - BlendRegion(.49f, .59f, p.y));
                else
                    arm = BlendRegion(tall ? .37f : .46f, tall ? .72f : .81f, width) *
                        BlendRegion(.165f, .289f, p.y) * (1 - BlendRegion(tall ? .59f : .435f, tall ? .71f : .553f, p.y));
                arm *= residual * (winged ? 1 : .84f);
                float reach = width * (winged ? 1.06f : 1);
                float hand = BlendRegion(winged ? .70f : .74f, winged ? .98f : 1.03f, reach);
                float forearm = (1 - hand) * BlendRegion(winged ? .40f : .54f, .87f, reach);
                Pair("Arm", arm * (1 - hand - forearm));
                Pair("Forearm", arm * forearm);
                Pair("Hand", arm * hand);
            }
            residual -= arm;
            float headMass = BlendRegion(head.y - .115f, head.y + .025f, p.y) * residual;
            float crest = 0;
            if (indices.ContainsKey("Crest_L"))
            {
                if (serpent)
                    crest = BlendRegion(.29f, .75f, width) * BlendRegion(.48f, .69f, p.y) * .92f;
                else
                    crest = BlendRegion(fanTail || winged ? .17f : .36f, fanTail || winged ? .46f : .75f, width) *
                        BlendRegion(head.y + .13f, head.y + .255f, p.y) * (winged ? .46f : .79f);
            }
            Pair("Crest", headMass * crest);
            Put("Head", headMass * (1 - crest));
            float torso = residual - headMass;
            float chest = BlendRegion(body.y - .02f, head.y - .06f, p.y);
            if (runner)
                chest = Mathf.Lerp(chest, BlendRegion(body.z - .13f, body.z + .21f, p.z), .45f);
            Put("Chest", torso * chest);
            Put("Body", torso * (1 - chest));
        }

        private static void GroundMonsterClip(AnimationClip clip, Transform root, SkinnedMeshRenderer renderer,
            List<Joint> joints, BodyPlan plan, float height, string action, float duration)
        {
            const int samples = 25;
            Transform skeleton = joints[0].transform;
            var positions = joints.Select(joint => joint.transform.localPosition).ToArray();
            var rotations = joints.Select(joint => joint.transform.localRotation).ToArray();
            var pose = new Mesh();
            var vertices = new List<Vector3>(renderer.sharedMesh.vertexCount);
            var keys = new Keyframe[samples];
            bool gait = action == "Walk" || action == "Run";
            bool supportsWeight = action == "Faint" || gait && plan != BodyPlan.Owl && plan != BodyPlan.Serpent;
            try
            {
                for (int i = 0; i < samples; i++)
                {
                    float phase = i / (samples - 1f);
                    float time = duration * phase;
                    clip.SampleAnimation(root.gameObject, time);
                    renderer.BakeMesh(pose);
                    pose.GetVertices(vertices);
                    float floor = float.PositiveInfinity;
                    foreach (Vector3 point in vertices)
                        floor = Mathf.Min(floor, point.y);
                    float lift = .0015f * height;
                    if (action == "Run")
                    {
                        float stride = Mathf.Sin(phase * Mathf.PI * 2);
                        lift += stride * stride * .008f * height;
                    }
                    float offset = lift - floor;
                    float grounded = skeleton.localPosition.y + (supportsWeight ? offset : Mathf.Max(0, offset));
                    keys[i] = new Keyframe(time, grounded);
                }
                if (gait)
                    keys[samples - 1] = new Keyframe(duration, keys[0].value);
                string path = UnityEditor.AnimationUtility.CalculateTransformPath(skeleton, root);
                clip.SetCurve(path, typeof(Transform), "localPosition.y", new AnimationCurve(keys));
            }
            finally
            {
                for (int i = 0; i < joints.Count; i++)
                    joints[i].transform.SetLocalPositionAndRotation(positions[i], rotations[i]);
                UnityEngine.Object.DestroyImmediate(pose);
            }
        }

        private static Vector3 ShapeMonsterMotion(string joint, BodyPlan plan, string id, string action,
            float phase, Vector3 degrees, ref Vector3 shift)
        {
            bool gait = action == "Walk" || action == "Run";
            bool front = joint.StartsWith("Arm", StringComparison.Ordinal) ||
                joint.StartsWith("Forearm", StringComparison.Ordinal) || joint.StartsWith("Hand", StringComparison.Ordinal);
            bool foot = joint.StartsWith("Leg", StringComparison.Ordinal) ||
                joint.StartsWith("Shin", StringComparison.Ordinal) || joint.StartsWith("Foot", StringComparison.Ordinal);
            if (joint == "Skeleton")
            {
                if (gait) shift.y *= plan == BodyPlan.Owl ? .51f : .39f;
                if (action == "Attack")
                {
                    shift.z *= .24f;
                    shift.y *= .63f;
                }
                if (action == "Cast") shift.y *= .64f;
                if (action == "Celebrate") shift.y *= .74f;
                if (action == "Hit") shift *= .65f;
                return degrees;
            }
            if (joint == "Head")
                return degrees * (action == "Idle" ? .88f : .57f);
            if (joint.StartsWith("Crest", StringComparison.Ordinal))
                return degrees * .34f;
            if (joint.StartsWith("Tail", StringComparison.Ordinal))
            {
                if (id == "mon_lumina_ult") return LunarTailRotation(joint, action, phase);
                bool tip = joint == "TailTip";
                return degrees * (tip ? .43f : .61f);
            }
            if (joint == "Body")
                return degrees * (id == "mon_dewfin_baby" && gait ? .28f : action == "Attack" ? .51f : .78f);
            if (id == "mon_vespera_ult" && front && gait)
            {
                float side = joint.EndsWith("_L", StringComparison.Ordinal) ? -1 : 1;
                float angle = phase * Mathf.PI * 2;
                if (joint.StartsWith("Arm", StringComparison.Ordinal))
                {
                    float beat = side * Mathf.Sin(angle);
                    float stroke = action == "Run" ? 16 : 14;
                    return new Vector3(0, 2 * beat, stroke * beat);
                }
                float follow = joint.StartsWith("Forearm", StringComparison.Ordinal) ? 3 : 1.5f;
                return new Vector3(0, 0, side * follow * Mathf.Sin(angle - .36f));
            }
            if (plan == BodyPlan.Owl && front && (action == "Attack" || action == "Cast"))
            {
                float side = joint.EndsWith("_L", StringComparison.Ordinal) ? -1 : 1;
                float opening = Mathf.Sin(phase * Mathf.PI);
                float span = id == "mon_vespera_ult" ? 19 : 15;
                return joint.StartsWith("Arm", StringComparison.Ordinal)
                    ? new Vector3(degrees.x * .30f, side * 4 * opening, side * -span * opening)
                    : new Vector3(degrees.x * .24f, 0, side * 5 * opening);
            }
            if (front || foot)
            {
                if (action == "Faint") return degrees * .40f;
                if (plan == BodyPlan.Owl && foot) return degrees * .23f;
                if (plan == BodyPlan.Fox && gait) return degrees * .61f;
                return degrees * (id == "mon_vespera_ult" ? .60f : .48f);
            }
            return degrees;
        }
    }
}
