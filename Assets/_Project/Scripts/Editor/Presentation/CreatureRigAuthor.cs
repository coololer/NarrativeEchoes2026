using System;
using System.Collections.Generic;
using System.Linq;
using NarrativeEchoes.Character;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarrativeEchoes.Editor.Presentation
{
    internal static partial class CreatureRigAuthor
    {
        private enum BodyPlan { Human, Cat, Fox, Fin, Grove, Owl, Serpent }

        private sealed class Joint
        {
            public string name;
            public int parent;
            public Vector3 point;
            public Transform transform;
        }

        public static GameObject Bake(GameObject imported, string id, string directory, string prefabPath, float idlePhase)
        {
            var source = imported.GetComponentInChildren<MeshFilter>();
            if (!source)
                throw new InvalidOperationException("Missing model mesh for " + id);
            var original = source.GetComponent<MeshRenderer>();
            if (!original)
                throw new InvalidOperationException("Missing model renderer for " + id);
            var mesh = UnityEngine.Object.Instantiate(source.sharedMesh);
            mesh.name = id + "-Skin";
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            Quaternion forward = Quaternion.Euler(0, 180, 0);
            Matrix4x4 matrix = imported.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = forward * matrix.MultiplyPoint3x4(vertices[i]);
                normals[i] = forward * matrix.MultiplyVector(normals[i]).normalized;
                Vector3 direction = forward * matrix.MultiplyVector(tangents[i]).normalized;
                tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangents[i].w);
            }
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 vertex in vertices)
                bounds.Encapsulate(vertex);
            Vector3 offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] -= offset;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            float inverseHeight = 1 / Mathf.Max(bounds.size.y, .01f);
            mesh.SetUVs(2, vertices.Select(vertex => vertex * inverseHeight).ToList());
            mesh.RecalculateBounds();

            BodyPlan plan = PlanFor(id);
            var actor = new GameObject(id);
            try
            {
                Vector3 extent = new Vector3(bounds.extents.x, bounds.size.y, bounds.extents.z);
                List<Joint> joints = CreateJoints(plan, id);
                if (plan != BodyPlan.Human)
                    FitMonsterJoints(joints, plan, id);
                for (int i = 0; i < joints.Count; i++)
                {
                    Joint joint = joints[i];
                    joint.transform = new GameObject(joint.name).transform;
                    Transform parent = joint.parent < 0 ? actor.transform : joints[joint.parent].transform;
                    joint.transform.SetParent(parent, false);
                    Vector3 parentPoint = joint.parent < 0 ? Vector3.zero : joints[joint.parent].point;
                    joint.transform.localPosition = Vector3.Scale(joint.point - parentPoint, extent);
                }

                var weights = plan == BodyPlan.Human
                    ? vertices.Select(v => Weight(new Vector3(v.x / extent.x, v.y / extent.y, v.z / extent.z), plan, joints)).ToArray()
                    : BindMonster(vertices, mesh.triangles, extent, joints, plan, id);
                mesh.boneWeights = weights;
                mesh.bindposes = joints.Select(j => j.transform.worldToLocalMatrix * actor.transform.localToWorldMatrix).ToArray();
                string meshPath = directory + "/" + id + "-Skin.asset";
                var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existingMesh)
                {
                    EditorUtility.CopySerialized(mesh, existingMesh);
                    existingMesh.boneWeights = weights;
                    existingMesh.bindposes = mesh.bindposes;
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = existingMesh;
                }
                else
                    AssetDatabase.CreateAsset(mesh, meshPath);

                var renderer = actor.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.sharedMaterials = original.sharedMaterials;
                renderer.bones = joints.Select(j => j.transform).ToArray();
                renderer.rootBone = joints[0].transform;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
                var skinBounds = mesh.bounds;
                skinBounds.Expand(bounds.size.y * 1.35f);
                renderer.localBounds = skinBounds;
                var animator = actor.AddComponent<Animator>();
                animator.applyRootMotion = false;
                bool fullMotion = HasFourPaws(plan, id) || id == "mon_lumina_ult";
                animator.cullingMode = fullMotion ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
                animator.runtimeAnimatorController = BakeController(actor.transform, renderer, joints, plan, bounds.size.y, id, directory);
                var visual = actor.AddComponent<CreatureRigVisual>();
                var visualData = new SerializedObject(visual);
                visualData.FindProperty("_idlePhase").floatValue = idlePhase;
                visualData.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(actor, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        private static BodyPlan PlanFor(string id)
        {
            if (id == "player_liyin") return BodyPlan.Human;
            if (id == "mon_emberkit" || id == "mon_emberkit_ult") return BodyPlan.Fox;
            if (id == "mon_dewfin_ult") return BodyPlan.Serpent;
            if (id.StartsWith("mon_dewfin", StringComparison.Ordinal)) return BodyPlan.Fin;
            if (id.StartsWith("mon_mossling", StringComparison.Ordinal)) return BodyPlan.Grove;
            if (id.StartsWith("mon_vespera", StringComparison.Ordinal)) return BodyPlan.Owl;
            return BodyPlan.Cat;
        }

        private static bool HasFourPaws(BodyPlan plan, string id) => plan == BodyPlan.Fox || id == "mon_dewfin_baby";

        private static List<Joint> CreateJoints(BodyPlan plan, string id)
        {
            var joints = new List<Joint>();
            int Add(string name, int parent, float x, float y, float z)
            {
                joints.Add(new Joint { name = name, parent = parent, point = new Vector3(x, y, z) });
                return joints.Count - 1;
            }
            bool human = plan == BodyPlan.Human;
            bool fox = plan == BodyPlan.Fox;
            bool owl = plan == BodyPlan.Owl;
            bool fin = plan == BodyPlan.Fin || plan == BodyPlan.Serpent;
            bool tallGrove = id == "mon_mossling_ult";
            int root = Add("Skeleton", -1, 0, 0, 0);
            int body = Add("Body", root, 0, human ? .42f : .34f, fox ? -.22f : 0);
            int chest = Add("Chest", body, 0, human ? .59f : .49f, fox ? .33f : .04f);
            int head = Add("Head", chest, 0, human ? .71f : .59f, fox ? .48f : .12f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                string side = sign == -1 ? "_L" : "_R";
                if (plan != BodyPlan.Serpent)
                {
                    float legX = sign * (human ? .28f : fox ? .36f : .37f);
                    float legZ = fox ? -.42f : .02f;
                    int leg = Add("Leg" + side, body, legX, human ? .37f : tallGrove ? .32f : .22f, legZ);
                    int shin = Add("Shin" + side, leg, legX, human ? .20f : .11f, legZ + .06f);
                    Add("Foot" + side, shin, legX, .045f, legZ + .18f);
                }

                if (fox)
                {
                    int fore = Add("Arm" + side, chest, sign * .35f, .35f, .44f);
                    int elbow = Add("Forearm" + side, fore, sign * .35f, .16f, .50f);
                    Add("Hand" + side, elbow, sign * .35f, .045f, .57f);
                }
                else
                {
                    float shoulder = human ? .52f : owl ? .48f : .52f;
                    float armTop = human ? .62f : tallGrove ? .54f : owl ? .47f : .43f;
                    int arm = Add("Arm" + side, chest, sign * shoulder, armTop, .03f);
                    int elbow = Add("Forearm" + side, arm, sign * .73f, armTop - .08f, .04f);
                    Add("Hand" + side, elbow, sign * .85f, armTop - .15f, .08f);
                }

                if (fin || fox || plan == BodyPlan.Cat || owl)
                    Add("Crest" + side, head, sign * .44f, fin ? .66f : .79f, fox ? .40f : .09f);
            }

            if (id == "mon_lumina_ult")
            {
                int tail = Add("Tail", body, 0, .235f, -.344f);
                int inertia = Add("TailInertia", tail, 0, .235f, -.344f);
                for (int side = -1; side <= 1; side += 2)
                {
                    int parent = inertia;
                    for (int segment = 0; segment < LunarTailArc.Length; segment++)
                    {
                        Vector3 point = LunarTailArc[segment];
                        parent = Add(LunarTailName(segment, side), parent, point.x * side, point.y, point.z);
                    }
                }
            }
            else if (fox || fin || plan == BodyPlan.Cat)
            {
                int tail = Add("Tail", body, 0, .29f, -.40f);
                Add("TailTip", tail, 0, fox ? .55f : .43f, -.79f);
            }
            return joints;
        }

        private static BoneWeight Weight(Vector3 v, BodyPlan plan, List<Joint> joints)
        {
            bool human = plan == BodyPlan.Human;
            bool fox = plan == BodyPlan.Fox;
            float side = Mathf.Abs(v.x);
            float head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(human ? .64f : .49f, human ? .73f : .67f, v.y));
            float upper = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .55f, v.y));
            float leg = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(human ? .16f : .10f, human ? .37f : .30f, v.y));
            float arm = fox
                ? leg * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, .27f, v.z))
                : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(human ? .49f : .51f, human ? .77f : .84f, side))
                  * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.20f, .36f, v.y)) * (1 - head);
            float tail = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.43f, -.77f, v.z));
            if (plan == BodyPlan.Serpent)
                tail = Mathf.Max(tail, (1 - upper) * .85f);
            bool hasTail = joints.Any(j => j.name == "Tail");
            if (!hasTail) tail = 0;
            float crest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.43f, .79f, side))
                * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, .88f, v.y));

            string suffix = v.x < 0 ? "_L" : "_R";
            var scores = new float[joints.Count];
            for (int i = 1; i < joints.Count; i++)
            {
                Joint j = joints[i];
                string name = j.name;
                if ((name.EndsWith("_L", StringComparison.Ordinal) || name.EndsWith("_R", StringComparison.Ordinal)) &&
                    !name.EndsWith(suffix, StringComparison.Ordinal))
                    continue;
                float adjustedY = Mathf.Abs(v.y - j.point.y);
                float score;
                if (name.StartsWith("Leg") || name.StartsWith("Shin") || name.StartsWith("Foot"))
                    score = 2.3f * leg * (fox ? 1 - arm : 1) * (1 - tail) * Mathf.Exp(-17 * adjustedY);
                else if (name.StartsWith("Arm") || name.StartsWith("Forearm") || name.StartsWith("Hand"))
                    score = 2.5f * arm * (1 - tail) * Mathf.Exp(-10 * adjustedY - 3.2f * Mathf.Abs(side - Mathf.Abs(j.point.x)));
                else if (name.StartsWith("Tail"))
                    score = 2.4f * tail * Mathf.Exp(-3 * Mathf.Abs(v.z - j.point.z));
                else if (name.StartsWith("Crest"))
                    score = crest * (1 - tail);
                else if (name == "Head")
                    score = 1.5f * head * (1 - tail) * (1 - .55f * crest);
                else if (name == "Chest")
                    score = Mathf.Max(.02f, upper * (1 - head) * (1 - .88f * arm) * (1 - tail));
                else
                    score = Mathf.Max(.015f, (1 - upper) * (1 - .96f * leg) * (1 - .83f * arm) * (1 - tail));
                scores[i] = score;
            }
            var ordered = new int[4];
            for (int i = 1; i < scores.Length; i++)
            for (int slot = 0; slot < ordered.Length; slot++)
            {
                if (scores[i] <= scores[ordered[slot]])
                    continue;
                for (int k = ordered.Length - 1; k > slot; k--)
                    ordered[k] = ordered[k - 1];
                ordered[slot] = i;
                break;
            }
            float total = scores[ordered[0]] + scores[ordered[1]] + scores[ordered[2]] + scores[ordered[3]];
            return new BoneWeight
            {
                boneIndex0 = ordered[0], weight0 = scores[ordered[0]] / total,
                boneIndex1 = ordered[1], weight1 = scores[ordered[1]] / total,
                boneIndex2 = ordered[2], weight2 = scores[ordered[2]] / total,
                boneIndex3 = ordered[3], weight3 = scores[ordered[3]] / total
            };
        }

        private static AnimatorController BakeController(Transform root, SkinnedMeshRenderer renderer, List<Joint> joints,
            BodyPlan plan, float height, string id, string directory)
        {
            string controllerPath = directory + "/" + id + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states)
                machine.RemoveState(state.state);

            string[] names = { "Idle", "Walk", "Run", "Attack", "Cast", "Hit", "Faint", "Celebrate", "Throw" };
            float[] lengths = { 2.4f, .66f, .49f, .64f, .81f, .52f, .78f, 1.15f, .75f };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                bool loop = i <= 2;
                string clipPath = directory + "/" + id + "-" + name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (!clip)
                {
                    clip = new AnimationClip { name = name, frameRate = 30 };
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                clip.ClearCurves();
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                foreach (Joint joint in joints)
                    if (joint.name != "TailInertia") KeyJoint(clip, root, joint, plan, height, id, name, lengths[i]);
                clip.EnsureQuaternionContinuity();
                if (HasFourPaws(plan, id) && (name == "Walk" || name == "Run"))
                    BakeQuadrupedFootfalls(clip, root, joints, height, name == "Run", lengths[i], id);
                if (plan != BodyPlan.Human && name != "Idle" && name != "Throw")
                    GroundMonsterClip(clip, root, renderer, joints, plan, height, name, lengths[i]);
                var state = machine.AddState(name, new Vector3(240 + (i % 3) * 180, 30 + (i / 3) * 60, 0));
                state.motion = clip;
                if (i == 0)
                    machine.defaultState = state;
                EditorUtility.SetDirty(clip);
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void KeyJoint(AnimationClip clip, Transform root, Joint joint, BodyPlan plan, float height, string id, string action, float length)
        {
            const int samples = 17;
            var q = new Keyframe[4, samples];
            var p = new Keyframe[3, samples];
            bool moveRoot = joint.name == "Skeleton";
            for (int i = 0; i < samples; i++)
            {
                float phase = i / (samples - 1f);
                Vector3 shift;
                Vector3 degrees = Motion(joint.name, plan, action, phase, out shift);
                if (plan != BodyPlan.Human)
                    degrees = ShapeMonsterMotion(joint.name, plan, id, action, phase, degrees, ref shift);
                Quaternion rotation = Quaternion.Euler(degrees);
                Vector3 offset = joint.transform.localPosition + shift * height;
                for (int j = 0; j < 4; j++)
                    q[j, i] = new Keyframe(phase * length, rotation[j]);
                if (moveRoot)
                    for (int j = 0; j < 3; j++)
                        p[j, i] = new Keyframe(phase * length, offset[j]);
            }
            string path = AnimationUtility.CalculateTransformPath(joint.transform, root);
            for (int axis = 0; axis < 4; axis++)
            {
                int component = axis;
                clip.SetCurve(path, typeof(Transform), "localRotation." + "xyzw"[axis],
                    new AnimationCurve(Enumerable.Range(0, samples).Select(i => q[component, i]).ToArray()));
            }
            if (moveRoot)
                for (int axis = 0; axis < 3; axis++)
                {
                    int component = axis;
                    clip.SetCurve(path, typeof(Transform), "localPosition." + "xyz"[axis],
                        new AnimationCurve(Enumerable.Range(0, samples).Select(i => p[component, i]).ToArray()));
                }
        }

        private static Vector3 Motion(string joint, BodyPlan plan, string action, float phase, out Vector3 shift)
        {
            shift = Vector3.zero;
            float angle = phase * Mathf.PI * 2;
            float wave = Mathf.Sin(angle);
            float side = joint.EndsWith("_L", StringComparison.Ordinal) ? -1 : 1;
            bool arm = joint.StartsWith("Arm");
            bool forearm = joint.StartsWith("Forearm");
            bool leg = joint.StartsWith("Leg");
            bool shin = joint.StartsWith("Shin");
            bool tail = joint.StartsWith("Tail");
            bool crest = joint.StartsWith("Crest");
            bool owl = plan == BodyPlan.Owl;
            bool fox = plan == BodyPlan.Fox;
            if (action == "Idle")
            {
                if (joint == "Skeleton") shift.y = .01f * (1 - Mathf.Cos(angle));
                if (joint == "Head") return new Vector3(2 * wave, 5 * Mathf.Sin(angle + .4f), 3 * wave);
                if (tail) return new Vector3(6 * wave, 12 * Mathf.Sin(angle - .45f), 0);
                if (crest || (owl && arm)) return new Vector3(0, 0, side * 5 * wave);
                return Vector3.zero;
            }
            if (action == "Walk" || action == "Run")
            {
                float strength = action == "Run" ? 1 : .68f;
                if (joint == "Skeleton") shift.y = (.028f + .033f * (owl ? 1 : 0)) * (1 - Mathf.Cos(2 * angle));
                if (joint == "Body") return new Vector3(6 * strength, 0, 5 * wave);
                if (leg) return new Vector3(32 * strength * side * wave, 0, 0);
                if (shin) return new Vector3(-25 * strength * Mathf.Max(0, wave * side), 0, 0);
                if (arm) return owl ? new Vector3(0, 0, side * (-12 + 20 * wave))
                    : new Vector3(-33 * strength * side * wave, 0, 0);
                if (forearm) return new Vector3(fox ? -14 * Mathf.Max(0, -side * wave) : -10 * strength, 0, 0);
                if (tail) return new Vector3(6 * wave, 15 * wave, 0);
                return Vector3.zero;
            }

            float arc = Mathf.Sin(Mathf.PI * phase);
            float wind = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .42f));
            float strike = Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase - .22f) / .63f));
            switch (action)
            {
                case "Attack":
                    if (joint == "Skeleton") shift = new Vector3(0, .21f * strike, -.08f * wind + .48f * strike);
                    if (joint == "Body") return new Vector3(-14 * wind + 29 * strike, 0, 0);
                    if (arm || leg) return new Vector3((arm ? -43 : 25) * strike, 0, owl ? -side * 35 * arc : 0);
                    if (tail) return new Vector3(-21 * strike, 11 * wind, 0);
                    break;
                case "Cast":
                    if (joint == "Skeleton") shift.y = .18f * arc;
                    if (joint == "Head") return new Vector3(-22 * wind + 13 * strike, 0, 0);
                    if (arm) return new Vector3(-42 * arc, 0, -side * (owl ? 39 : 16) * arc);
                    if (tail || crest) return new Vector3(0, 20 * side * arc, 9 * side * arc);
                    break;
                case "Hit":
                    if (joint == "Skeleton") shift = new Vector3(0, .10f * arc, -.17f * arc);
                    if (joint == "Body" || joint == "Head") return new Vector3(-19 * arc, 11 * arc, 14 * arc);
                    if (arm || tail) return new Vector3(17 * arc, 0, side * 12 * arc);
                    break;
                case "Faint":
                    float fall = Mathf.SmoothStep(0, 1, phase);
                    if (joint == "Skeleton") shift = new Vector3(.38f * fall, .26f * fall, -.10f * fall);
                    if (joint == "Skeleton") return new Vector3(0, 0, -82 * fall);
                    if (joint == "Head") return new Vector3(24 * fall, 0, 0);
                    if (leg || arm) return new Vector3(17 * fall, 0, side * 9 * fall);
                    break;
                case "Celebrate":
                    if (joint == "Skeleton") shift.y = .26f * Mathf.Abs(Mathf.Sin(2 * Mathf.PI * phase));
                    if (joint == "Head") return new Vector3(-14 * arc, 16 * wave, 0);
                    if (arm || crest) return new Vector3(-31 * arc, 0, -side * 30 * arc);
                    if (tail) return new Vector3(5 * wave, 25 * wave, 0);
                    break;
                case "Throw":
                    if (joint == "Body") return new Vector3(-8 * wind + 14 * strike, -28 * wind + 22 * strike, 0);
                    if (arm && side == 1) return new Vector3(-60 * wind - 95 * strike, 0, -22 * arc);
                    if (forearm && side == 1) return new Vector3(-53 * wind + 38 * strike, 0, 0);
                    break;
            }
            return Vector3.zero;
        }
    }
}
