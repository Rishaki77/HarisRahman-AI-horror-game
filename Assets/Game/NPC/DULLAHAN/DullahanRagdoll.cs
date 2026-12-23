using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds an inactive humanoid ragdoll and enables it when the Dullahan dies.</summary>
public sealed class DullahanRagdoll : MonoBehaviour
{
    private sealed class Part
    {
        public Transform bone;
        public Rigidbody body;
        public CharacterJoint joint;
        public Collider collider;
    }

    private readonly List<Part> parts = new List<Part>();
    private Animator animator;
    private bool initialized;
    private bool ragdollActive;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
        {
            Debug.LogWarning("DullahanRagdoll requires a humanoid Animator avatar.", this);
            return;
        }

        Transform hips = Bone(HumanBodyBones.Hips);
        Transform spine = Bone(HumanBodyBones.Spine);
        Transform chest = Bone(HumanBodyBones.Chest);
        if (chest == null) chest = Bone(HumanBodyBones.UpperChest);
        Transform head = Bone(HumanBodyBones.Head);
        if (hips == null || spine == null || chest == null || head == null) return;

        Part hipsPart = AddPart(hips, null, 8f, Sphere(hips.position, 0.18f));
        Part spinePart = AddPart(spine, hipsPart, 4f, Capsule(hips.position, chest.position, 0.22f));
        Part chestPart = AddPart(chest, spinePart, 5f, Capsule(spine.position, chest.position, 0.19f));
        AddPart(head, chestPart, 2f, Sphere(head.position, 0.16f));

        AddArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, chestPart);
        AddArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, chestPart);
        AddLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, hipsPart);
        AddLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, hipsPart);
        IgnoreSelfCollisions();
    }

    private void AddArm(HumanBodyBones upperId, HumanBodyBones lowerId, HumanBodyBones handId, Part chest)
    {
        Transform upper = Bone(upperId);
        Transform lower = Bone(lowerId);
        Transform hand = Bone(handId);
        if (upper == null || lower == null || hand == null) return;
        Part upperPart = AddPart(upper, chest, 2f, Capsule(upper.position, lower.position, 0.13f));
        Part lowerPart = AddPart(lower, upperPart, 1.5f, Capsule(lower.position, hand.position, 0.11f));
        AddPart(hand, lowerPart, 0.8f, Sphere(hand.position, 0.075f));
    }

    private void AddLeg(HumanBodyBones upperId, HumanBodyBones lowerId, HumanBodyBones footId, Part hips)
    {
        Transform upper = Bone(upperId);
        Transform lower = Bone(lowerId);
        Transform foot = Bone(footId);
        if (upper == null || lower == null || foot == null) return;
        Part upperPart = AddPart(upper, hips, 4f, Capsule(upper.position, lower.position, 0.18f));
        Part lowerPart = AddPart(lower, upperPart, 2.5f, Capsule(lower.position, foot.position, 0.14f));
        AddPart(foot, lowerPart, 0.8f, Box(foot.position, 0.22f, 0.09f, 0.11f));
    }

    private Part AddPart(Transform bone, Part connectedPart, float mass, Collider collider)
    {
        var body = bone.GetComponent<Rigidbody>();
        if (body == null) body = bone.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.linearDamping = 0.1f;
        body.angularDamping = 0.08f;
        body.useGravity = false;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        CharacterJoint joint = null;
        if (connectedPart != null)
        {
            joint = bone.GetComponent<CharacterJoint>();
            if (joint == null) joint = bone.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = connectedPart.body;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = connectedPart.bone.InverseTransformPoint(bone.position);
            joint.enableCollision = false;
            joint.enableProjection = true;
            joint.projectionDistance = 0.08f;
            joint.projectionAngle = 8f;
        }

        collider.transform.SetParent(bone, true);
        collider.enabled = false;
        var part = new Part { bone = bone, body = body, joint = joint, collider = collider };
        parts.Add(part);
        return part;
    }

    private Collider Capsule(Vector3 start, Vector3 end, float radiusRatio)
    {
        Vector3 delta = end - start;
        float length = Mathf.Max(0.08f, delta.magnitude);
        var go = NewColliderObject("Ragdoll Capsule", (start + end) * 0.5f, Quaternion.FromToRotation(Vector3.up, delta.normalized));
        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.height = length;
        capsule.radius = Mathf.Clamp(length * radiusRatio, 0.045f, 0.24f);
        return capsule;
    }

    private Collider Sphere(Vector3 center, float radius)
    {
        var go = NewColliderObject("Ragdoll Sphere", center, Quaternion.identity);
        var sphere = go.AddComponent<SphereCollider>();
        sphere.radius = radius;
        return sphere;
    }

    private Collider Box(Vector3 center, float length, float height, float width)
    {
        var go = NewColliderObject("Ragdoll Foot", center, transform.rotation);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(width, height, length);
        return box;
    }

    private GameObject NewColliderObject(string objectName, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, true);
        go.transform.position = position;
        go.transform.rotation = rotation;
        go.transform.localScale = Vector3.one;
        return go;
    }

    private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

    private void IgnoreSelfCollisions()
    {
        for (int i = 0; i < parts.Count; i++)
            for (int j = i + 1; j < parts.Count; j++)
                Physics.IgnoreCollision(parts[i].collider, parts[j].collider, true);
    }

    public void EnableRagdoll()
    {
        Initialize();
        if (ragdollActive || parts.Count == 0) return;
        ragdollActive = true;
        if (animator != null) animator.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>(true))
            if (!parts.Exists(part => part.collider == col)) col.enabled = false;

        foreach (var part in parts)
        {
            if (part.joint != null && part.joint.connectedBody != null)
            {
                part.joint.anchor = Vector3.zero;
                part.joint.connectedAnchor = part.joint.connectedBody.transform.InverseTransformPoint(part.bone.position);
            }
            part.collider.enabled = true;
        }
        Physics.SyncTransforms();
        foreach (var part in parts)
        {
            part.body.useGravity = true;
            part.body.isKinematic = false;
            part.body.WakeUp();
        }
    }
}
