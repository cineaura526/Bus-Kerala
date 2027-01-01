using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Select a BusDefinition, then Kerala Bus > Build Bus Prefab. Missing parts stop the build.
public static class BusPrefabBuilder
{
    static readonly string[] Wheels = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };

    [MenuItem("Kerala Bus/Build Bus Prefab")]
    static void Build()
    {
        var def = Selection.activeObject as BusDefinition;
        if (!def || !def.model) { Debug.LogError("Select a BusDefinition with a model assigned."); return; }

        var names = def.model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
        var missing = Wheels.Concat(new[] { "SteeringWheel", "Door_01", "Cam_Driver" }).Where(n => !names.Contains(n)).ToList();
        if (missing.Count > 0) { Debug.LogError("Missing parts: " + string.Join(", ", missing)); return; }

        var root = new GameObject(def.busId);
        var model = Object.Instantiate(def.model, root.transform);
        var parts = model.GetComponentsInChildren<Transform>(true);
        Transform Find(string n) => parts.FirstOrDefault(t => t.name == n);

        var renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);

        root.AddComponent<Rigidbody>().mass = def.mass;
        var box = root.AddComponent<BoxCollider>(); // invisible, physics only
        box.center = bounds.center + Vector3.up * 0.3f;
        box.size = bounds.size - Vector3.up * 0.6f;

        var bus = root.AddComponent<BusController>();
        bus.engineTorque = def.engineTorque;
        bus.wheelMeshes = new Transform[4];
        var colliders = new WheelCollider[4];
        for (int i = 0; i < 4; i++)
        {
            var mesh = Find(Wheels[i]);
            var size = mesh.GetComponentInChildren<Renderer>().bounds;
            var pivot = new GameObject(Wheels[i] + "_Pivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.position = size.center;
            mesh.SetParent(pivot, true);
            bus.wheelMeshes[i] = pivot;

            var holder = new GameObject(Wheels[i] + "_Collider");
            holder.transform.SetParent(root.transform, false);
            holder.transform.position = size.center + Vector3.up * 0.125f;
            var w = holder.AddComponent<WheelCollider>();
            w.radius = size.extents.y;
            w.mass = 150f;
            w.suspensionDistance = 0.25f;
            w.suspensionSpring = new JointSpring { spring = def.mass * 20f, damper = def.mass * 2f, targetPosition = 0.5f };
            colliders[i] = w;
        }
        bus.frontLeft = colliders[0]; bus.frontRight = colliders[1];
        bus.rearLeft = colliders[2]; bus.rearRight = colliders[3];

        var rig = root.AddComponent<BusRig>();
        rig.steeringWheel = Find("SteeringWheel");
        rig.driverCamera = Find("Cam_Driver");
        var doors = new List<Transform> { Find("Door_01") };
        if (Find("Door_02")) doors.Add(Find("Door_02"));
        rig.doors = doors.ToArray();
        rig.doorClosed = doors.Select(d => d.localPosition).ToArray();
        rig.doorOpenOffset = def.doorOpenOffset;

        System.IO.Directory.CreateDirectory("Assets/KeralaBus/Prefabs/Buses");
        AssetDatabase.Refresh();
        PrefabUtility.SaveAsPrefabAsset(root, $"Assets/KeralaBus/Prefabs/Buses/{def.busId}.prefab");
        Object.DestroyImmediate(root);
        Debug.Log("Built prefab " + def.busId);
    }
}
