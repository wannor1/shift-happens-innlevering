using System;
using UnityEngine;

public sealed class ShiftOfficeAnchors : MonoBehaviour
{
    [Serializable]
    public sealed class UpgradeObject
    {
        public Supply Upgrade;
        public GameObject Model;
    }

    [SerializeField] private UpgradeObject[] models = Array.Empty<UpgradeObject>();
    [SerializeField] private Transform[] cameraPoints = new Transform[4];

    public UpgradeObject[] Models => models;
    public Transform[] CameraPoints => cameraPoints;

    public void Configure(UpgradeObject[] objects, Transform[] points)
    {
        models = objects;
        cameraPoints = points;
    }
}
