using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShiftTarget : MonoBehaviour
{
    [SerializeField] private EquipmentPoint point;
    [SerializeField] private string location;
    [SerializeField] private Vector3 localAnchor;
    [SerializeField] private Renderer workstationTop;
    [SerializeField] private string saveId;

    public EquipmentPoint Point => point;
    public string Location => location;
    public Vector3 Anchor => transform.TransformPoint(localAnchor);
    public Renderer WorkstationTop => workstationTop;
    public string SaveId
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(saveId)) return saveId.Trim();
            if (point != EquipmentPoint.Workstation) return point.ToString();
            string label = JobTarget.DisplayLocation(point, location);
            const string prefix = "Arbeidsstasjon ";
            return label.StartsWith(prefix, System.StringComparison.Ordinal)
                && int.TryParse(label.Substring(prefix.Length), out int number) ? "workstation-" + number : point + ":" + label;
        }
    }

    public void Configure(EquipmentPoint kind, string label, Vector3 anchor)
    {
        point = kind;
        location = label;
        localAnchor = anchor;
    }
}
