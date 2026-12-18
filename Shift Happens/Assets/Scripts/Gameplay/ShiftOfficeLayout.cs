using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ShiftOfficeLayout : IDisposable
{
    private static readonly Supply[] VisualUpgrades = { Supply.BetterComputer, Supply.ExtraMonitor, Supply.LargerStorage, Supply.Monitoring };
    private readonly GameObject root;
    private readonly Camera[] cameras = new Camera[4];
    private readonly RenderTexture feed;
    private readonly ShiftOfficeAnchors.UpgradeObject[] models;
    private int activeCamera = -1;
    public static readonly string[] Locations = { "Kontorinngang", "Parkeringsplass", "Kontorområde", "Serverrom" };
    public string[] CameraNames => Locations;

    public ShiftOfficeLayout(ShiftSession session, IEnumerable<ShiftTarget> targets)
    {
        Scene scene = session.gameObject.scene;
        ShiftOfficeAnchors custom = scene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<ShiftOfficeAnchors>(true)).FirstOrDefault();
        root = new GameObject("Kontoroppgraderinger · aktiv økt");
        SceneManager.MoveGameObjectToScene(root, scene);
        var fallback = root.AddComponent<ShiftOfficeAnchors>();
        BuildDefaults(fallback, targets.ToArray(), scene, custom);
        models = fallback.Models.Concat(custom != null ? custom.Models.Where(model => model?.Model != null)
            : Array.Empty<ShiftOfficeAnchors.UpgradeObject>()).ToArray();
        feed = new RenderTexture(640, 360, 24) { name = "Kontorkamera · valgt strøm" };
        for (int i = 0; i < cameras.Length; i++)
        {
            Transform anchor = custom != null && i < custom.CameraPoints.Length && custom.CameraPoints[i] != null
                ? custom.CameraPoints[i] : fallback.CameraPoints[i];
            var cameraObject = new GameObject("Kamera · " + Locations[i]);
            cameraObject.transform.SetParent(anchor, false);
            Camera camera = cameras[i] = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.targetTexture = feed;
            camera.fieldOfView = 68f;
            camera.nearClipPlane = 0.12f;
            camera.farClipPlane = 160f;
        }
    }

    public void Refresh(ShiftEquipment equipment)
    {
        foreach (ShiftOfficeAnchors.UpgradeObject model in models)
        {
            bool visible = equipment.Owns(model.Upgrade);
            if (model.Model != null && model.Model.activeSelf != visible) model.Model.SetActive(visible);
        }
        if (!equipment.Owns(Supply.Monitoring)) Stop();
    }

    public RenderTexture View(int index)
    {
        if (activeCamera != index)
        {
            if (activeCamera >= 0) cameras[activeCamera].enabled = false;
            if (index >= 0 && index < cameras.Length) cameras[index].enabled = true;
            activeCamera = index >= 0 && index < cameras.Length ? index : -1;
        }
        return index >= 0 && index < cameras.Length ? feed : null;
    }

    public void Stop() => View(-1);

    public void Dispose()
    {
        Stop();
        foreach (Camera camera in cameras) if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
        feed.Release();
        UnityEngine.Object.Destroy(feed);
        UnityEngine.Object.Destroy(root);
    }

    // Standardmodeller tar utgangspunkt i eksisterende PC, lager og landemerker i scenen.
    public static void BuildDefaults(ShiftOfficeAnchors layout, ShiftTarget[] targets, Scene scene, ShiftOfficeAnchors custom = null)
    {
        Transform parent = layout.transform;
        ShiftTarget pc = Array.Find(targets, target => target.Point == EquipmentPoint.Computer);
        ShiftTarget storage = Array.Find(targets, target => target.Point == EquipmentPoint.Storage);
        ShiftTarget server = Array.Find(targets, target => target.Point == EquipmentPoint.Server);
        Vector3 pcPos = pc != null ? pc.Anchor : parent.position;
        Vector3 storePos = storage != null ? storage.Anchor : pcPos;
        Vector3 serverPos = server != null ? server.Anchor : pcPos;
        Transform[] all = scene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform front = Array.Find(all, item => item.name == "FrontDesk");
        Transform parking = Array.Find(all, item => item.name == "ParkingLot");
        Vector3 reception = front != null ? front.position : pcPos;
        Transform doorway = all.Where(item => item.name == "entrancedoorframe")
            .OrderBy(item => (item.position - reception).sqrMagnitude).FirstOrDefault();
        Vector3 entrance = doorway != null ? doorway.position : reception + Vector3.forward * 4f;
        Vector3 outside = parking != null ? parking.position : entrance + Vector3.forward * 12f;
        Vector3 toEntrance = HorizontalDirection(outside, entrance);
        Vector3 lotAcross = Vector3.Cross(Vector3.up, toEntrance);
        Vector3 center = OfficeCenter(targets, pcPos);
        ShiftTarget edgeDesk = targets.Where(target => target.Point == EquipmentPoint.Workstation)
            .OrderByDescending(target => target.Anchor.x + 0.25f * target.Anchor.z).FirstOrDefault();
        Vector3 officeEdge = edgeDesk != null ? edgeDesk.Anchor : pcPos + Vector3.right * 2f;
        Vector3 toDesks = HorizontalDirection(officeEdge, center);
        Vector3 intoServerRoom = server != null ? server.transform.forward : Vector3.right;
        Vector3 deskAcross = pc != null ? pc.transform.right : Vector3.right;

        var points = new[]
        {
            Point(parent, Locations[0], reception + Vector3.up * 3.7f, entrance - Vector3.up * 0.45f),
            Point(parent, Locations[1], outside - toEntrance * 13f + lotAcross * 11f + Vector3.up * 12f, outside + toEntrance * 12f),
            Point(parent, Locations[2], officeEdge + Vector3.up * 2.05f - toDesks * 0.6f, center),
            Point(parent, Locations[3], serverPos + intoServerRoom * 2.8f + Vector3.forward * 0.65f + Vector3.up * 1.15f, serverPos)
        };

        var models = new List<ShiftOfficeAnchors.UpgradeObject>();
        foreach (Supply upgrade in VisualUpgrades)
        {
            if (custom != null && custom.Models.Any(model => model?.Model != null && model.Upgrade == upgrade)) continue;
            var obj = new GameObject(ShiftEquipment.Find(upgrade).Name);
            obj.transform.SetParent(parent, false);
            models.Add(new ShiftOfficeAnchors.UpgradeObject { Upgrade = upgrade, Model = obj });
            obj.SetActive(false);
            switch (upgrade)
            {
                case Supply.BetterComputer:
                    obj.transform.SetPositionAndRotation(pcPos - deskAcross * 0.42f, pc != null ? pc.transform.rotation : Quaternion.identity);
                    Block(obj.transform, "Kabinett", new Vector3(0f, 0.12f, 0f), new Vector3(0.21f, 0.32f, 0.32f), new Color32(37, 42, 50, 255));
                    Block(obj.transform, "Strømlys", new Vector3(0f, 0.22f, -0.165f), new Vector3(0.045f, 0.015f, 0.012f), new Color32(84, 196, 159, 255));
                    break;
                case Supply.ExtraMonitor:
                    obj.transform.SetPositionAndRotation(pcPos + deskAcross * 0.54f, pc != null ? pc.transform.rotation : Quaternion.identity);
                    Block(obj.transform, "Fot", new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.03f, 0.18f), new Color32(50, 54, 63, 255));
                    Block(obj.transform, "Stativ", new Vector3(0f, 0.13f, 0f), new Vector3(0.04f, 0.24f, 0.04f), new Color32(50, 54, 63, 255));
                    Block(obj.transform, "Skjerm", new Vector3(0f, 0.34f, 0f), new Vector3(0.48f, 0.28f, 0.06f), new Color32(36, 44, 53, 255));
                    Block(obj.transform, "Skjermflate", new Vector3(0f, 0.34f, -0.035f), new Vector3(0.44f, 0.24f, 0.015f), new Color32(79, 112, 135, 255));
                    break;
                case Supply.LargerStorage:
                    obj.transform.position = storePos + (storage != null ? storage.transform.right : Vector3.right) * 0.46f;
                    Block(obj.transform, "Ekstra kasse", Vector3.up * 0.16f, new Vector3(0.55f, 0.32f, 0.38f), new Color32(116, 139, 150, 255));
                    Block(obj.transform, "Lokket", Vector3.up * 0.34f, new Vector3(0.57f, 0.045f, 0.40f), new Color32(76, 94, 106, 255));
                    break;
                case Supply.Monitoring:
                    for (int i = 0; i < points.Length; i++)
                    {
                        Transform point = custom != null && i < custom.CameraPoints.Length && custom.CameraPoints[i] != null
                            ? custom.CameraPoints[i] : points[i];
                        GameObject body = Block(obj.transform, Locations[i], Vector3.zero, new Vector3(0.18f, 0.10f, 0.27f), new Color32(221, 225, 225, 255));
                        body.transform.SetPositionAndRotation(point.position - point.forward * 0.22f, point.rotation);
                    }
                    break;
            }
        }
        layout.Configure(models.ToArray(), points);
    }

    private static Vector3 OfficeCenter(ShiftTarget[] targets, Vector3 fallback)
    {
        Vector3[] desks = targets.Where(target => target.Point == EquipmentPoint.Workstation).Select(target => target.Anchor).ToArray();
        return desks.Length == 0 ? fallback : desks.Aggregate(Vector3.zero, (sum, position) => sum + position) / desks.Length;
    }

    private static Vector3 HorizontalDirection(Vector3 origin, Vector3 destination)
    {
        Vector3 direction = Vector3.ProjectOnPlane(destination - origin, Vector3.up).normalized;
        return direction == Vector3.zero ? Vector3.forward : direction;
    }

    private static Transform Point(Transform parent, string name, Vector3 position, Vector3 target)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        return point;
    }

    private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        Collider collider = obj.GetComponent<Collider>();
        collider.enabled = false;
        var material = new MaterialPropertyBlock();
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        obj.GetComponent<Renderer>().SetPropertyBlock(material);
        return obj;
    }
}
